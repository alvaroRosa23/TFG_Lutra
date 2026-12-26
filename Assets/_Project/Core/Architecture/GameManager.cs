using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Audio;
using Lutra.Core.Data.Persistence;
using Lutra.Core.Systems;
using Lutra.UI.Components;

namespace Lutra.Core.Architecture
{
    /// <summary>
    /// Punto de entrada de la aplicación. Registra todos los servicios en el ServiceLocator
    /// en un orden determinista, espera la inicialización async de la base de datos
    /// y lanza el flujo de navegación.
    ///
    /// Debe existir exactamente un GameManager en la escena de arranque.
    /// AppStateMachine debe estar en el mismo GameObject o asignada en Inspector.
    ///
    /// Rellenar _allServices en el Inspector arrastrando los BaseService en orden:
    ///   StreakManager, NotificationManager, SettingsManager, ThemeManager,
    ///   ScreenManager, RewardSystem, EmotionRecommender, MinigameLoader.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // ── Singleton ──────────────────────────────────────────────────

        public static GameManager Instance { get; private set; }

        // ── Referencias ────────────────────────────────────────────────

        [Header("Arquitectura")]
        [Tooltip("AppStateMachine del mismo GameObject o asignada en Inspector.")]
        [SerializeField] private AppStateMachine _appStateMachine;

        [Header("Autenticación")]
        [Tooltip("AuthManager del mismo GameObject. Se inicializa antes que la BD.")]
        [SerializeField] private AuthManager _authManager;

        [Tooltip("FirestoreManager del mismo GameObject. Se inicializa tras Firebase Auth.")]
        [SerializeField] private FirestoreManager _firestoreManager;

        [Header("Servicios MonoBehaviour (en orden de dependencia)")]
        [Tooltip("Arrastrar en orden: StreakManager, NotificationManager, SettingsManager, " +
                 "ThemeManager, ScreenManager, RewardSystem, EmotionRecommender, MinigameLoader.")]
        [SerializeField] private BaseService[] _allServices;

        // ── Servicios no-MonoBehaviour (instanciados en código) ────────

        private DatabaseManager _databaseManager;
        private DataRepository  _dataRepository;

        /// <summary>Escena de arranque (Main.unity): tras DontDestroyOnLoad, gameObject.scene ya no lo es.</summary>
        private UnityEngine.SceneManagement.Scene _bootScene;

        /// <summary>Verde del fondo de Login: lo que se ve mientras arrancan los servicios, antes de la primera pantalla.</summary>
        private static readonly Color BootBackground = new Color32(70, 119, 98, 255);

        // ── Unity lifecycle ────────────────────────────────────────────

        /// <summary>
        /// En las builds de release no se escribe ningún log: varios incluyen el email, el nombre
        /// o el UID del usuario, y en Android van a logcat. Se ejecuta antes de cargar la escena,
        /// así que cubre también los Awake. En el editor y en las Development Build se mantienen.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void _configureLogging()
        {
            Debug.unityLogger.logEnabled = Debug.isDebugBuild;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // Guardar la escena antes de DontDestroyOnLoad; sus Canvas se configuran en Start,
            // porque durante los Awake la escena aún no cuenta como cargada
            _bootScene = gameObject.scene;

            DontDestroyOnLoad(gameObject);

            // Sin pantalla activa solo se ve el color de la cámara (el de Unity por defecto es azul)
            var mainCamera = Camera.main;
            if (mainCamera != null) mainCamera.backgroundColor = BootBackground;

            if (_appStateMachine == null)
                _appStateMachine = GetComponent<AppStateMachine>();
        }

        private async void Start()
        {
            try
            {
                // UI en Screen Space - Camera para que le llegue el filtro de daltonismo (antes del primer frame)
                CanvasCameraBinder.BindScene(_bootScene, Camera.main);

                await _registerServices();
                await StartApp();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[GameManager] Error crítico en inicialización: {e.Message}\n{e.StackTrace}");
            }
        }

        private void OnDestroy()
        {
            _databaseManager?.Close();
            ServiceLocator.Clear();
        }

        // ── API pública ────────────────────────────────────────────────

        /// <summary>
        /// Decide el flujo inicial:
        /// - Sin sesión válida → Login.
        /// - Con sesión → SessionFlow (onboarding, check-in o menú principal).
        /// </summary>
        public async Task StartApp()
        {
            // 1. Sin sesión de Firebase → pantalla de login/registro
            if (!_authManager.IsLoggedIn)
            {
                Debug.Log("[GameManager] Sin sesión activa → Login.");
                _appStateMachine.TransitionTo(AppState.Login);
                return;
            }

            // 2. Verificar que la cuenta sigue siendo válida en Firebase
            try
            {
                await _authManager.RefreshCurrentUser();
            }
            catch
            {
                Debug.Log("[GameManager] Token inválido → limpiando sesión → Login.");
                _authManager.Logout();
                _appStateMachine.TransitionTo(AppState.Login);
                return;
            }

            // 3. Perfil, sincronización y pantalla de entrada
            if (!await SessionFlow.EnterAsync(alwaysWaitForSync: false))
            {
                Debug.LogWarning("[GameManager] No se pudo comprobar el perfil → Login.");
                _authManager.Logout();
                _appStateMachine.TransitionTo(AppState.Login);
            }
        }

        // ── Métodos privados ───────────────────────────────────────────

        /// <summary>
        /// Registra e inicializa todos los servicios en orden determinista.
        /// Los no-MonoBehaviour (BD y repositorio) se crean primero;
        /// los MonoBehaviour se auto-registran llamando a RegisterSelf().
        /// </summary>
        private async Task _registerServices()
        {
            // 1. BD: crear, registrar e inicializar (abre conexión y crea tablas)
            _databaseManager = new DatabaseManager();
            ServiceLocator.Register(_databaseManager);
            await _databaseManager.Initialize();

            // 2. Repositorio: crear, registrar y resolver la conexión ya abierta
            _dataRepository = new DataRepository();
            ServiceLocator.Register(_dataRepository);
            _dataRepository.Initialize();

            // 3+. Servicios MonoBehaviour en el orden definido en el Inspector
            //     AuthManager debe estar en este array (primer elemento recomendado)
            if (_allServices != null)
                foreach (var service in _allServices)
                    if (service != null) service.RegisterSelf();

            // Centro de notificaciones: se crea por código si no está en la escena
            var notificationCenter = GetComponent<NotificationCenter>();
            if (notificationCenter == null) notificationCenter = gameObject.AddComponent<NotificationCenter>();
            notificationCenter.RegisterSelf();

            // Sonido: se crea por código (lee los volúmenes de SettingsManager, ya registrado)
            AudioManager.EnsureInstance();

            // 4. Inicializar Firebase Auth (requiere que AuthManager ya esté registrado)
            bool firebaseReady = await _authManager.InitializeAsync();
            if (!firebaseReady)
                Debug.LogError("[GameManager] Firebase no disponible");

            // 5. Inicializar Firestore (requiere Firebase Auth inicializado)
            if (_firestoreManager != null)
            {
                ServiceLocator.Register(_firestoreManager);
                await _firestoreManager.InitializeAsync();
            }
            else
            {
                Debug.LogWarning("[GameManager] FirestoreManager no asignado en el Inspector.");
            }

            Debug.Log("[GameManager] Servicios registrados en ServiceLocator.");
        }
    }
}
