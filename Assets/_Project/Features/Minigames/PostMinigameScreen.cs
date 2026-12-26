using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Architecture;
using Lutra.Core.Audio;
using Lutra.Core.Data.Models;
using Lutra.Core.Data.Persistence;
using Lutra.Features.Charts;
using Lutra.Minigames;
using Lutra.UI.Components;
using Lutra.UI.Screens;
using Lutra.UI.Theme;
using Lutra.Core.Localization;

namespace Lutra.Features.Minigames
{
    /// <summary>
    /// Pantalla de resultados que aparece al terminar un minijuego (AppState.MinigameActive).
    /// Lee MinigameLoader.LastOutcome al recibir el foco (la sesión ya está guardada) y muestra
    /// puntuación, récord, duración, monedas y un mensaje positivo. El usuario puede registrar
    /// su ánimo con las 5 caritas (MoodAfter) y cómo se siente (EmotionAfter), jugar otra vez o volver.
    /// </summary>
    public class PostMinigameScreen : UIScreen
    {
        // ── AppState ───────────────────────────────────────────────────

        public override AppState ScreenState => AppState.MinigameActive;

        // ── Referencias serializadas ───────────────────────────────────

        [Header("Resultado")]
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _scoreLabel;
        [SerializeField] private TextMeshProUGUI _recordLabel;
        [SerializeField] private GameObject      _newRecordBadge;
        [SerializeField] private TextMeshProUGUI _durationLabel;
        [SerializeField] private TextMeshProUGUI _coinsLabel;
        [SerializeField] private TextMeshProUGUI _messageLabel;

        [Header("Ánimo post-sesión (5 caritas: índice 0 = muy mal … 4 = muy bien)")]
        [SerializeField] private Button[] _moodButtons;
        [SerializeField] private Image[]  _moodButtonImages;

        [Header("Emoción post-sesión (mismo índice)")]
        [SerializeField] private Button[]      _emotionButtons;
        [SerializeField] private EmotionType[] _emotionTypes;
        [SerializeField] private Color         _emotionUnselectedColor = Color.white;  // elegida: SelectionStyle.Fill

        [Header("Navegación")]
        [SerializeField] private Button _playAgainButton;
        [SerializeField] private Button _backButton;

        // ── Servicios (lazy) ───────────────────────────────────────────

        private DataRepository _repo;
        private DataRepository Repo => _repo ??= ServiceLocator.Get<DataRepository>();

        private MinigameLoader _loader;
        private MinigameLoader Loader => _loader ??= ServiceLocator.Get<MinigameLoader>();

        /// <summary>Mensajes por emoción en la tabla: postgame.message.{emoción}.1, .2…</summary>
        private const int MessagesPerEmotion = 2;

        // ── Estado ─────────────────────────────────────────────────────

        private MinigameOutcome _outcome;
        private EmotionType?    _selectedEmotion;
        private int?            _selectedMood;
        private bool            _navigating;

        // ── Unity lifecycle ────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();
            _registerMoodButtons();
            _ensureButtonForEveryEmotion();
            _registerEmotionButtons();

            _playAgainButton?.onClick.AddListener(_onPlayAgainClicked);
            _backButton?.onClick.AddListener(_onBackClicked);
        }

        private void OnDestroy()
        {
            if (_moodButtons != null)
                foreach (var btn in _moodButtons)
                    btn?.onClick.RemoveAllListeners();

            if (_emotionButtons != null)
                foreach (var btn in _emotionButtons)
                    btn?.onClick.RemoveAllListeners();

            _playAgainButton?.onClick.RemoveAllListeners();
            _backButton?.onClick.RemoveAllListeners();
        }

        // ── UIScreen overrides ─────────────────────────────────────────

        public override void OnScreenFocused()
        {
            _navigating = false;
            _selectedEmotion = null;
            _selectedMood    = null;
            _refreshMoodButtons();
            _refreshEmotionButtons();
            _refreshEmotionNames();

            ShowOutcome(Loader?.LastOutcome);
        }

