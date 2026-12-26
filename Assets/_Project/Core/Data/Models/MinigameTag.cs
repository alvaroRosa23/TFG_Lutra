using Lutra.Core.Localization;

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
        /// <summary>Nombre visible en el idioma actual (los valores del enum no llevan tildes).</summary>
        public static string ToDisplayName(this MinigameTag tag) => Loc.T(tag.LocKey());

        /// <summary>Clave del nombre en la tabla de textos.</summary>
        public static string LocKey(this MinigameTag tag)
        {
            return "tag." + tag.ToString().ToLowerInvariant();
        }
    }
}
