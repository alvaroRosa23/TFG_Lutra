using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Localization;
using Lutra.UI.Components;
using Lutra.UI.Theme;

namespace Lutra.Features.Charts
{
    /// <summary>
    /// Panel de exportación del informe (docs/PROFESSIONAL_REPORT.md §4.1): periodo (7 días, 30 días,
    /// 3 meses, todo), idioma del informe, incluir notas y diario (desmarcado por defecto), incluir datos en bruto
    /// (marcado) y Generar / Cancelar. Sin lógica: la lleva ReportExportController.
    /// </summary>
    public class ExportPanelView : MonoBehaviour
    {
        [Tooltip("Raíz del panel (con fondo que bloquee la pantalla). Empieza desactivado.")]
        [SerializeField] private GameObject _panel;

        [Header("Periodo")]
        [SerializeField] private Button _last7Button;
        [SerializeField] private Button _last30Button;
        [SerializeField] private Button _last90Button;
        [SerializeField] private Button _allTimeButton;
        [SerializeField] private Color  _unselectedColor = Color.white;

        [Header("Opciones")]
        [SerializeField] private Toggle _includeNotesToggle;
        [SerializeField] private Toggle _includeCsvToggle;

        [Header("Acciones")]
        [SerializeField] private Button          _generateButton;
        [SerializeField] private Button          _cancelButton;
        [SerializeField] private TextMeshProUGUI _statusLabel;

        public event Action<ExportPeriod> OnPeriodSelected;
        public event Action<string>       OnLanguageSelected;    // código de Languages
        public event Action<bool, bool>   OnGenerateRequested;   // incluir notas, incluir CSV
        public event Action               OnCancelRequested;

        // Fila de idioma: se crea a partir de la de periodo (mismo aspecto, sin tocar la escena)
        private Button _spanishButton;
        private Button _englishButton;

        private void Awake()
        {
            _createLanguageRow();
            _last7Button?.onClick.AddListener(()   => OnPeriodSelected?.Invoke(ExportPeriod.Last7Days));
            _last30Button?.onClick.AddListener(()  => OnPeriodSelected?.Invoke(ExportPeriod.Last30Days));
            _last90Button?.onClick.AddListener(()  => OnPeriodSelected?.Invoke(ExportPeriod.Last90Days));
            _allTimeButton?.onClick.AddListener(() => OnPeriodSelected?.Invoke(ExportPeriod.AllTime));
            _generateButton?.onClick.AddListener(() => OnGenerateRequested?.Invoke(
                _includeNotesToggle != null && _includeNotesToggle.isOn,
                _includeCsvToggle == null || _includeCsvToggle.isOn));
            _cancelButton?.onClick.AddListener(() => OnCancelRequested?.Invoke());

            if (_panel != null) _panel.SetActive(false);
        }

        private void OnDestroy()
        {
            _spanishButton?.onClick.RemoveAllListeners();
            _englishButton?.onClick.RemoveAllListeners();
            _last7Button?.onClick.RemoveAllListeners();
            _last30Button?.onClick.RemoveAllListeners();
            _last90Button?.onClick.RemoveAllListeners();
            _allTimeButton?.onClick.RemoveAllListeners();
            _generateButton?.onClick.RemoveAllListeners();
            _cancelButton?.onClick.RemoveAllListeners();
        }

        /// <summary>Abre el panel con las opciones por defecto.</summary>
        public void Show(ExportPeriod period, string language)
        {
            _includeNotesToggle?.SetIsOnWithoutNotify(false);
            _includeCsvToggle?.SetIsOnWithoutNotify(true);
            SetSelectedPeriod(period);
            SetSelectedLanguage(language);
            SetBusy(false, null);
            if (_panel != null)
            {
                _panel.SetActive(true);
                _panel.transform.SetAsLastSibling();
            }
        }

        public void Hide()
        {
            if (_panel != null) _panel.SetActive(false);
        }

        public void SetSelectedPeriod(ExportPeriod period)
        {
            _setColor(_last7Button,   period == ExportPeriod.Last7Days);
            _setColor(_last30Button,  period == ExportPeriod.Last30Days);
            _setColor(_last90Button,  period == ExportPeriod.Last90Days);
            _setColor(_allTimeButton, period == ExportPeriod.AllTime);
        }

        public void SetSelectedLanguage(string language)
        {
            _setColor(_spanishButton, language == Languages.Spanish);
            _setColor(_englishButton, language == Languages.English);
        }

        /// <summary>Bloquea el panel mientras se genera; <paramref name="status"/> null oculta el texto.</summary>
        public void SetBusy(bool busy, string status)
        {
            if (_generateButton != null) _generateButton.interactable = !busy;
            if (_cancelButton != null)   _cancelButton.interactable   = !busy;
            if (_statusLabel != null)
            {
                _statusLabel.gameObject.SetActive(!string.IsNullOrEmpty(status));
                _statusLabel.text = status ?? string.Empty;
            }
        }

        // ── Fila de idioma ─────────────────────────────────────────────

        /// <summary>Copia el título y la fila de periodo justo debajo, con dos botones: Español / English.</summary>
        private void _createLanguageRow()
        {
            if (_last7Button == null || _last30Button == null) return;

            Transform periodRow = _last7Button.transform.parent;
            if (periodRow == null || _last30Button.transform.parent != periodRow) return;

            int index = periodRow.GetSiblingIndex();
            if (index > 0 && periodRow.parent.GetChild(index - 1).GetComponent<TMP_Text>() is TMP_Text periodTitle)
            {
                var title = Instantiate(periodTitle, periodRow.parent, false);
                title.name = "LanguageTitleLabel";
                title.transform.SetSiblingIndex(++index);
                title.GetComponent<LocalizedText>()?.SetKey("export.language");
            }

            Transform row = Instantiate(periodRow, periodRow.parent, false);
            row.name = "LanguageRow";
            row.SetSiblingIndex(index + 1);

            var buttons = row.GetComponentsInChildren<Button>(true);
            for (int i = 2; i < buttons.Length; i++) Destroy(buttons[i].gameObject);
            _spanishButton = _setUpLanguageButton(buttons[0], "Español", Languages.Spanish);
            _englishButton = _setUpLanguageButton(buttons[1], "English", Languages.English);
        }

        /// <summary>El nombre de cada idioma va en su propio idioma: no se traduce.</summary>
        private Button _setUpLanguageButton(Button button, string label, string language)
        {
            var text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.GetComponent<LocalizedText>()?.SetKey(null);
                text.text = label;
            }
            button.name = $"Button_{language}";
            button.onClick.AddListener(() => OnLanguageSelected?.Invoke(language));
            return button;
        }

        private void _setColor(Button button, bool selected)
        {
            if (button != null)
                SelectionStyle.ApplyFill(button.targetGraphic, selected, _unselectedColor);
        }
    }
}
