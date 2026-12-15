using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Audio;
using Lutra.Core.Data.Models;

namespace Lutra.Features.EmotionCheck
{
    /// <summary>
    /// Vista del check-in emocional. Gestiona los 5 niveles de ánimo, los tags de emoción
    /// y motivo y el botón de confirmar. La foto queda como "Próximamente" (botón desactivado).
    /// No contiene lógica de negocio; delega en EmotionCheckController.
    /// </summary>
    public class EmotionCheckView : MonoBehaviour
    {
        // ── Referencias ────────────────────────────────────────────────

        [Header("Header")]
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _dateLabel;
        [SerializeField] private Button          _backButton;

        [Header("Mood - 5 caritas")]
        [SerializeField] private Button[] _moodButtons;
        [SerializeField] private Image[]  _moodButtonImages;
        [SerializeField] private Color    _moodSelectedColor;
        [SerializeField] private Color    _moodNormalColor;

        [Header("Emociones")]
        [SerializeField] private Transform   _emotionTagsContainer;
        [SerializeField] private GameObject  _emotionTagPrefab;

        [Header("Motivo")]
        [SerializeField] private Transform      _motiveTagsContainer;
        [SerializeField] private GameObject     _motiveTagPrefab;
        [SerializeField] private Button         _otherMotiveButton;
        [SerializeField] private GameObject     _otherMotiveInputPanel;
        [SerializeField] private TMP_InputField _otherMotiveInput;

        [Header("Foto (próximamente)")]
        [SerializeField] private Button     _addPhotoButton;
        [SerializeField] private GameObject _photoPreviewPanel;

        [Header("Confirmar")]
        [SerializeField] private Button          _confirmButton;
        [SerializeField] private TextMeshProUGUI _errorLabel;

        [Header("Tag Colors")]
        [SerializeField] private Color _emotionTagNormalColor   = new Color(0.88f, 0.88f, 0.88f, 1f);
        [SerializeField] private Color _emotionTagSelectedColor  = new Color(0.2705882f, 0.4627451f, 0.3882353f, 1f);
        [SerializeField] private Color _motiveTagNormalColor    = new Color(0.88f, 0.88f, 0.88f, 1f);
        [SerializeField] private Color _motiveTagSelectedColor   = new Color(0.2705882f, 0.4627451f, 0.3882353f, 1f);

        [SerializeField] private EmotionCheckController _controller;

        // ── Estado ─────────────────────────────────────────────────────

        private int          _selectedMoodLevel  = 0;
        private EmotionType? _selectedEmotion = null;
        private bool         _emotionSelected    = false;
        private List<string> _selectedEmotionTags = new();
        private List<string> _selectedMotiveTags  = new();

        private List<EmotionTagButton> _emotionTagButtons = new();
        private List<EmotionTagButton> _motiveTagButtons  = new();

        // ── Unity lifecycle ────────────────────────────────────────────

        private void Awake()
        {
            Debug.Log($"[EmotionCheckView] Awake. " +
                      $"Container: {_emotionTagsContainer != null}, " +
                      $"Prefab: {_emotionTagPrefab != null}");
            _registerMoodButtons();
            _registerActionButtons();
            _registerExtras();
            _updateConfirmButton();
        }

        private void Start()
        {
            LoadEmotionTags();
        }

        private void OnDestroy()
        {
            if (_moodButtons != null)
                foreach (var btn in _moodButtons)
                    btn?.onClick.RemoveAllListeners();

            _backButton?.onClick.RemoveAllListeners();
            _confirmButton?.onClick.RemoveAllListeners();
            _otherMotiveButton?.onClick.RemoveAllListeners();
            _otherMotiveInput?.onEndEdit.RemoveAllListeners();
        }

        // ── API pública ────────────────────────────────────────────────

        public void SetTitle(string title)
        {
            if (_titleLabel != null) _titleLabel.text = title;
        }

        public void SetDate(DateTime date)
        {
            if (_dateLabel != null)
                _dateLabel.text = date.ToString("dd MMMM  HH:mm",
                    new CultureInfo("es-ES"));
        }

        public void ResetAll()
        {
            _selectedMoodLevel = 0;
            _selectedEmotion   = null;
            _emotionSelected   = false;
            _selectedEmotionTags.Clear();
            _selectedMotiveTags.Clear();
            ClearError();

            foreach (var btn in _emotionTagButtons)
                if (btn != null) btn.SetSelected(false);
            foreach (var btn in _motiveTagButtons)
                if (btn != null) btn.SetSelected(false);

            if (_otherMotiveInputPanel != null)
            {
                _otherMotiveInputPanel.SetActive(false);
                if (_otherMotiveInput != null)
                    _otherMotiveInput.text = "";
            }
            if (_photoPreviewPanel != null)
                _photoPreviewPanel.SetActive(false);

            if (_moodButtonImages != null)
                foreach (var img in _moodButtonImages)
                    if (img != null) img.color = _moodNormalColor;

            _updateConfirmButton();
            _ = _refreshLayoutNextFrame();
        }

