using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Features.Charts;

namespace Lutra.UI.Screens
{
    /// <summary>
    /// Pantalla de gráficas y métricas emocionales.
    /// Delega toda la lógica en ChartsController.
    /// </summary>
    public class ChartsScreen : UIScreen
    {
        [SerializeField] private ChartsController _chartsController;

        // ── UIScreen ───────────────────────────────────────────────────

        public override AppState ScreenState => AppState.Charts;

        // ── UIScreen callbacks ─────────────────────────────────────────

        public override void OnScreenFocused()
        {
            if (_chartsController != null)
                _ = _chartsController.OpenCharts();
            else
                Debug.LogWarning("[ChartsScreen] _chartsController no asignado en Inspector.");
        }
    }
}
