using System.Collections.Generic;
using UnityEngine;
using Lutra.Core.Events;

namespace Lutra.Core.Architecture
{
    /// <summary>
    /// Estados globales de la aplicación.
    /// </summary>
    public enum AppState
    {
        Splash,
        Login,              // pantalla de login / registro con Firebase
        Register,           // pantalla de creación de nueva cuenta
        OnboardingProfile,  // completar datos de perfil tras el registro
        EmotionCheck,
        MainMenu,
        Diary,
        SafeZone,
        Minigames,
        MinigameActive,
        Charts,
        Settings,
        Notifications,      // centro de notificaciones (añadir siempre al final: los valores se serializan)
        Who5,               // cuestionario de bienestar WHO-5
        Consent             // consentimiento de datos de salud (antes del primer check-in)
    }

    /// <summary>
    /// Máquina de estados global de la aplicación.
    /// Único punto de navegación: oculta la pantalla actual, muestra la nueva y emite
    /// EventBus.OnScreenChanged (una vez por transición).
    ///
    /// Añadir un estado: crear su UIScreen y añadirla a ScreenManager, que la registra al arrancar.
    /// </summary>
    public class AppStateMachine : MonoBehaviour
    {
        // ── Singleton ──────────────────────────────────────────────────

        public static AppStateMachine Instance { get; private set; }

        // ── Estado ─────────────────────────────────────────────────────

        /// <summary>Estado actualmente activo.</summary>
        public AppState CurrentState { get; private set; }

        private Dictionary<AppState, IAppState> _states;
        private IAppState _activeState;

        // ── Unity lifecycle ────────────────────────────────────────────

        private void Awake()
        {
            // Patrón Singleton: destruir duplicados entre cargas de escena
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (_states == null)
                _states = new Dictionary<AppState, IAppState>();
        }

        private void Update()
        {
            _activeState?.OnUpdate();
        }

        // ── API pública ────────────────────────────────────────────────

        /// <summary>
        /// Registra la implementación de un estado. Llamar durante la inicialización.
        /// </summary>
        public void RegisterState(AppState key, IAppState state)
        {
            _states[key] = state;
        }

        /// <summary>
        /// Transiciona al estado indicado.
        /// Llama a OnExit() del estado actual y a OnEnter() del nuevo.
        /// No hace nada si el estado solicitado es el mismo que el activo.
        /// </summary>
        public void TransitionTo(AppState newState)
        {
            if (newState == CurrentState && _activeState != null)
            {
                if (!_activeState.IsVisible) _activeState.Show();
                return;
            }

            var previousState = CurrentState;

            if (!_states.TryGetValue(newState, out var nextState))
            {
                // Estado no registrado: cambiar _currentState sin invocar hooks OnExit/OnEnter
                Debug.LogWarning($"[AppStateMachine] Estado no registrado: {newState}. " +
                                 "Cambiando estado sin hooks (registra el handler con RegisterState()).");
                CurrentState = newState;
                EventBus.EmitScreenChanged(CurrentState);
                return;
            }

            // Salir del estado actual
            _activeState?.OnExit();

            // Entrar en el nuevo estado
            CurrentState = newState;
            _activeState = nextState;
            _activeState.OnEnter();

            // Notificar listeners
            EventBus.EmitScreenChanged(CurrentState);

            Debug.Log($"[AppStateMachine] {previousState} → {CurrentState}");
        }
    }
}
