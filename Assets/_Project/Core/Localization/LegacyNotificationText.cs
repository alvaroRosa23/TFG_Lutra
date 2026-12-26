using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Lutra.Core.Localization
{
    /// <summary>
    /// Notificaciones guardadas antes de <see cref="StoredText"/>: son frases ya escritas en español.
    /// Las reconoce y las pasa a clave + datos para poder mostrarlas en otro idioma. Las frases van
    /// aquí fijas, tal como se guardaron: no deben cambiar aunque cambie la tabla de textos.
    /// Clase pura (con tests).
    /// </summary>
    public static class LegacyNotificationText
    {
        private const string Week = @"Semana del (?<from>\d+ \p{L}+)\.? al (?<to>\d+ \p{L}+)\.?: tu ánimo medio fue (?<mean>\d+[,.]\d+) de 5";

        private static readonly string[] _months =
            { "ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic" };

        // El orden importa: las frases más largas, antes que las que son su comienzo
        private static readonly (Regex pattern, string key)[] _phrases =
        {
            _phrase(@"¡Racha de (?<n>\d+) días!", "reward.streak.title"),
            _phrase(@"Check-in del día", "reward.checkin.title"),
            _phrase(@"Has escrito en tu diario", "reward.diary.title"),
            _phrase(@"Cuestionario de bienestar completado", "reward.who5.title"),
            _phrase(@"¡Nueva recompensa!", "reward.new.title"),
            _phrase(@"¡Has registrado todas las estrellas!", "reward.stars.title"),
            _phrase(@"Mira por el telescopio de tu Zona Segura: la constelación Lutra te espera", "reward.stars.body"),
            _phrase(@"\+(?<n>\d+) monedas y un objeto nuevo para tu Zona Segura", "reward.coins_and_item"),
            _phrase(@"Un objeto nuevo para tu Zona Segura", "reward.item"),
            _phrase(@"\+(?<n>\d+) monedas?", "units.coins_plus"),
            _phrase(@"· ¡Nuevo récord!", "reward.minigame.record"),
            _phrase(@"Recursos de apoyo", "support.notification.title"),
            _phrase(@"Si lo necesitas, (?:en España )?el 024 te atiende gratis y a cualquier hora\. En emergencias, llama al 112\.", "support.notification.body"),
            _phrase(@"Cuestionario de bienestar", "who5.notification.title"),
            _phrase(@"Ya puedes responder tu cuestionario de bienestar: 5 preguntas, alrededor de 1 minuto\.", "who5.notification.body"),
            _phrase(@"Tu resumen semanal", "weekly.title"),
            _phrase(Week + @", mejor que la semana anterior\.", "weekly.mood.better"),
            _phrase(Week + @", algo más bajo que la semana anterior\.", "weekly.mood.lower"),
            _phrase(Week + @", parecido a la semana anterior\.", "weekly.mood.similar"),
            _phrase(Week + @"\.", "weekly.mood.none"),
            _phrase(@"La emoción que más registraste fue (?<emotion>\p{L}+)\.", "weekly.emotion"),
            _phrase(@"Lo que más te ayudó: (?<game>[^.]+)\.", "weekly.helped"),
            _phrase(@"Tu minijuego más jugado: (?<game>[^.]+)\.", "weekly.most_played"),
            _phrase(@"(?<game>.+) completado", "reward.minigame.title")
        };

        private static readonly Dictionary<string, string> _names =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "DJ Lutra", "minigame.beatmaker" },        { "Lutra Voladora", "minigame.breathjump" },
                { "Pegajoso", "minigame.fluidsim" },         { "Pompa va", "minigame.fruitninja" },
                { "¡Puzles!", "minigame.puzzle" },           { "Castillo de arena", "minigame.sandcastle" },
                { "Universo Lutra", "minigame.starfisher" }, { "En su sitio", "minigame.unpacking" },
                { "Ansiedad", "emotion.anxiety" },   { "Agobio", "emotion.overwhelm" },
                { "Frustración", "emotion.frustration" }, { "Tristeza", "emotion.sadness" },
                { "Nostalgia", "emotion.nostalgia" }, { "Calma", "emotion.calm" },
                { "Energía", "emotion.energy" },     { "Alegría", "emotion.joy" },
                { "Cansancio", "emotion.tiredness" }
            };

        /// <summary>El texto como lo guardaría StoredText, o el mismo si no se reconoce entero.</summary>
        public static string Upgrade(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            var parts    = new List<string>();
            int position = 0;
            while (position < text.Length)
            {
                string part = _read(text, ref position);
                if (part == null) return text;
                parts.Add(part);
            }
            return StoredText.Join(parts);
        }

        // ── Métodos privados ───────────────────────────────────────────

        // Cada frase acaba en el final del texto o en el espacio que la separa de la siguiente
        private static (Regex, string) _phrase(string pattern, string key)
            => (new Regex(@"\G" + pattern + @"(?:\s+|$)", RegexOptions.CultureInvariant), key);

        private static string _read(string text, ref int position)
        {
            foreach (var (pattern, key) in _phrases)
            {
                Match match = pattern.Match(text, position);
                if (!match.Success) continue;

                var args = pattern.GetGroupNames()
                    .Where(name => !char.IsDigit(name[0]))
                    .Select(name => (name, value: _value(name, match.Groups[name].Value)))
                    .ToArray();
                if (args.Any(a => a.value == null)) return null;

                position += match.Length;
                return key == "units.coins_plus" ? StoredText.Plural(key, (int)args[0].value) : StoredText.Of(key, args);
            }
            return null;
        }

        private static object _value(string name, string text)
        {
            switch (name)
            {
                case "n":    return int.TryParse(text, out int number) ? number : (object)null;
                case "mean": return double.Parse(text.Replace(',', '.'), CultureInfo.InvariantCulture);
                case "from":
                case "to":   return _date(text);
                default:     return _names.TryGetValue(text, out string key) ? StoredText.Ref(key) : (object)text;
            }
        }

        /// <summary>"7 sep". El año no se guardó ni se muestra: vale uno bisiesto cualquiera.</summary>
        private static object _date(string text)
        {
            string[] pieces = text.Split(' ');
            int month = Array.FindIndex(_months, m => pieces[1].StartsWith(m, StringComparison.OrdinalIgnoreCase)) + 1;
            return month > 0 && int.TryParse(pieces[0], out int day) && day >= 1 && day <= DateTime.DaysInMonth(2024, month)
                ? new DateTime(2024, month, day)
                : (object)null;
        }
    }
}
