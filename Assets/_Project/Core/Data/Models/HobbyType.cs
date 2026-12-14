namespace Lutra.Core.Data.Models
{
    /// <summary>
    /// Aficiones disponibles para seleccionar durante el onboarding.
    /// El usuario puede elegir varias; se persisten como JSON en UserProfile.HobbiesJson.
    ///
    /// El onboarding ofrece 18 (ver OnboardingProfileView): Fitness ("Deporte") agrupa todos los
    /// deportes. Los deportes sueltos (Football…Running, Yoga, Surfing) ya no se ofrecen, pero se
    /// mantienen porque hay perfiles y registros guardados con ellos; Canonical() los convierte en
    /// Fitness. Los valores se serializan: los nuevos van siempre al final.
    /// </summary>
    public enum HobbyType
    {
        Football      = 0,
        Basketball    = 1,
        Tennis        = 2,
        Swimming      = 3,
        Cycling       = 4,
        Running       = 5,
        Yoga          = 6,
        Dancing       = 7,
        Cooking       = 8,
        Reading       = 9,
        Gaming        = 10,
        Music         = 11,
        Drawing       = 12,
        Photography   = 13,
        Traveling     = 14,
        Hiking        = 15,
        Meditation    = 16,
        Writing       = 17,
        Cinema        = 18,
        Theater       = 19,
        Crafts        = 20,
        Gardening     = 21,
        Volunteering  = 22,
        Fitness       = 23,
        Surfing       = 24,
        Languages     = 25
    }

    public static class HobbyTypeExtensions
    {
        /// <summary>Afición equivalente de las que ofrece el onboarding: los deportes sueltos → Fitness.</summary>
        public static HobbyType Canonical(this HobbyType hobby)
        {
            switch (hobby)
            {
                case HobbyType.Football:
                case HobbyType.Basketball:
                case HobbyType.Tennis:
                case HobbyType.Swimming:
                case HobbyType.Cycling:
                case HobbyType.Running:
                case HobbyType.Yoga:
                case HobbyType.Surfing:
                    return HobbyType.Fitness;
                default:
                    return hobby;
            }
        }

        /// <summary>Nombre visible en español (el de la afición canónica).</summary>
        public static string ToDisplayName(this HobbyType hobby)
        {
            switch (hobby.Canonical())
            {
                case HobbyType.Fitness:      return "Deporte";
                case HobbyType.Dancing:      return "Baile";
                case HobbyType.Cooking:      return "Cocina";
                case HobbyType.Reading:      return "Lectura";
                case HobbyType.Gaming:       return "Videojuegos";
                case HobbyType.Music:        return "Música";
                case HobbyType.Drawing:      return "Pintura";
                case HobbyType.Photography:  return "Fotografía";
                case HobbyType.Traveling:    return "Viajes";
                case HobbyType.Hiking:       return "Pasear";
                case HobbyType.Meditation:   return "Meditación";
                case HobbyType.Writing:      return "Escritura";
                case HobbyType.Cinema:       return "Cine";
                case HobbyType.Theater:      return "Teatro";
                case HobbyType.Crafts:       return "Manualidades";
                case HobbyType.Gardening:    return "Jardinería";
                case HobbyType.Volunteering: return "Voluntariado";
                case HobbyType.Languages:    return "Idiomas";
                default:                     return hobby.ToString();
            }
        }
    }
}
