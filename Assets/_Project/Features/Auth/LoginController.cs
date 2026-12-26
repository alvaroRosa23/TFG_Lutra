using System;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Systems;
using Lutra.Core.Localization;

namespace Lutra.Features.Auth
{
    /// <summary>
    /// Controlador de la pantalla de login.
    /// Orquesta la lógica de autenticación entre LoginView y AuthManager,
    /// y tras un login correcto entra en la app con SessionFlow.
    /// </summary>
    public class LoginController : MonoBehaviour
    {
        // ── Referencias ────────────────────────────────────────────────

        [SerializeField] private LoginView _view;

        // ── Servicios (lazy) ───────────────────────────────────────────

        private AuthManager _authManager;

        private AuthManager AuthManagerService => _authManager ??= ServiceLocator.Get<AuthManager>();

        // ── Unity lifecycle ────────────────────────────────────────────

        private void Awake()
        {
            _view.OnLoginClicked          = () => _ = OnLoginClicked();
            _view.OnRegisterClicked       = () => _ = OnRegisterClicked();
            _view.OnForgotPasswordClicked = () => _ = OnForgotPasswordClicked();
        }

        // ── API pública ────────────────────────────────────────────────

        /// <summary>Inicializa la vista al entrar en la pantalla de login (campos vacíos).</summary>
        public async Task OpenLogin()
        {
            _view.ClearAll();
            _view.SetLoading(false);
            await Task.CompletedTask;
        }

        /// <summary>
        /// Valida los campos, llama a Firebase y navega al estado correcto según el perfil.
        /// </summary>
        public async Task OnLoginClicked()
        {
            try
            {
                string email    = _view.GetEmail();
                string password = _view.GetPassword();

                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                {
                    _view.ShowError(Loc.T("form.error.empty"));
                    return;
                }

                _view.SetLoading(true);
                var (success, error) = await AuthManagerService.LoginWithEmail(email, password);
                _view.SetLoading(false);

                if (!success)
                {
                    _view.ShowError(error);
                    return;
                }

                if (!await SessionFlow.EnterAsync(alwaysWaitForSync: true))
                {
                    AuthManagerService.Logout();
                    _view.ShowError(Loc.T("login.error.profile"));
                }
            }
            catch (Exception ex)
            {
                _view.SetLoading(false);
                _view.ShowError(Loc.T("common.error.unexpected"));
                Debug.LogError($"[LoginController] OnLoginClicked: {ex.Message}\n{ex.StackTrace}");
            }
        }

        /// <summary>Navega a la pantalla de registro.</summary>
        public Task OnRegisterClicked()
        {
            AppStateMachine.Instance.TransitionTo(AppState.Register);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Envía un email de recuperación de contraseña al email introducido en el campo.
        /// </summary>
        public async Task OnForgotPasswordClicked()
        {
            try
            {
                string email = _view.GetEmail();

                if (string.IsNullOrWhiteSpace(email))
                {
                    _view.ShowError(Loc.T("login.error.email_first"));
                    return;
                }

                _view.SetLoading(true);
                var (success, error) = await AuthManagerService.SendPasswordResetEmail(email);
                _view.SetLoading(false);

                if (success)
                    _view.ShowError(Loc.T("login.reset_sent"), isSuccess: true);
                else
                    _view.ShowError(error);
            }
            catch (Exception ex)
            {
                _view.SetLoading(false);
                _view.ShowError(Loc.T("common.error.unexpected"));
                Debug.LogError($"[LoginController] OnForgotPasswordClicked: {ex.Message}\n{ex.StackTrace}");
            }
        }
    }
}
