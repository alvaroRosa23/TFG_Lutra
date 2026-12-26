using Lutra.Core.Localization;

namespace Lutra.Core.Data.Models
{
    /// <summary>
    /// Rareza de una estrella del minijuego StarFisher. El orden importa: se usa como índice
    /// en las tablas de probabilidades, toques y monedas (de más común a más rara).
    /// </summary>
    public enum StarRarity
    {
        Common    = 0,
        Uncommon  = 1,
        Rare      = 2,
        Epic      = 3,
        Legendary = 4
    }

    public static class StarRarityExtensions
    {
        public const int Count = 5;

        /// <summary>Nombre visible en el idioma actual.</summary>
        public static string ToDisplayName(this StarRarity rarity) => Loc.T(rarity.LocKey());

        /// <summary>Clave del nombre en la tabla de textos.</summary>
        public static string LocKey(this StarRarity rarity)
        {
            return "rarity." + rarity.ToString().ToLowerInvariant();
        }
    }
}
