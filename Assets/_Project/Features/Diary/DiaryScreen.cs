using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.UI.Screens;

namespace Lutra.Features.Diary
{
    /// <summary>
    /// Pantalla del diario emocional con calendario y editor de entradas.
    /// Delega toda la lógica en DiaryController.
    /// </summary>
    public class DiaryScreen : UIScreen
    {
        [SerializeField] private DiaryController _diaryController;

        // ── UIScreen ───────────────────────────────────────────────────

        public override AppState ScreenState => AppState.Diary;

        // ── UIScreen callbacks ─────────────────────────────────────────

        public override void OnScreenFocused()
        {
            if (_diaryController != null)
                _ = _diaryController.OpenDiary();
            else
                Debug.LogWarning("[DiaryScreen] _diaryController no asignado en Inspector.");
        }
    }
}