        // ── API pública ────────────────────────────────────────────────

        private MinigameOutcome _soundedOutcome;  // resultado cuyo sonido ya ha sonado

        /// <summary>Muestra el resultado de la última partida.</summary>
        public void ShowOutcome(MinigameOutcome outcome)
        {
            _outcome = outcome;

            if (outcome?.Session == null)
            {
                Debug.LogWarning("[PostMinigameScreen] No hay resultado de minijuego que mostrar");
                return;
            }

            var session = outcome.Session;
            int score = MinigameOutcome.ToDisplayScore(session.RelaxationScore);

            _setText(_titleLabel, outcome.DisplayName);
            _setText(_scoreLabel, Loc.T("game.score", ("score", score)));
            _setText(_recordLabel, _buildRecordText(outcome));
            _setText(_durationLabel, ChartsCalculator.FormatDuration(Mathf.RoundToInt(session.DurationSeconds)));
            _setText(_coinsLabel, outcome.CoinsEarned > 0 ? Loc.Plural("units.coins_plus", outcome.CoinsEarned) : string.Empty);
            _setText(_messageLabel, _pickMessage(session.EmotionBefore));

            if (_newRecordBadge != null)
                _newRecordBadge.SetActive(outcome.IsNewRecord);

            // Suena una vez por partida (no al volver a esta pantalla con el mismo resultado)
            if (!ReferenceEquals(outcome, _soundedOutcome))
            {
                _soundedOutcome = outcome;
                AudioManager.Play(outcome.IsNewRecord ? SoundId.NewRecord : SoundId.MinigameCompleted);
                if (outcome.CoinsEarned > 0) AudioManager.Play(SoundId.CoinsEarned);
            }
        }

        // ── Handlers ───────────────────────────────────────────────────

        private void _onMoodSelected(int level)
        {
            _selectedMood = level;
            _refreshMoodButtons();
            _ = _safeSaveMoodAfter(level);
        }