        /// <summary>
        /// Recrea los tags de motivo: los fijos y después las aficiones del perfil, sin repetir
        /// (MotiveTags.ForProfile).
        /// </summary>
        public void LoadUserHobbies(List<HobbyType> hobbies)
        {
            if (_motiveTagsContainer == null) return;

            for (int i = _motiveTagsContainer.childCount - 1; i >= 0; i--)
                DestroyImmediate(_motiveTagsContainer.GetChild(i).gameObject);
            Debug.Log($"[LoadUserHobbies] Container limpio. " +
                      $"Hijos restantes: {_motiveTagsContainer.childCount}");
            _motiveTagButtons.Clear();
            _selectedMotiveTags.Clear();

            foreach (var (key, display) in MotiveTags.ForProfile(hobbies))
                _spawnMotiveTag(key, display);

            // Forzar recálculo del layout en orden correcto
            Canvas.ForceUpdateCanvases();

            var containers = new Transform[]
            {
                _emotionTagsContainer,
                _motiveTagsContainer,
            };

            foreach (var container in containers)
            {
                if (container == null) continue;
                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    container.GetComponent<RectTransform>());

                var parent = container.parent?.GetComponent<RectTransform>();
                if (parent != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
            }

            // Recalcular el Content del ScrollView
            var scrollContent = _emotionTagsContainer
                ?.GetComponentInParent<ScrollRect>()
                ?.content;
            if (scrollContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContent);

            Canvas.ForceUpdateCanvases();
        }

