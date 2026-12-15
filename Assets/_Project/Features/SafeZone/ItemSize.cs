namespace Lutra.Features.SafeZone
{
    /// <summary>
    /// Tamaño de un objeto de la Zona Segura y de cada hueco de la habitación. Se guarda como número
    /// en los assets: nuevos valores siempre al final.
    /// None = no se coloca en la habitación (p. ej. accesorio de la mascota).
    /// </summary>
    public enum ItemSize
    {
        None   = 0,
        Small  = 1,
        Medium = 2,
        Large  = 3,
        /// <summary>Pared: solo cuadros y marcos.</summary>
        Wall   = 4
    }

    public static class ItemSizeRules
    {
        /// <summary>
        /// Normas de colocación: en la pared solo van cuadros; en un hueco grande caben grandes,
        /// medianos y pequeños; en uno mediano, medianos y pequeños; en uno pequeño, solo pequeños.
        /// </summary>
        public static bool Fits(this ItemSize item, ItemSize slot)
        {
            if (item == ItemSize.None || slot == ItemSize.None) return false;
            if (item == ItemSize.Wall || slot == ItemSize.Wall) return item == slot;
            return (int)item <= (int)slot;
        }

        public static string ToDisplayName(this ItemSize size)
        {
            switch (size)
            {
                case ItemSize.Small:  return "Pequeño";
                case ItemSize.Medium: return "Mediano";
                case ItemSize.Large:  return "Grande";
                case ItemSize.Wall:   return "Pared";
                default:              return string.Empty;
            }
        }
    }
}
