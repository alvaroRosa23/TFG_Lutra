using System;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Data.Models;
using Lutra.UI.Components;
using Lutra.UI.Screens;
using Lutra.Core.Localization;

namespace Lutra.Features.Minigames
{
    /// <summary>
    /// Pantalla de selección de minijuegos.
    /// Delega toda la lógica en MinigamesController.
    /// </summary>
    public class MinigamesScreen : UIScreen
    {
        [SerializeField] private MinigamesController _minigamesController;

        // ── UIScreen ───────────────────────────────────────────────────

        public override AppState ScreenState => AppState.Minigames;

        // ── UIScreen callbacks ─────────────────────────────────────────

        public override void OnScreenFocused()
        {
            _ = _loadAndOpen();
        }

        // ── Métodos privados ───────────────────────────────────────────

        private async Task _loadAndOpen()
        {
            try
            {
                await _minigamesController.OpenMinigames();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MinigamesScreen] Error al abrir minijuegos: {ex.Message}");
                ToastNotification.ShowError(Loc.T("common.error.generic"));
            }
        }
    }
}
