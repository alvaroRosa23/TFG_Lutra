using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using Firebase;
using Firebase.Auth;
using Lutra.Core.Architecture;
using Lutra.Core.Localization;

namespace Lutra.Core.Systems
{
    /// <summary>
    /// Gestiona la autenticación de usuarios a través de Firebase Auth.
    /// Expone métodos de registro, login y logout, y mantiene la referencia
    /// al usuario autenticado durante la sesión.
    ///
    /// No tiene Awake() propio: el registro en ServiceLocator lo realiza GameManager
    /// llamando a RegisterSelf() en _registerServices(). La desregistración la hereda
    /// de BaseService.OnDestroy().
    /// </summary>
    public class AuthManager : BaseService
    {
        // ── Firebase ───────────────────────────────────────────────────

        private FirebaseAuth _auth;
        private FirebaseUser _currentUser;

        // Credenciales del registro en curso, solo en memoria: permiten borrar la cuenta si el
        // registro se cancela (Firebase pide un inicio de sesión reciente). Ver RegistrationFlow.
        private string _registrationEmail;
        private string _registrationPassword;

        // ── Propiedades públicas ───────────────────────────────────────

        /// <summary>Devuelve true si hay un usuario autenticado en esta sesión.</summary>
        public bool IsLoggedIn => _currentUser != null;

        /// <summary>UID del usuario activo, o null si no hay sesión.</summary>
        public string CurrentUserId => _currentUser?.UserId;

        /// <summary>Email del usuario activo, o null si no hay sesión.</summary>
        public string CurrentEmail => _currentUser?.Email;

        /// <summary>true si la cuenta activa se creó en esta ejecución y aún no ha terminado el registro.</summary>
        public bool HasRegistrationCredentials => _currentUser != null && !string.IsNullOrEmpty(_registrationPassword);

        // ── Inicialización ─────────────────────────────────────────────

        /// <summary>
        /// Comprueba y repara las dependencias de Firebase, inicializa FirebaseAuth
        /// y recupera la sesión activa si existiera.
        /// Debe llamarse desde GameManager antes de cualquier otro uso.
        /// </summary>
        public async Task<bool> InitializeAsync()
        {
            try
            {
                var status = await FirebaseApp.CheckAndFixDependenciesAsync();

                if (status != DependencyStatus.Available)
                {
                    Debug.LogError($"[AuthManager] Firebase no disponible: {status}");
                    return false;
                }

                _auth        = FirebaseAuth.DefaultInstance;
                _currentUser = _auth.CurrentUser;

                Debug.Log(_currentUser != null
                    ? $"[AuthManager] Sesión restaurada: {_currentUser.Email}"
                    : "[AuthManager] Firebase listo. Sin sesión activa.");

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthManager] InitializeAsync: {ex.Message}");
                return false;
            }
        }

        // ── Registro ───────────────────────────────────────────────────

        /// <summary>
        /// Crea una cuenta con email y contraseña.
        /// La contraseña debe tener mínimo 8 caracteres, una mayúscula y un número.
        /// </summary>
        /// <returns>
        /// Tupla (true, null) si el registro fue correcto,
        /// o (false, mensajeDeError) si falló.
        /// </returns>
        public async Task<(bool success, string error)> RegisterWithEmail(string email, string password)
        {
            // Validaciones locales antes de llamar a Firebase
            if (string.IsNullOrWhiteSpace(email))
                return (false, Loc.T("auth.error.email_empty"));

            string passwordError = _validatePassword(password);
            if (passwordError != null)
                return (false, passwordError);

            try
            {
                var result   = await _auth.CreateUserWithEmailAndPasswordAsync(email, password);
                _currentUser = result.User;
                _registrationEmail    = email;
                _registrationPassword = password;

                Debug.Log($"[AuthManager] Cuenta creada: {_currentUser.Email}");
                return (true, null);
            }
            catch (AggregateException agg)
            {
                return (false, _getFirebaseErrorMessage(agg.GetBaseException()));
            }
            catch (Exception ex)
            {
                return (false, _getFirebaseErrorMessage(ex));
            }
        }

        // ── Login ──────────────────────────────────────────────────────

