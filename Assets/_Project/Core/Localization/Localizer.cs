using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Lutra.Core.Localization
{
    /// <summary>
    /// Textos de un idioma concreto. La app usa el actual a través de <see cref="Loc"/>; otro distinto
    /// (p. ej. el informe en el idioma del profesional) se pide con <see cref="Loc.For"/>.
    /// Clase pura (con tests).
    /// </summary>
    public sealed class Localizer
    {
        /// <summary>Datos dentro de un texto: {nombre} o {nombre:formato} ({media:0.0}, {dia:d MMM}).</summary>
        public static readonly Regex Placeholder = new Regex(@"\{(\w+)(?::([^{}]+))?\}");

        private static readonly Regex _untouchable = new Regex(@"\{[^{}]*\}|<[^<>]+>");

        private readonly LocalizationTable _table;

        public string      Language { get; }
        public CultureInfo Culture  { get; }

        public Localizer(LocalizationTable table, string language)
        {
            _table   = table;
            Language = language;
            Culture  = Languages.Culture(language);
        }

        public bool Has(string key) => _table.Contains(key);

        /// <summary>
        /// Texto de la clave con sus datos: T("home.streak", ("n", 5)). Sin traducción devuelve el
        /// español y, si la clave no existe, la propia clave (se ve en pantalla que falta).
        /// </summary>
        public string T(string key, params (string name, object value)[] args)
        {
            string text = Language == Languages.Pseudo
                ? _pseudo(_table.Get(key, Languages.Source))
                : _table.Get(key, Language) ?? _table.Get(key, Languages.Source);

            if (text == null) return key;
            if (args == null || args.Length == 0) return text;

            return Placeholder.Replace(text, match =>
            {
                foreach (var (name, value) in args)
                {
                    if (name != match.Groups[1].Value) continue;
                    string format = match.Groups[2].Success ? match.Groups[2].Value : null;
                    return _format(value, format);
                }
                return match.Value; // dato no recibido: se deja a la vista
            });
        }

        /// <summary>
        /// Formatos propios: "short" en fechas ("9 sep") y "lower" en textos (un nombre en mitad de una
        /// frase). El resto son los de .NET.
        /// </summary>
        private string _format(object value, string format)
        {
            if (format == "short" && value is DateTime date) return ShortDate(date);
            if (format == "lower") return (value?.ToString() ?? string.Empty).ToLower(Culture);
            return value is IFormattable f ? f.ToString(format, Culture) : value?.ToString() ?? string.Empty;
        }

        /// <summary>"9 sep". Meses de la tabla: las abreviaturas del sistema cambian según el dispositivo.</summary>
        public string ShortDate(DateTime date)
        {
            string[] months = (_table.Get("format.months_short", Language)
                               ?? _table.Get("format.months_short", Languages.Source)).Split(',');
            return $"{date.Day} {months[date.Month - 1]}";
        }

        /// <summary>
        /// Singular o plural: usa "clave.one" si count es 1 y "clave.other" si no. El número va en {n}.
        /// </summary>
        public string Plural(string key, int count, params (string name, object value)[] args)
        {
            int extra = args?.Length ?? 0;
            var all   = new (string name, object value)[extra + 1];
            all[0] = ("n", count);
            if (extra > 0) Array.Copy(args, 0, all, 1, extra);
            return T(PluralKey(key, count), all);
        }

        public static string PluralKey(string key, int count) => key + (count == 1 ? ".one" : ".other");

        /// <summary>Alarga el texto un 40 % (el inglés y otros idiomas ocupan más) sin tocar datos ni etiquetas.</summary>
        private static string _pseudo(string text)
        {
            if (text == null) return null;
            int visible = _untouchable.Replace(text, string.Empty).Length;
            return new StringBuilder("[").Append(text).Append('~', (visible * 2 + 4) / 5).Append(']').ToString();
        }
    }
}
