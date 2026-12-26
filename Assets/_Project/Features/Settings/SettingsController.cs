using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Data.Models;
using Lutra.Core.Data.Persistence;
using Lutra.Core.Systems;
using Lutra.UI.Components;
using Lutra.Core.Localization;

namespace Lutra.Features.Settings
{
    /// <summary>
    /// Controlador de la pantalla de Ajustes.
    /// Conecta SettingsView con SettingsManager aplicando el patrón MVC.
    /// </summary>
    public class SettingsController : MonoBehaviour
    {
        [SerializeField] private SettingsView _view;

        // ── Servicios (lazy) ──────────────────────────────────────────

        private SettingsManager _settingsManager;
        private DataRepository  _dataRepository;
        private AuthManager     _authManager;

        private SettingsManager Settings   => _settingsManager ??= ServiceLocator.Get<SettingsManager>();
        private DataRepository  Repository => _dataRepository  ??= ServiceLocator.Get<DataRepository>();
        private AuthManager     Auth       => _authManager     ??= ServiceLocator.Get<AuthManager>();

        // ── Unity lifecycle ────────────────────────────────────────────

        private void Awake()
        {
            if (_view == null)
                _view = GetComponentInChildren<SettingsView>();
        }

        private void OnEnable()
        {
            _subscribeToView();
        }

        private void OnDisable()
        {
            _unsubscribeFromView();
        }

        // ── API pública ────────────────────────────────────────────────

        /// <summary>
        /// Abre la pantalla de ajustes cargando la configuración actual
        /// y el perfil del usuario en la vista.
        /// </summary>
        public void OpenSettings()
        {
            _view?.LoadSettings(Settings.Current);
            _ = _loadProfileAsync();
        }

        /// <summary>Aplica los ajustes de notificaciones recibidos desde la vista.</summary>
        public void ApplyNotificationSettings(bool enabled, int hour, int minute)
        {
            Settings.UpdateNotifications(enabled, hour, minute);
        }

        /// <summary>Activa o desactiva la vibración (Haptics).</summary>
        public void ApplyHapticsSettings(bool enabled)
        {
            Settings.UpdateHaptics(enabled);
        }

        /// <summary>Aplica los volúmenes de música y efectos de sonido.</summary>
        public void ApplyAudioSettings(float musicVolume, float sfxVolume)
        {
            Settings.UpdateAudio(musicVolume, sfxVolume);
        }

        /// <summary>Aplica el modo de daltonismo seleccionado.</summary>
        public void ApplyColorblindMode(ColorblindMode mode)
        {
            Settings.UpdateColorblindMode(mode);
        }

        /// <summary>Aplica el idioma de interfaz seleccionado.</summary>
        public void ApplyLanguage(string languageCode)
        {
            Settings.UpdateLanguage(languageCode);
        }

        /// <summary>
        /// Cambia la contraseña del usuario y muestra feedback en la vista.
        /// </summary>
        public async Task OnChangePasswordClicked(string oldPassword, string newPassword)
        {
            try
            {
                _view?.ShowFeedback(Loc.T("settings.password.changing"));
                await Settings.ChangePassword(oldPassword, newPassword);
                _view?.ShowFeedback(Loc.T("settings.password.changed"));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsController] OnChangePasswordClicked: {ex.Message}");
                _view?.ShowFeedback(ex.Message, isError: true);
            }
        }

