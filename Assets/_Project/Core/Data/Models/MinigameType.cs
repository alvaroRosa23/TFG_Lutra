namespace Lutra.Core.Data.Models
{
    /// <summary>
    /// Identificadores de los minijuegos terapéuticos disponibles.
    /// Se usan para cargar la escena correspondiente y para registrar sesiones.
    /// </summary>
    public enum MinigameType
    {
        Unpacking,
        FruitNinja,
        Beatmaker,
        SandCastle,
        FluidSim,
        BreathJump,
        Puzzle,
        StarFisher
    }

    public static class MinigameTypeExtensions
    {
        /// <summary>
        /// Nombre visible en español. Para pantallas con acceso a MinigameDefinition
        /// es preferible su displayName; esto sirve donde no hay definición (estadísticas, informe).
        /// Debe coincidir con el displayName de cada MinigameDefinition.
        /// </summary>
        public static string ToDisplayName(this MinigameType type)
        {
            switch (type)
            {
                case MinigameType.Unpacking:  return "En su sitio";
                case MinigameType.FruitNinja: return "Pompa va";
                case MinigameType.Beatmaker:  return "DJ Lutra";
                case MinigameType.SandCastle: return "Castillo de arena";
                case MinigameType.FluidSim:   return "Pegajoso";
                case MinigameType.BreathJump: return "Lutra Voladora";
                case MinigameType.Puzzle:     return "¡Puzles!";
                case MinigameType.StarFisher: return "Universo Lutra";
                default:                      return type.ToString();
            }
        }
    }
}
