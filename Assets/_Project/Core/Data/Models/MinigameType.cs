using Lutra.Core.Localization;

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
        /// Nombre visible en el idioma actual. Para pantallas con acceso a MinigameDefinition
        /// es preferible su displayName; esto sirve donde no hay definición (estadísticas, informe).
        /// Debe coincidir con el displayName de cada MinigameDefinition.
        /// </summary>
        public static string ToDisplayName(this MinigameType type) => Loc.T(type.LocKey());

        /// <summary>Clave del nombre en la tabla de textos.</summary>
        public static string LocKey(this MinigameType type)
        {
            return "minigame." + type.ToString().ToLowerInvariant();
        }
    }
}
