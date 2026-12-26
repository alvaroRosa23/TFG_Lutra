using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Data.Models;
using Lutra.Core.Data.Persistence;
using Lutra.Core.Data.ScriptableObjects;
using Lutra.Core.Events;
using Lutra.Minigames;
using Lutra.UI.Components;
using Lutra.Core.Localization;

namespace Lutra.Features.Minigames
{
    /// <summary>
    /// Controlador de la sección de minijuegos.
    /// Añadir un nuevo minijuego solo requiere crear un MinigameDefinition SO
    /// y añadirlo al array _allMinigames en el Inspector.
    /// </summary>
    public class MinigamesController : MonoBehaviour
    {
        [SerializeField] private MinigamesView        _view;
        [SerializeField] private MinigameDefinition[] _allMinigames;
        [SerializeField] private EmotionMinigameMap   _emotionMap;

        // ── Servicios (lazy) ───────────────────────────────────────────

        private DataRepository _dataRepo;
        private DataRepository DataRepo => _dataRepo ??= ServiceLocator.Get<DataRepository>();

        private MinigameLoader _minigameLoader;
        private MinigameLoader MinigameLoader => _minigameLoader ??= ServiceLocator.Get<MinigameLoader>();

        // ── Estado ─────────────────────────────────────────────────────

        private EmotionType  _currentEmotion;
        private string       _currentSearch = string.Empty;

        // ── Unity lifecycle ────────────────────────────────────────────

        private void Awake()
        {
            if (_view == null)
                _view = GetComponentInChildren<MinigamesView>();
        }

        private void OnEnable()
        {
            EventBus.OnCurrentEmotionChanged += _onCurrentEmotionChanged;
        }

        private void OnDisable()
        {
            EventBus.OnCurrentEmotionChanged -= _onCurrentEmotionChanged;
            _unsubscribeFromView();
        }

        // ── API pública ────────────────────────────────────────────────

        public async Task OpenMinigames()
        {
            try
            {
                _view?.HideDetailPanel();
                _currentSearch = string.Empty;

                var lastRecord  = await DataRepo.GetLastEmotion();
                _currentEmotion = lastRecord != null ? lastRecord.EmotionType : EmotionType.Calm;

                var all         = _availableFirst(new List<MinigameDefinition>(_allMinigames ?? Array.Empty<MinigameDefinition>()));
                var recommended = _getRecommended(_currentEmotion);

                _unsubscribeFromView();
                _subscribeToView();

                _view?.ShowMinigames(all, recommended);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MinigamesController] OpenMinigames: {ex.Message}\n{ex.StackTrace}");
                ToastNotification.ShowError(Loc.T("common.error.generic"));
            }
        }

        /// <summary>Inicia la escena del minijuego. Preparado para cuando esté implementado.</summary>
        public async Task StartMinigame(MinigameType type)
        {
            try
            {
                await MinigameLoader.LoadMinigame(type, _currentEmotion);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MinigamesController] StartMinigame: {ex.Message}");
                ToastNotification.ShowError(Loc.T("common.error.generic"));
            }
        }

        // ── Handlers de vista ──────────────────────────────────────────

        private void _onSearchChanged(string query)
        {
            _currentSearch = query ?? string.Empty;
            _view?.UpdateAllSection(_getFilteredAll(_currentSearch));
            _view?.UpdateRecommendedSection(_applySearch(_getRecommended(_currentEmotion), _currentSearch));
        }

        private void _onCardSelected(MinigameDefinition def)
            => _ = _safeShowDetail(def);

        private async Task _safeShowDetail(MinigameDefinition def)
        {
            try
            {
                string record = await _getRecordText(def.minigameType);
                _view?.ShowDetailPanel(def, record);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MinigamesController] _safeShowDetail: {ex.Message}");
            }
        }

        private void _onPlayRequested(MinigameType type) => _ = StartMinigame(type);

        private void _onCurrentEmotionChanged(EmotionType emotion)
        {
            _currentEmotion = emotion;
            _view?.UpdateRecommendedSection(_applySearch(_getRecommended(emotion), _currentSearch));
        }

        // ── Suscripciones ──────────────────────────────────────────────

        private void _subscribeToView()
        {
            if (_view == null) return;
            _view.OnSearchChanged += _onSearchChanged;
            _view.OnCardSelected  += _onCardSelected;
            _view.OnPlayRequested += _onPlayRequested;
        }

        private void _unsubscribeFromView()
        {
            if (_view == null) return;
            _view.OnSearchChanged -= _onSearchChanged;
            _view.OnCardSelected  -= _onCardSelected;
            _view.OnPlayRequested -= _onPlayRequested;
        }

        // ── Helpers ────────────────────────────────────────────────────

        private List<MinigameDefinition> _getRecommended(EmotionType emotion)
        {
            if (_allMinigames == null || _emotionMap == null)
                return new List<MinigameDefinition>();

            var tags   = _emotionMap.GetRecommendedTags(emotion);
            var result = new List<MinigameDefinition>();

            foreach (var def in _allMinigames)
            {
                if (def == null || def.tags == null) continue;
                foreach (var tag in def.tags)
                {
                    if (Array.IndexOf(tags, tag) >= 0)
                    {
                        result.Add(def);
                        break;
                    }
                }
            }

            return _availableFirst(result);
        }

        private List<MinigameDefinition> _getFilteredAll(string query)
            => _availableFirst(_applySearch(new List<MinigameDefinition>(_allMinigames ?? Array.Empty<MinigameDefinition>()), query));

        /// <summary>Los minijuegos jugables primero; dentro de cada grupo se mantiene el orden del Inspector.</summary>
        private static List<MinigameDefinition> _availableFirst(List<MinigameDefinition> source)
        {
            var result = new List<MinigameDefinition>(source.Count);
            foreach (var def in source) if (def != null && def.isAvailable)  result.Add(def);
            foreach (var def in source) if (def != null && !def.isAvailable) result.Add(def);
            return result;
        }

        private static List<MinigameDefinition> _applySearch(List<MinigameDefinition> source, string query)
        {
            var result = new List<MinigameDefinition>();

            foreach (var def in source)
            {
                if (def == null) continue;

                if (!string.IsNullOrEmpty(query) &&
                    !def.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                    continue;

                result.Add(def);
            }

            return result;
        }

        private async Task<string> _getRecordText(MinigameType type)
        {
            float? best = await DataRepo.GetBestRelaxationScore(type);
            return best.HasValue
                ? Loc.T("minigames.best", ("score", MinigameOutcome.ToDisplayScore(best.Value)))
                : Loc.T("minigames.no_record");
        }
    }
}
