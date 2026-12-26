using System;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Localization;
using Lutra.UI.Components;

namespace Lutra.Features.Charts
{
    /// <summary>
    /// Controlador de la exportación: abre el panel cuando ChartsView pide exportar, genera el PDF
    /// (y el ZIP de CSV) con ReportExporter y abre el menú de compartir del sistema. La exportación
    /// la inicia siempre el usuario: el paciente decide con quién comparte su informe.
    /// </summary>
    public class ReportExportController : MonoBehaviour
    {
        [SerializeField] private ChartsController _charts;
        [SerializeField] private ExportPanelView  _view;

        private ExportPeriod _period = ExportPeriod.Last30Days;
        private string       _language;
        private bool         _exporting;

        private void Awake()
        {
            if (_charts == null) _charts = GetComponentInParent<ChartsController>();
            if (_view == null)   _view   = GetComponentInChildren<ExportPanelView>(true);
        }

        private void OnEnable()
        {
            if (_charts != null) _charts.OnExportRequested += _onExportRequested;
            if (_view == null) return;
            _view.OnPeriodSelected    += _onPeriodSelected;
            _view.OnLanguageSelected  += _onLanguageSelected;
            _view.OnGenerateRequested += _onGenerateRequested;
            _view.OnCancelRequested   += _onCancelRequested;
        }

        private void OnDisable()
        {
            if (_charts != null) _charts.OnExportRequested -= _onExportRequested;
            if (_view == null) return;
            _view.OnPeriodSelected    -= _onPeriodSelected;
            _view.OnLanguageSelected  -= _onLanguageSelected;
            _view.OnGenerateRequested -= _onGenerateRequested;
            _view.OnCancelRequested   -= _onCancelRequested;
        }

        // ── Handlers ───────────────────────────────────────────────────

        /// <summary>Por defecto, últimos 30 días; si en Estadísticas se ve la semana o todo, ese mismo periodo.</summary>
        private void _onExportRequested()
        {
            if (_charts != null)
            {
                switch (_charts.CurrentPeriod)
                {
                    case ChartPeriod.Week:    _period = ExportPeriod.Last7Days;  break;
                    case ChartPeriod.AllTime: _period = ExportPeriod.AllTime;    break;
                    default:                  _period = ExportPeriod.Last30Days; break;
                }
            }
            _language = Loc.Language == Languages.English ? Languages.English : Languages.Spanish;
            _view?.Show(_period, _language);
        }

        private void _onPeriodSelected(ExportPeriod period)
        {
            _period = period;
            _view?.SetSelectedPeriod(period);
        }

        private void _onLanguageSelected(string language)
        {
            _language = language;
            _view?.SetSelectedLanguage(language);
        }

        private void _onCancelRequested()
        {
            if (!_exporting) _view?.Hide();
        }

        private void _onGenerateRequested(bool includeNotes, bool includeCsv) => _ = _safeExport(includeNotes, includeCsv);

        private async Task _safeExport(bool includeNotes, bool includeCsv)
        {
            if (_exporting) return;
            _exporting = true;
            _view?.SetBusy(true, Loc.T("export.generating"));

            try
            {
                var texts = Loc.For(_language);
                var files = await ReportExporter.ExportAsync(_period, includeNotes, includeCsv, texts);
                _view?.Hide();
                FileSharer.Share(files, texts.T("export.share_subject"),
                                 texts.T("export.share_text"));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ReportExportController] _safeExport: {ex.Message}\n{ex.StackTrace}");
                _view?.SetBusy(false, null);
                ToastNotification.ShowError(Loc.T("export.error"));
            }
            finally
            {
                _exporting = false;
            }
        }
    }
}
