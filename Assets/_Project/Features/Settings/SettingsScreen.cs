using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.UI.Screens;

namespace Lutra.Features.Settings
{
    /// <summary>
    /// Pantalla de ajustes de la aplicación.
    /// Delega toda la lógica en SettingsController.
    /// </summary>
    public class SettingsScreen : UIScreen
    {
        [SerializeField] private SettingsController _controller;

        public override AppState ScreenState => AppState.Settings;

        public override void OnScreenFocused()
        {
            if (_controller != null)
                _controller.OpenSettings();
            else
                Debug.LogWarning("[SettingsScreen] _controller no asignado en Inspector.");
        }
    }
}
