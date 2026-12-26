using UnityEngine;
using Lutra.Core.Architecture;

namespace Lutra.UI.Screens
{
    /// <summary>
    /// Clase base de todas las pantallas de la app.
    /// Gestiona el ciclo de vida (show/hide) y los callbacks de foco.
    ///
    /// Implementa IAppState para que AppStateMachine pueda controlar la pantalla
    /// directamente: OnEnter → Show + OnScreenFocused; OnExit → Hide + OnScreenUnfocused.
    /// </summary>
    public abstract class UIScreen : MonoBehaviour, IAppState
    {
        [SerializeField] private CanvasGroup _canvasGroup;

        // ── Propiedades ────────────────────────────────────────────────

        public bool IsVisible { get; private set; }

        /// <summary>Estado de la AppStateMachine que corresponde a esta pantalla.</summary>
        public abstract AppState ScreenState { get; }

        // ── Unity lifecycle ────────────────────────────────────────────

        protected virtual void Awake()
        {
            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
        }

        // ── API pública ────────────────────────────────────────────────

        /// <summary>
        /// Activa el GameObject.
        /// </summary>
        public virtual void Show()
        {
            gameObject.SetActive(true);
            // Garantizar que se vea aunque el CanvasGroup se quedara transparente en el editor
            if (_canvasGroup != null)
                _canvasGroup.alpha = 1f;
            IsVisible = true;
        }

        /// <summary>
        /// Desactiva el GameObject.
        /// </summary>
        public virtual void Hide()
        {
            IsVisible = false;
            gameObject.SetActive(false);
        }

        /// <summary>Llamado al entrar en esta pantalla, cuando pasa a ser la activa.</summary>
        public virtual void OnScreenFocused() { }

        /// <summary>Llamado al salir de esta pantalla, cuando deja de ser la activa.</summary>
        public virtual void OnScreenUnfocused() { }

        // ── IAppState ──────────────────────────────────────────────────

        /// <summary>AppStateMachine entra en este estado → muestra la pantalla y notifica el foco.</summary>
        public void OnEnter()
        {
            Show();
            OnScreenFocused();
        }

        /// <summary>AppStateMachine sale de este estado → oculta la pantalla y notifica la pérdida de foco.</summary>
        public void OnExit()
        {
            Hide();
            OnScreenUnfocused();
        }

        /// <summary>Llamado cada frame por AppStateMachine mientras esta pantalla está activa. Override para lógica por frame.</summary>
        public virtual void OnUpdate() { }
    }
}
