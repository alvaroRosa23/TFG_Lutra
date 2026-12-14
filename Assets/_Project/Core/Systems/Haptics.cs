using UnityEngine;
using Lutra.Core.Architecture;

namespace Lutra.Core.Systems
{
    /// <summary>
    /// Vibración del dispositivo. Único punto de entrada: respeta el ajuste "Vibración"
    /// (AppSettings.HapticsEnabled) y no hace nada en el editor ni en escritorio.
    ///
    /// Se usa solo en momentos puntuales que piden reaccionar o celebran algo (docs/SYSTEMS.md):
    /// la picada de StarFisher, las pompas especiales y el combo grande de FruitNinja.
    /// </summary>
    public static class Haptics
    {
        /// <summary>true si el usuario tiene la vibración activada (por defecto sí).</summary>
        public static bool IsEnabled
            => !ServiceLocator.TryGet<SettingsManager>(out var settings)
               || settings.Current == null
               || settings.Current.HapticsEnabled;

        /// <summary>Vibración corta, si está activada.</summary>
        public static void Vibrate()
        {
            if (!IsEnabled) return;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }
}