        /// <summary>
        /// Inicia sesión con email y contraseña.
        /// </summary>
        /// <returns>
        /// Tupla (true, null) si el login fue correcto,
        /// o (false, mensajeDeError) si falló.
        /// </returns>
        public async Task<(bool success, string error)> LoginWithEmail(string email, string password)
        {
            try
            {
                // Limpiar sesión previa si existe para evitar tokens corruptos
                if (_auth?.CurrentUser != null)
                {
                    _auth.SignOut();
                    _currentUser = null;
                }
                ForgetRegistrationCredentials();

                var result   = await _auth.SignInWithEmailAndPasswordAsync(email, password);
                _currentUser = result.User;

                Debug.Log($"[AuthManager] Sesión iniciada: {_currentUser.Email}");
                return (true, null);
            }
            catch (AggregateException agg)
            {
                return (false, _getFirebaseErrorMessage(agg.GetBaseException()));
            }
            catch (Exception ex)
            {
                return (false, _getFirebaseErrorMessage(ex));
            }
        }

        // ── Recuperación de contraseña ─────────────────────────────────

        /// <summary>
        /// Envía un email de recuperación de contraseña a la dirección indicada, en el idioma de la app.
        /// </summary>
        /// <returns>
        /// Tupla (true, null) si el envío fue correcto,
        /// o (false, mensajeDeError) si falló.
        /// </returns>
        public async Task<(bool success, string error)> SendPasswordResetEmail(string email)
        {
            try
            {
                _auth.LanguageCode = Loc.Language == Languages.English ? Languages.English : Languages.Spanish;
                await _auth.SendPasswordResetEmailAsync(email);
                Debug.Log($"[AuthManager] Email de recuperación enviado a {email}");
                return (true, null);
            }
            catch (AggregateException agg)
            {
                return (false, _getFirebaseErrorMessage(agg.GetBaseException()));
            }
            catch (Exception ex)
            {
                return (false, _getFirebaseErrorMessage(ex));
            }
        }

        // ── Logout ─────────────────────────────────────────────────────

        /// <summary>
        /// Recarga el usuario actual desde Firebase para verificar que la cuenta sigue siendo válida.
        /// Lanza excepción si no hay usuario activo o si Firebase rechaza el token.
        /// </summary>
        public async Task RefreshCurrentUser()
        {
            if (_currentUser == null) throw new Exception(Loc.T("auth.error.no_user"));
            await _currentUser.ReloadAsync();
        }

        /// <summary>Cierra la sesión actual en Firebase.</summary>
        public void Logout()
        {
            _auth?.SignOut();
            _currentUser = null;
            ForgetRegistrationCredentials();
            Debug.Log("[AuthManager] Sesión cerrada.");
        }

        /// <summary>Olvida las credenciales del registro (al terminarlo o cancelarlo).</summary>
        public void ForgetRegistrationCredentials()
        {
            _registrationEmail    = null;
            _registrationPassword = null;
        }

        // ── Cambio de contraseña ───────────────────────────────────────

        /// <summary>
        /// Re-autentica al usuario con su contraseña actual y la cambia por la nueva.
        /// Lanza <see cref="Exception"/> con mensaje en español si la operación falla.
        /// </summary>
        public async Task ChangePassword(string oldPassword, string newPassword)
        {
            if (_currentUser == null)
                throw new Exception(Loc.T("auth.error.no_user"));

            string passwordError = _validatePassword(newPassword);
            if (passwordError != null)
                throw new Exception(passwordError);

            try
            {
                var credential = EmailAuthProvider.GetCredential(_currentUser.Email, oldPassword);
                await _currentUser.ReauthenticateAndRetrieveDataAsync(credential);
                await _currentUser.UpdatePasswordAsync(newPassword);
                Debug.Log("[AuthManager] Contraseña actualizada correctamente.");
            }
            catch (AggregateException agg)
            {
                throw new Exception(_getFirebaseErrorMessage(agg.GetBaseException()));
            }
            catch (Exception ex)
            {
                throw new Exception(_getFirebaseErrorMessage(ex));
            }
        }

        // ── Eliminación de cuenta ──────────────────────────────────────