        /// <summary>
        /// Elimina la cuenta del usuario y navega a Login si la operación tiene éxito.
        /// </summary>
        public async Task OnDeleteAccountClicked()
        {
            try
            {
                await Settings.DeleteAccount();
                AppStateMachine.Instance.TransitionTo(AppState.Login);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsController] OnDeleteAccountClicked: {ex.Message}");
                _view?.ShowFeedback(ex.Message, isError: true);
            }
        }

        /// <summary>Cierra sesión y navega a Login.</summary>
        public void OnLogoutClicked()
        {
            Auth.Logout();
            AppStateMachine.Instance.TransitionTo(AppState.Login);
        }

        /// <summary>
        /// Exporta los datos del usuario. Muestra feedback en la vista
        /// antes y después de la operación.
        /// </summary>
        public async Task OnExportDataClicked()
        {
            try
            {
                _view?.ShowFeedback(Loc.T("settings.data.exporting"));
                string path = await Settings.ExportUserData();
                FileSharer.Share(new[] { path }, Loc.T("settings.data.share_subject"), Loc.T("settings.data.share_text"));
                _view?.ShowFeedback(Loc.T("settings.data.exported"));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsController] OnExportDataClicked: {ex.Message}\n{ex.StackTrace}");
                _view?.ShowFeedback(Loc.T("settings.data.export_error"), isError: true);
            }
        }

        /// <summary>
        /// Elimina todos los datos del usuario (nube y dispositivo) tras la confirmación del panel;
        /// la cuenta se conserva y se vuelve al onboarding.
        /// El panel de confirmación es mostrado por la vista antes de invocar este método.
        /// </summary>
        public async Task OnDeleteDataClicked()
        {
            if (_deletingData) return;
            _deletingData = true;
            try
            {
                _view?.ShowFeedback(Loc.T("settings.data.deleting"));
                await Settings.DeleteAllData();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsController] OnDeleteDataClicked: {ex.Message}\n{ex.StackTrace}");
                _view?.ShowFeedback(Loc.T("settings.data.delete_error"), isError: true);
            }
            finally
            {
                _deletingData = false;
            }
        }

        private bool _deletingData;  // evita lanzar el borrado dos veces

        // ── Métodos privados ───────────────────────────────────────────

        private void _subscribeToView()
        {
            if (_view == null) return;

            _view.OnNotificationSettingsChanged += ApplyNotificationSettings;
            _view.OnHapticsSettingsChanged      += ApplyHapticsSettings;
            _view.OnAudioSettingsChanged        += ApplyAudioSettings;
            _view.OnColorblindModeChanged       += ApplyColorblindMode;
            _view.OnLanguageChanged             += ApplyLanguage;
            _view.OnProfileSaved                += _onProfileSavedHandler;
            _view.OnChangePasswordRequested     += _onChangePasswordRequestedHandler;
            _view.OnDeleteAccountConfirmed      += _onDeleteAccountConfirmedHandler;
            _view.OnLogoutRequested             += _onLogoutRequestedHandler;
            _view.OnExportDataClicked           += _onExportDataClickedHandler;
            _view.OnDeleteDataConfirmed         += _onDeleteDataConfirmedHandler;
            _view.OnBackRequested               += _onBackRequestedHandler;
            _view.OnHelpResourcesRequested      += SupportDialog.ShowResources;
            _view.OnDiaryAnalysisChanged        += _onDiaryAnalysisChangedHandler;
        }

        private void _unsubscribeFromView()
        {
            if (_view == null) return;

            _view.OnNotificationSettingsChanged -= ApplyNotificationSettings;
            _view.OnHapticsSettingsChanged      -= ApplyHapticsSettings;
            _view.OnAudioSettingsChanged        -= ApplyAudioSettings;
            _view.OnColorblindModeChanged       -= ApplyColorblindMode;
            _view.OnLanguageChanged             -= ApplyLanguage;
            _view.OnProfileSaved                -= _onProfileSavedHandler;
            _view.OnChangePasswordRequested     -= _onChangePasswordRequestedHandler;
            _view.OnDeleteAccountConfirmed      -= _onDeleteAccountConfirmedHandler;
            _view.OnLogoutRequested             -= _onLogoutRequestedHandler;
            _view.OnExportDataClicked           -= _onExportDataClickedHandler;
            _view.OnDeleteDataConfirmed         -= _onDeleteDataConfirmedHandler;
            _view.OnBackRequested               -= _onBackRequestedHandler;
            _view.OnHelpResourcesRequested      -= SupportDialog.ShowResources;
            _view.OnDiaryAnalysisChanged        -= _onDiaryAnalysisChangedHandler;
        }

        private async Task _loadProfileAsync()
        {
            try
            {
                var profile = await Repository.GetUserProfile();
                if (profile != null)
                {
                    _view?.LoadProfile(profile.Name, profile.Surname, profile.DateOfBirth, profile.Avatar);
                    _view?.LoadDiaryAnalysis(ConsentGate.IsDiaryAnalysisEnabled(profile));
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsController] _loadProfileAsync: {ex.Message}");
            }
        }

        private void _onProfileSavedHandler(string name, string surname, string dob, string avatar)
        {
            if (!DateTime.TryParseExact(dob, "dd/MM/yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateOfBirth))
            {
                _view?.ShowFeedback(Loc.T("settings.profile.date_format_error"), isError: true);
                return;
            }
            Settings.UpdateProfile(name, surname, dateOfBirth, avatar);
            _view?.ShowFeedback(Loc.T("settings.profile.saved"));
        }

        private void _onChangePasswordRequestedHandler(string oldPassword, string newPassword)
            => _ = OnChangePasswordClicked(oldPassword, newPassword);

        private void _onDeleteAccountConfirmedHandler()
            => _ = OnDeleteAccountClicked();

        private void _onLogoutRequestedHandler()
            => OnLogoutClicked();

        private void _onExportDataClickedHandler()
            => _ = OnExportDataClicked();

        private void _onDeleteDataConfirmedHandler()
            => _ = OnDeleteDataClicked();

        private void _onDiaryAnalysisChangedHandler(bool enabled) => _ = _safeSetDiaryAnalysis(enabled);

        private async Task _safeSetDiaryAnalysis(bool enabled)
        {
            try
            {
                await ConsentGate.SetDiaryAnalysis(enabled);
                _view?.ShowFeedback(enabled
                    ? Loc.T("settings.privacy.analysis_on")
                    : Loc.T("settings.privacy.analysis_off"));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SettingsController] _safeSetDiaryAnalysis: {ex.Message}");
                _view?.ShowFeedback(Loc.T("settings.error.save"), isError: true);
            }
        }

        private void _onBackRequestedHandler()
            => AppStateMachine.Instance.TransitionTo(AppState.MainMenu);
    }
}
