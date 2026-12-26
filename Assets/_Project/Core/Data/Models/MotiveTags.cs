using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Lutra.Core.Localization;

namespace Lutra.Core.Data.Models
{
    /// <summary>
    /// Motivos del check-in (EmotionRecord.SelectedMotiveTags). Hay tres tipos:
    ///   - Hobbies del perfil: se guarda el nombre del enum HobbyType canónico ("Cinema").
    ///   - Motivos fijos: se guarda el texto ("Trabajo"). Si una afición se llama igual que un
    ///     motivo fijo (Fitness = "Deporte"), se usa el fijo para no repetirlo.
    ///   - "Otro": se guarda el texto libre que escribió el usuario.
    /// Los textos en español de aquí son claves guardadas: no se traducen ni se cambian. Lo que ve
    /// el usuario sale de DisplayName.
    /// Para estadísticas, los libres se agrupan como "Otros" (su texto es contenido del usuario).
    /// </summary>
    public static class MotiveTags
    {
        public const string OtherKey = "Otros";

        private const string SportKey = "Deporte";

        public static readonly string[] Fixed =
        {
            "Trabajo", "Familia", "Salud", "Ocio", "Relaciones", "Estudio", SportKey
        };

        /// <summary>Clave guardada → clave en la tabla de textos.</summary>
        private static readonly Dictionary<string, string> _locKeys = new Dictionary<string, string>
        {
            { "Trabajo",    "motive.work" },
            { "Familia",    "motive.family" },
            { "Salud",      "motive.health" },
            { "Ocio",       "motive.leisure" },
            { "Relaciones", "motive.relationships" },
            { "Estudio",    "motive.study" },
            { SportKey,     "motive.sport" },
            { OtherKey,     "motive.others" }
        };

        /// <summary>
        /// Motivos del check-in para un perfil: (clave que se guarda, texto visible). Primero los
        /// fijos y después las aficiones, sin repetir.
        /// </summary>
        public static List<(string key, string display)> ForProfile(IEnumerable<HobbyType> hobbies)
        {
            var result = new List<(string key, string display)>();
            var keys   = new HashSet<string>();
            foreach (var tag in Fixed)
                if (keys.Add(tag)) result.Add((tag, DisplayName(tag)));
            if (hobbies != null)
                foreach (var hobby in hobbies)
                {
                    string key = KeyForHobby(hobby);
                    if (keys.Add(key)) result.Add((key, DisplayName(key)));
                }
            return result;
        }

        /// <summary>Clave de una afición: el motivo fijo "Deporte" para Fitness o el nombre del enum canónico.</summary>
        public static string KeyForHobby(HobbyType hobby)
        {
            var canonical = hobby.Canonical();
            return canonical == HobbyType.Fitness ? SportKey : canonical.ToString();
        }

        /// <summary>Lee el JSON del registro; lista vacía si no hay motivos o el JSON no es válido.</summary>
        public static List<string> Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return new List<string>();
            try   { return JsonConvert.DeserializeObject<List<string>>(json) ?? new List<string>(); }
            catch { return new List<string>(); }
        }

        /// <summary>
        /// Clave para agrupar: el propio motivo si es fijo, la clave de la afición (los deportes
        /// antiguos como "Football" → "Deporte"); "Otros" si es texto libre.
        /// </summary>
        public static string GroupKey(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return OtherKey;
            if (Array.IndexOf(Fixed, tag) >= 0) return tag;
            return _tryParseHobby(tag, out var hobby) ? KeyForHobby(hobby) : OtherKey;
        }

        /// <summary>Nombre visible de una clave de GroupKey.</summary>
        public static string DisplayName(string key) => DisplayName(key, Loc.For(Loc.Language));

        /// <summary>Nombre visible en otro idioma (el informe puede ir en uno distinto al de la app).</summary>
        public static string DisplayName(string key, Localizer localizer)
            => _tryParseHobby(key, out var hobby) ? localizer.T(hobby.LocKey()) : FixedName(key, localizer);

        /// <summary>Traduce solo los motivos fijos; las aficiones quedan con su código (datos en bruto).</summary>
        public static string FixedName(string key, Localizer localizer)
            => key != null && _locKeys.TryGetValue(key, out string locKey) ? localizer.T(locKey) : key;

        /// <summary>Nombre exacto de un HobbyType (no acepta números ni mayúsculas distintas).</summary>
        private static bool _tryParseHobby(string tag, out HobbyType hobby)
        {
            hobby = default;
            return !string.IsNullOrEmpty(tag) && !char.IsDigit(tag[0]) && tag.IndexOf(',') < 0
                && Enum.TryParse(tag, out hobby) && Enum.IsDefined(typeof(HobbyType), hobby);
        }
    }
}
