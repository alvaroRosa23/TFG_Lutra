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
        /// <summary>Nombre visible en español.</summary>
        public static string ToDisplayName(this EmotionType emotion)
        {
            switch (emotion)
            {
                case EmotionType.Anxiety:     return "Ansiedad";
                case EmotionType.Overwhelm:   return "Agobio";
                case EmotionType.Frustration: return "Frustración";
                case EmotionType.Sadness:     return "Tristeza";
                case EmotionType.Nostalgia:   return "Nostalgia";
                case EmotionType.Calm:        return "Calma";
                case EmotionType.Energy:      return "Energía";
                case EmotionType.Joy:         return "Alegría";
                case EmotionType.Tiredness:   return "Cansancio";
                default:                      return emotion.ToString();
            }
        }
    }
}
