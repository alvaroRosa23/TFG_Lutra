using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.UI.Screens;

namespace Lutra.Features.Auth
{
    /// <summary>
    /// Pantalla de login y registro de cuenta.
    /// Se activa cuando AppStateMachine entra en <see cref="AppState.Login"/>.
    /// </summary>
    public class LoginScreen : UIScreen
    {
        [SerializeField] private LoginController _loginController;

        public override AppState ScreenState => AppState.Login;

        public override void OnScreenFocused()
        {
            Debug.Log("[LoginScreen] Pantalla de login activa");

            if (_loginController != null)
                _ = _loginController.OpenLogin();
            else
                Debug.LogWarning("[LoginScreen] LoginController no asignado en el Inspector.");
        }
    }
}
