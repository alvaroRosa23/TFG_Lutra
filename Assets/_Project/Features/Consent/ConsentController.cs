using System;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Systems;
using Lutra.UI.Components;
using Lutra.Core.Localization;

namespace Lutra.Features.Consent
{
    /// <summary>
    /// Controlador del consentimiento. Aceptar → guarda versión, fecha y preferencia del análisis
    /// del diario (ConsentGate), termina el registro si era una cuenta nueva y continúa al destino
    /// pendiente. No aceptar → cierra sesión (sin consentimiento no se pueden registrar datos de
    /// bienestar); si la cuenta se acaba de crear, se borra (RegistrationFlow).
    /// </summary>
    public class ConsentController : MonoBehaviour
    {
        [SerializeField] private ConsentView _view;

        private bool _saving;

        private void Awake()
        {
            if (_view == null)
                _view = GetComponentInChildren<ConsentView>();
        }

        private void OnEnable()
        {
            if (_view == null) return;
            _view.OnContinueRequested += _onContinueRequested;
            _view.OnDeclineRequested  += _onDeclineRequested;
        }

        private void OnDisable()
        {
            if (_view == null) return;
            _view.OnContinueRequested -= _onContinueRequested;
            _view.OnDeclineRequested  -= _onDeclineRequested;
        }

        public void OpenConsent()
        {
            _saving = false;
            _view?.Show(ConsentTexts.Title, ConsentTexts.Body,
                        ConsentTexts.RequiredCheck, ConsentTexts.DiaryAnalysisCheck);
        }

        private void _onContinueRequested(bool diaryAnalysis) => _ = _safeAccept(diaryAnalysis);

        private async Task _safeAccept(bool diaryAnalysis)
        {
            if (_saving) return;
            _saving = true;
            _view?.SetBusy(true);

            try
            {
                await ConsentGate.SaveConsent(diaryAnalysis);
                RegistrationFlow.Complete();
                AppStateMachine.Instance.TransitionTo(ConsentGate.PendingTarget);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ConsentController] _safeAccept: {ex.Message}");
                ToastNotification.ShowError(Loc.T("common.error.save"));
                _view?.SetBusy(false);
            }
            finally
            {
                _saving = false;
            }
        }

        private void _onDeclineRequested()
        {
            if (_saving) return;
            _ = _safeDecline();
        }

        private async Task _safeDecline()
        {
            _saving = true;
            _view?.SetBusy(true);
            try
            {
                if (RegistrationFlow.IsPending)
                {
                    await RegistrationFlow.CancelAsync();
                    ToastNotification.ShowInfo(ConsentTexts.RegistrationCancelledToast);
                }
                else
                {
                    ServiceLocator.Get<AuthManager>().Logout();
                    ToastNotification.ShowInfo(ConsentTexts.DeclinedToast);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ConsentController] _safeDecline: {ex.Message}");
                ServiceLocator.Get<AuthManager>().Logout();
            }
            finally
            {
                _saving = false;
                _view?.SetBusy(false);
            }
            AppStateMachine.Instance.TransitionTo(AppState.Login);
        }
    }
}