        private async Task _safeSaveMoodAfter(int level)
        {
            try
            {
                var session = _outcome?.Session;
                if (session == null) return;

                session.MoodAfter = level;
                await Repo.UpdateMinigameSession(session);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PostMinigameScreen] _safeSaveMoodAfter: {ex.Message}");
                ToastNotification.ShowError(Loc.T("postgame.error.mood"));
            }
        }

        private void _onEmotionSelected(EmotionType emotion)
        {
            _selectedEmotion = emotion;
            _refreshEmotionButtons();
            _ = _safeSaveEmotionAfter(emotion);
        }

        private async Task _safeSaveEmotionAfter(EmotionType emotion)
        {
            try
            {
                var session = _outcome?.Session;
                if (session == null) return;

                session.EmotionAfter = emotion;
                await Repo.UpdateMinigameSession(session);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PostMinigameScreen] _safeSaveEmotionAfter: {ex.Message}");
                ToastNotification.ShowError(Loc.T("postgame.error.mood"));
            }
        }

        private void _onPlayAgainClicked() => _ = _safePlayAgain();

        private async Task _safePlayAgain()
        {
            if (_navigating || _outcome?.Session == null) return;
            _navigating = true;

            try
            {
                var session = _outcome.Session;
                EmotionType emotion = _selectedEmotion ?? session.EmotionBefore;

                // Volver primero a Minijuegos: la escena aditiva se dibuja encima de esa pantalla
                AppStateMachine.Instance.TransitionTo(AppState.Minigames);
                await Loader.LoadMinigame(session.MinigameId, emotion);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PostMinigameScreen] _safePlayAgain: {ex.Message}");
                ToastNotification.ShowError(Loc.T("common.error.generic"));
            }
            finally
            {
                _navigating = false;
            }
        }

        private void _onBackClicked()
        {
            if (_navigating) return;
            AppStateMachine.Instance.TransitionTo(AppState.Minigames);
        }

        // ── Métodos privados ───────────────────────────────────────────

        private static string _buildRecordText(MinigameOutcome outcome)
        {
            if (!outcome.PreviousBestScore.HasValue)
                return Loc.T("postgame.first");

            int previous = MinigameOutcome.ToDisplayScore(outcome.PreviousBestScore.Value);
            return Loc.T(outcome.IsNewRecord ? "postgame.previous_record" : "postgame.record", ("score", previous));
        }

        private static string _pickMessage(EmotionType emotion)
        {
            int index = UnityEngine.Random.Range(1, MessagesPerEmotion + 1);
            return Loc.T($"postgame.message.{emotion.ToString().ToLowerInvariant()}.{index}");
        }

        private void _registerMoodButtons()
        {
            if (_moodButtons == null) return;

            for (int i = 0; i < _moodButtons.Length; i++)
            {
                int level = i + 1;
                _moodButtons[i]?.onClick.AddListener(() => _onMoodSelected(level));
            }
        }

        private void _refreshMoodButtons()
        {
            if (_moodButtonImages == null) return;

            for (int i = 0; i < _moodButtonImages.Length; i++)
            {
                bool selected = _selectedMood.HasValue && _selectedMood.Value == i + 1;
                SelectionStyle.ApplyIcon(_moodButtonImages[i], selected, _selectedMood.HasValue);
            }
        }

        /// <summary>
        /// Si alguna emoción del enum no tiene botón en la escena (p. ej. Cansancio, añadida
        /// después), se crea copiando el último botón en el mismo contenedor: la rejilla lo coloca.
        /// </summary>
        private void _ensureButtonForEveryEmotion()
        {
            if (_emotionButtons == null || _emotionTypes == null) return;

            var buttons = new List<Button>(_emotionButtons);
            var types   = new List<EmotionType>(_emotionTypes);
            int count   = Mathf.Min(buttons.Count, types.Count);
            buttons.RemoveRange(count, buttons.Count - count);
            types.RemoveRange(count, types.Count - count);

            Button template = null;
            for (int i = buttons.Count - 1; i >= 0 && template == null; i--) template = buttons[i];
            if (template == null) return;

            bool added = false;
            foreach (EmotionType emotion in Enum.GetValues(typeof(EmotionType)))
            {
                if (types.Contains(emotion)) continue;

                var copy = Instantiate(template, template.transform.parent, false);
                copy.name = $"Button{emotion}";
                copy.onClick.RemoveAllListeners();

                buttons.Add(copy);
                types.Add(emotion);
                added = true;
            }

            if (!added) return;
            _emotionButtons = buttons.ToArray();
            _emotionTypes   = types.ToArray();
        }

        private void _refreshEmotionNames()
        {
            if (_emotionButtons == null || _emotionTypes == null) return;

            int count = Mathf.Min(_emotionButtons.Length, _emotionTypes.Length);
            for (int i = 0; i < count; i++)
            {
                var label = _emotionButtons[i] != null ? _emotionButtons[i].GetComponentInChildren<TextMeshProUGUI>(true) : null;
                if (label != null) label.text = _emotionTypes[i].ToDisplayName();
            }
        }

        private void _registerEmotionButtons()
        {
            if (_emotionButtons == null || _emotionTypes == null) return;

            int count = Mathf.Min(_emotionButtons.Length, _emotionTypes.Length);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                _emotionButtons[index]?.onClick.AddListener(() => _onEmotionSelected(_emotionTypes[index]));
            }
        }

        private void _refreshEmotionButtons()
        {
            if (_emotionButtons == null || _emotionTypes == null) return;

            int count = Mathf.Min(_emotionButtons.Length, _emotionTypes.Length);
            for (int i = 0; i < count; i++)
            {
                var button = _emotionButtons[i];
                if (button == null || button.image == null) continue;

                bool selected = _selectedEmotion.HasValue && _selectedEmotion.Value == _emotionTypes[i];
                SelectionStyle.ApplyFill(button.image, selected, _emotionUnselectedColor);
            }
        }

        private static void _setText(TextMeshProUGUI label, string text)
        {
            if (label != null) label.text = text;
        }
    }
}