        /// <summary>Instancia los 8 EmotionType como tags, todos visibles en la misma cuadrícula.</summary>
        public void LoadEmotionTags()
        {
            if (_emotionTagPrefab == null || _emotionTagsContainer == null) return;

            for (int i = _emotionTagsContainer.childCount - 1; i >= 0; i--)
                DestroyImmediate(_emotionTagsContainer.GetChild(i).gameObject);

            Debug.Log($"[LoadEmotionTags] Container limpio. " +
                      $"Hijos restantes: {_emotionTagsContainer.childCount}");

            _emotionTagButtons.Clear();

            foreach (EmotionType emotion in Enum.GetValues(typeof(EmotionType)))
            {
                var go = Instantiate(_emotionTagPrefab, _emotionTagsContainer, false);

                var btn = go.GetComponent<EmotionTagButton>();
                if (btn == null) continue;

                string key            = emotion.ToString();
                var    capturedEmotion = emotion;
                btn.Initialize(key, emotion.ToDisplayName(),
                    _emotionTagNormalColor, _emotionTagSelectedColor);

                btn.OnToggled = (value, isSelected) =>
                {
                    if (isSelected)
                    {
                        foreach (var otherBtn in _emotionTagButtons)
                        {
                            if (otherBtn != btn && otherBtn != null)
                                otherBtn.SetSelected(false);
                        }

                        _selectedEmotion = capturedEmotion;
                        _emotionSelected = true;
                        _selectedEmotionTags.Clear();
                        _selectedEmotionTags.Add(value);
                    }
                    else
                    {
                        _selectedEmotionTags.Remove(value);
                        if (_selectedEmotionTags.Count == 0)
                        {
                            _emotionSelected = false;
                            _selectedEmotion = null;
                        }
                    }
                    _updateConfirmButton();
                };

                _emotionTagButtons.Add(btn);
            }


            // Forzar recálculo del layout en orden correcto
            Canvas.ForceUpdateCanvases();

            var containers = new Transform[]
            {
                _emotionTagsContainer,
                _motiveTagsContainer,
            };

            foreach (var container in containers)
            {
                if (container == null) continue;
                LayoutRebuilder.ForceRebuildLayoutImmediate(
                    container.GetComponent<RectTransform>());

                var parent = container.parent?.GetComponent<RectTransform>();
                if (parent != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
            }

            // Recalcular el Content del ScrollView
            var scrollContent = _emotionTagsContainer
                ?.GetComponentInParent<ScrollRect>()
                ?.content;
            if (scrollContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContent);

            Canvas.ForceUpdateCanvases();
        }

        public void ForceLayoutRefresh()
        {
            Canvas.ForceUpdateCanvases();
            var scrollRect = GetComponentInParent<ScrollRect>();
            if (scrollRect?.content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
            Canvas.ForceUpdateCanvases();
        }

        public int          GetSelectedMoodLevel()     => _selectedMoodLevel;
        public EmotionType  GetSelectedEmotion()       => _selectedEmotion ?? EmotionType.Calm;
        public bool         IsEmotionSelected()        => _selectedEmotion.HasValue;
        public List<string> GetSelectedEmotionTags()   => _selectedEmotionTags;
        public List<string> GetSelectedMotiveTags()    => _selectedMotiveTags;

        public void ShowError(string msg)
        {
            AudioManager.Play(SoundId.UiError);
            if (_errorLabel == null) return;
            _errorLabel.gameObject.SetActive(true);
            _errorLabel.text = msg;
        }

        public void ClearError()
        {
            if (_errorLabel == null) return;
            _errorLabel.text = "";
            _errorLabel.gameObject.SetActive(false);
        }

        // ── Métodos privados ───────────────────────────────────────────

        private void _updateConfirmButton()
        {
            if (_confirmButton == null) return;

            bool canConfirm = _selectedMoodLevel > 0 && _emotionSelected;
            _confirmButton.interactable = canConfirm;

            var img = _confirmButton.GetComponent<Image>();
            if (img != null)
                img.color = canConfirm
                    ? Color.white
                    : new Color(0.5f, 0.5f, 0.5f, 0.5f);
        }

        private void _registerMoodButtons()
        {
            if (_moodButtons == null) return;
            for (int i = 0; i < _moodButtons.Length; i++)
            {
                int capturedLevel = i + 1;
                int capturedIndex = i;
                _moodButtons[i]?.onClick.AddListener(() =>
                    _selectMood(capturedLevel, capturedIndex));
            }
        }

        private void _selectMood(int level, int index)
        {
            Debug.Log($"[EmotionCheckView] Mood seleccionado: level={level}, index={index}");
            _selectedMoodLevel = level;

            if (_moodButtonImages == null) return;
            for (int i = 0; i < _moodButtonImages.Length; i++)
            {
                Debug.Log($"[EmotionCheckView] MoodImage[{i}]: " +
                          $"{(_moodButtonImages[i] != null ? _moodButtonImages[i].name : "NULL")}");

                if (_moodButtonImages[i] != null)
                {
                    Color newColor = (i == index) ? _moodSelectedColor : _moodNormalColor;
                    _moodButtonImages[i].color = newColor;
                    Debug.Log($"[EmotionCheckView] Aplicando color {newColor} a imagen {i}");
                }
            }
            ClearError();
            _updateConfirmButton();
        }

        private void _registerActionButtons()
        {
            _backButton?.onClick.AddListener(() => _controller?.OnBackClicked());

            _confirmButton?.onClick.AddListener(() => _ = _safeConfirm());
        }

        private async Task _safeConfirm()
        {
            try
            {
                if (_controller != null)
                    await _controller.OnConfirmClicked();
            }
            catch (Exception ex)
            { Debug.LogError($"[EmotionCheckView] _confirmButton: {ex.Message}"); }
        }

        private void _registerExtras()
        {
            _otherMotiveButton?.onClick.AddListener(() =>
            {
                bool newState = !_otherMotiveInputPanel.activeSelf;
                _otherMotiveInputPanel.SetActive(newState);
                _ = _refreshLayoutNextFrame();
            });

            _otherMotiveInput?.onEndEdit.AddListener(text =>
            {
                string trimmed = text?.Trim();
                if (!string.IsNullOrEmpty(trimmed) && !_selectedMotiveTags.Contains(trimmed))
                    _selectedMotiveTags.Add(trimmed);
                if (_otherMotiveInput != null)
                    _otherMotiveInput.text = "";
            });

            // Las fotos no se implementan: el botón se ve desactivado con "Próximamente" debajo
            if (_addPhotoButton != null) _addPhotoButton.interactable = false;
        }

        private async Task _refreshLayoutNextFrame()
        {
            await Task.Yield();
            Canvas.ForceUpdateCanvases();
            // La vista no cuelga del ScrollView: se recalcula de dentro hacia fuera
            foreach (var container in new[] { _emotionTagsContainer, _motiveTagsContainer })
            {
                if (container is not RectTransform rt) continue;
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                if (rt.parent is RectTransform parentRt)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
            }
            var scrollContent = _emotionTagsContainer != null
                ? _emotionTagsContainer.GetComponentInParent<ScrollRect>()?.content
                : null;
            if (scrollContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContent);
            Canvas.ForceUpdateCanvases();
        }

        private void _spawnMotiveTag(string value, string displayText)
        {
            if (_motiveTagPrefab == null || _motiveTagsContainer == null) return;

            var go  = Instantiate(_motiveTagPrefab, _motiveTagsContainer, false);
            var btn = go.GetComponent<EmotionTagButton>();
            if (btn == null) return;

            btn.Initialize(value, displayText, _motiveTagNormalColor, _motiveTagSelectedColor);
            btn.OnToggled = (v, isSelected) =>
            {
                if (isSelected)
                {
                    if (!_selectedMotiveTags.Contains(v))
                        _selectedMotiveTags.Add(v);
                }
                else
                {
                    _selectedMotiveTags.Remove(v);
                }
            };
            _motiveTagButtons.Add(btn);
        }
    }
}
