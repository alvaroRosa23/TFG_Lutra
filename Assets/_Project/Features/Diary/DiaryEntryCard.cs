using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Data.Models;
using Lutra.Core.Localization;

namespace Lutra.Features.Diary
{
    /// <summary>
    /// Tarjeta de una entrada en la lista del diario. La tarjeta no es pulsable: la edición y el
    /// borrado se hacen con sus dos botones, a la izquierda de la carita del ánimo de ese día
    /// (oculta si ese día no hubo check-in).
    /// </summary>
    public class DiaryEntryCard : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _dateLabel;
        [SerializeField] private TextMeshProUGUI _previewLabel;
        [Tooltip("Carita del ánimo del día")]
        [SerializeField] private Image           _emotionDot;
        [SerializeField] private Button          _editButton;
        [SerializeField] private Button          _deleteButton;

        public Action<DiaryEntry> OnEditClicked;
        public Action<DiaryEntry> OnDeleteClicked;

        private DiaryEntry _entry;

        private void Awake()
        {
            _editButton?.onClick.AddListener(() => OnEditClicked?.Invoke(_entry));
            _deleteButton?.onClick.AddListener(() => OnDeleteClicked?.Invoke(_entry));
        }

        private void OnDestroy()
        {
            _editButton?.onClick.RemoveAllListeners();
            _deleteButton?.onClick.RemoveAllListeners();
        }

        public void SetupCard(DiaryEntry entry, Sprite moodIcon)
        {
            _entry = entry;

            if (_titleLabel != null)
                _titleLabel.text = string.IsNullOrEmpty(entry.Title) ? Loc.T("diary.untitled") : entry.Title;

            if (_dateLabel != null)
            {
                // Con el año si la entrada no es de este año
                string dateStr = Loc.T(entry.Date.Year == DateTime.Today.Year ? "diary.date" : "diary.date_year", ("date", entry.Date));
                if (!string.IsNullOrEmpty(dateStr))
                    dateStr = char.ToUpper(dateStr[0]) + dateStr.Substring(1);
                _dateLabel.text = dateStr;
            }

            if (_previewLabel != null)
                _previewLabel.text = entry.Content?.Length > 80
                    ? entry.Content.Substring(0, 80) + "..."
                    : entry.Content ?? "";

            if (_emotionDot != null)
            {
                _emotionDot.enabled = moodIcon != null;
                if (moodIcon != null)
                {
                    _emotionDot.sprite         = moodIcon;
                    _emotionDot.color          = Color.white;
                    _emotionDot.preserveAspect = true;
                }
            }
        }
    }
}
