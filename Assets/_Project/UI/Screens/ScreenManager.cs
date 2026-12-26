using UnityEngine;
using Lutra.Core.Architecture;

namespace Lutra.UI.Screens
{
    /// <summary>
    /// Lista de pantallas de la app. Al arrancar las registra en AppStateMachine y las oculta.
    /// Navegar es cosa de AppStateMachine.TransitionTo: muestra y oculta las pantallas con
    /// UIScreen.OnEnter / OnExit.
    /// </summary>
    public class ScreenManager : BaseService
    {
        [SerializeField] private UIScreen[] _screens;

        private void Start()
        {
            if (AppStateMachine.Instance == null)
            {
                Debug.LogError("[ScreenManager] AppStateMachine.Instance es null en Start(). " +
                               "Asegúrate de que AppStateMachine se inicializa antes.");
                return;
            }

            foreach (var screen in _screens)
            {
                if (screen == null) continue;
                AppStateMachine.Instance.RegisterState(screen.ScreenState, screen);
                screen.Hide();
            }
        }
    }
}
