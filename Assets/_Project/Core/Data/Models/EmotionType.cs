using Lutra.Core.Localization;

namespace Lutra.Core.Data.Models
{
    /// <summary>
    /// Emociones disponibles en la aplicación.
    /// Cada valor se corresponde con un EmotionTheme ScriptableObject.
    ///
    /// Los valores se guardan como número (SQLite, Firestore, assets): nunca reordenar ni
    /// renumerar; las nuevas van al final. Las 8 primeras están ordenadas por valencia; Tiredness
    /// se añadió después (desagradable y de activación baja, como Sadness: ver EmotionCircumplex).
    /// Las listas de la interfaz se generan con Enum.GetValues, así que salen en este orden.
    /// </summary>
    public enum EmotionType
    {
        Anxiety     = 0,
        Overwhelm   = 1,
        Frustration = 2,
        Sadness     = 3,
        Nostalgia   = 4,
        Calm        = 5,
        Energy      = 6,
        Joy         = 7,
        Tiredness   = 8
    }

    public static class EmotionTypeExtensions
    {
        /// <summary>Nombre visible en el idioma actual.</summary>
        public static string ToDisplayName(this EmotionType emotion) => Loc.T(emotion.LocKey());

        /// <summary>Clave del nombre en la tabla de textos.</summary>
        public static string LocKey(this EmotionType emotion)
        {
            return "emotion." + emotion.ToString().ToLowerInvariant();
        }
    }
}