        /// <summary>
        /// Elimina la cuenta del usuario autenticado en Firebase Auth.
        /// Lanza <see cref="Exception"/> con mensaje en español si la operación falla.
        /// </summary>
        public async Task DeleteAccount()
        {
            if (_currentUser == null)
                throw new Exception(Loc.T("auth.error.no_user"));

            try
            {
                // Registro cancelado: se vuelve a autenticar con sus credenciales para que Firebase
                // no rechace el borrado si han pasado unos minutos desde que se creó la cuenta
                if (!string.IsNullOrEmpty(_registrationPassword) && _registrationEmail == _currentUser.Email)
                {
                    var credential = EmailAuthProvider.GetCredential(_registrationEmail, _registrationPassword);
                    await _currentUser.ReauthenticateAndRetrieveDataAsync(credential);
                }

                await _currentUser.DeleteAsync();
                _currentUser = null;
                ForgetRegistrationCredentials();
                _auth?.SignOut();
                Debug.Log("[AuthManager] Cuenta eliminada correctamente.");
            }
            catch (AggregateException agg)
            {
                throw new Exception(_getFirebaseErrorMessage(agg.GetBaseException()));
            }
            catch (Exception ex)
            {
                throw new Exception(_getFirebaseErrorMessage(ex));
            }
        }

        // ── Helpers privados ───────────────────────────────────────────

        /// <summary>
        /// Valida los requisitos mínimos de la contraseña.
        /// </summary>
        /// <returns>null si la contraseña es válida; mensaje de error (idioma actual) si no lo es.</returns>
        private string _validatePassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                return Loc.T("auth.error.password_length");

            if (!Regex.IsMatch(password, "[A-Z]"))
                return Loc.T("auth.error.password_uppercase");

            if (!Regex.IsMatch(password, "[0-9]"))
                return Loc.T("auth.error.password_number");

            return null;
        }

        /// <summary>
        /// Traduce una excepción de Firebase a un mensaje de error en el idioma actual.
        /// </summary>
        private string _getFirebaseErrorMessage(Exception ex)
        {
            Debug.LogError($"[AuthManager] Firebase error: {ex.GetType().Name}: {ex.Message}");

            // Con la fecha del móvil mal puesta, Android rechaza los certificados de Google
            if (_isCertificateDateError(ex.Message)) return Loc.T("auth.error.clock");

            if (ex is FirebaseException fbEx)
            {
                var code = (AuthError)fbEx.ErrorCode;
                Debug.LogError($"[AuthManager] AuthError code: {code} ({fbEx.ErrorCode})");

                return code switch
                {
                    AuthError.EmailAlreadyInUse    => Loc.T("auth.error.email_in_use"),
                    AuthError.WrongPassword        => Loc.T("auth.error.wrong_password"),
                    AuthError.UserNotFound         => Loc.T("auth.error.user_not_found"),
                    AuthError.InvalidEmail         => Loc.T("auth.error.invalid_email"),
                    AuthError.WeakPassword         => Loc.T("auth.error.weak_password"),
                    AuthError.NetworkRequestFailed => Loc.T("auth.error.network"),
                    AuthError.TooManyRequests      => Loc.T("auth.error.too_many"),
                    AuthError.UserDisabled         => Loc.T("auth.error.disabled"),
                    AuthError.InvalidCredential    => Loc.T("auth.error.credentials"),
                    AuthError.SessionExpired       => Loc.T("auth.error.session_expired"),
                    // Con la protección contra enumeración de emails, Firebase devuelve
                    // INVALID_LOGIN_CREDENTIALS (sin distinguir email y contraseña) y el SDK lo trae como Failure
                    AuthError.Failure when _isInvalidCredentials(fbEx.Message) => Loc.T("auth.error.credentials"),
                    AuthError.Failure              => Loc.T("auth.error.code", ("code", code)),
                    _                              => Loc.T("auth.error.code", ("code", code))
                };
            }

            return Loc.T("auth.error.connection", ("detail", ex.Message));
        }

        /// <summary>Android rechaza el certificado del servidor: casi siempre, por la fecha del dispositivo.</summary>
        private static bool _isCertificateDateError(string message)
            => !string.IsNullOrEmpty(message)
            && (message.Contains("Unacceptable certificate") || message.Contains("Chain validation failed"));

        private static bool _isInvalidCredentials(string message)
            => !string.IsNullOrEmpty(message)
            && (message.Contains("INVALID_LOGIN_CREDENTIALS") || message.Contains("INVALID_PASSWORD")
                || message.Contains("EMAIL_NOT_FOUND"));
    }
}
