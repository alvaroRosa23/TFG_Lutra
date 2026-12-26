using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Lutra.Core.Localization
{
    /// <summary>
    /// Texto que se guarda en la base de datos (notificaciones) para mostrarse en el idioma que haya
    /// al leerlo: en vez de la frase se guarda su clave y sus datos, p. ej.
    /// <c>loc:[{"k":"reward.streak.title","a":{"n":7}}]</c>. Se escribe con <see cref="Of"/> y se
    /// muestra con <see cref="Render(string)"/>. Los guardados antes, ya redactados, pasan por <see cref="LegacyNotificationText"/>.
    /// Clase pura (con tests).
    /// </summary>
    public static class StoredText
    {
        private const string Prefix = "loc:";

        /// <summary>Dato que es a su vez una clave de la tabla (nombre de una emoción, de un minijuego…).</summary>
        public sealed class KeyRef
        {
            [JsonProperty("k")] public string Key;
        }

        private sealed class Part
        {
            [JsonProperty("k")] public string Key;
            [JsonProperty("a", NullValueHandling = NullValueHandling.Ignore)] public Dictionary<string, object> Args;
        }

        public static KeyRef Ref(string key) => new KeyRef { Key = key };

        public static string Of(string key, params (string name, object value)[] args)
            => _write(new[]
            {
                new Part { Key = key, Args = args == null || args.Length == 0 ? null : args.ToDictionary(a => a.name, a => a.value) }
            });

        /// <summary>Como Loc.Plural: "clave.one" / "clave.other" con el número en {n}.</summary>
        public static string Plural(string key, int count) => Of(Localizer.PluralKey(key, count), ("n", count));

        /// <summary>Une varias frases de <see cref="Of"/>; se muestran separadas por un espacio.</summary>
        public static string Join(IEnumerable<string> stored) => _write(stored.SelectMany(_read));

        public static string Render(string stored) => Render(stored, Loc.For(Loc.Language));

        public static string Render(string stored, Localizer localizer)
        {
            if (stored == null) return null;
            if (!_isStored(stored))
            {
                // Escrita en español antes de existir StoredText
                if (localizer.Language == Languages.Spanish) return stored;
                stored = LegacyNotificationText.Upgrade(stored);
                if (!_isStored(stored)) return stored;
            }
            try
            {
                return string.Join(" ", _read(stored).Select(part => localizer.T(part.Key, _args(part, localizer))));
            }
            catch (JsonException)
            {
                return string.Empty; // dato corrupto: mejor vacío que JSON en pantalla
            }
        }

        private static (string name, object value)[] _args(Part part, Localizer localizer)
        {
            if (part.Args == null) return Array.Empty<(string, object)>();
            return part.Args
                .Select(a => (a.Key, a.Value is JObject reference ? localizer.T((string)reference["k"]) : a.Value))
                .ToArray();
        }

        private static bool _isStored(string text) => text.StartsWith(Prefix, StringComparison.Ordinal);

        private static string _write(IEnumerable<Part> parts) => Prefix + JsonConvert.SerializeObject(parts);

        private static List<Part> _read(string stored)
            => JsonConvert.DeserializeObject<List<Part>>(stored.Substring(Prefix.Length));
    }
}
