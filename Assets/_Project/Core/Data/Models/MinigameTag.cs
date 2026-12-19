namespace Lutra.Core.Data.Models
{
    /// <summary>
    /// Categorías terapéuticas de los minijuegos. Usadas para recomendar
    /// minijuegos según la emoción del usuario y para filtrar la lista.
    /// </summary>
    public enum MinigameTag
    {
        Descarga,
        Energia,
        Respiracion,
        Calma,
        Ritmo,
        Foco,
        Orden,
        Tierra,
        Flujo,
        Relax,
        Logica,
        Contemplacion
    }

    public static class MinigameTagExtensions
    {
        /// <summary>Nombre visible en español (los valores del enum no llevan tildes).</summary>
        public static string ToDisplayName(this MinigameTag tag)
        {
            switch (tag)
            {
                case MinigameTag.Energia:       return "Energía";
                case MinigameTag.Respiracion:   return "Respiración";
                case MinigameTag.Logica:        return "Lógica";
                case MinigameTag.Contemplacion: return "Contemplación";
                default:                        return tag.ToString();
            }
        }
    }
}
