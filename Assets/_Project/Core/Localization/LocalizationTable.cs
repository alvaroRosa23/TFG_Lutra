using System;
using System.Collections.Generic;
using System.Text;

namespace Lutra.Core.Localization
{
    /// <summary>
    /// Tabla de textos leída de un CSV: columna "key", una por idioma ("es", "en") y otras
    /// informativas ("context"). Admite ';' (Excel en español) o ',' como separador, campos entre
    /// comillas y "\n" como salto de línea. Clase pura (con tests).
    /// </summary>
    public sealed class LocalizationTable
    {
        private const string KeyColumn = "key";

        private readonly Dictionary<string, Dictionary<string, string>> _rows =
            new Dictionary<string, Dictionary<string, string>>();
        private readonly List<string> _duplicates = new List<string>();

        public IReadOnlyCollection<string> Keys => _rows.Keys;

        /// <summary>Claves repetidas en el archivo (vale la primera).</summary>
        public IReadOnlyList<string> DuplicateKeys => _duplicates;

        public bool Contains(string key) => key != null && _rows.ContainsKey(key);

        /// <summary>Texto de una clave en un idioma; null si no existe o está vacío.</summary>
        public string Get(string key, string language)
            => key != null && _rows.TryGetValue(key, out var row)
               && row.TryGetValue(language, out string text) && text.Length > 0 ? text : null;

        public static LocalizationTable Parse(string csv)
        {
            var table = new LocalizationTable();
            var lines = _readCsv(csv ?? string.Empty);
            if (lines.Count == 0) return table;

            var header    = lines[0];
            int keyColumn = header.FindIndex(h => h.Trim() == KeyColumn);
            if (keyColumn < 0) throw new FormatException($"La tabla de textos no tiene la columna \"{KeyColumn}\".");

            for (int i = 1; i < lines.Count; i++)
            {
                var    fields = lines[i];
                string key    = keyColumn < fields.Count ? fields[keyColumn].Trim() : string.Empty;
                if (key.Length == 0) continue; // línea en blanco o de separación
                if (table._rows.ContainsKey(key)) { table._duplicates.Add(key); continue; }

                var row = new Dictionary<string, string>();
                for (int c = 0; c < header.Count && c < fields.Count; c++)
                    if (c != keyColumn) row[header[c].Trim()] = fields[c].Replace("\\n", "\n");
                table._rows[key] = row;
            }
            return table;
        }

        private static List<List<string>> _readCsv(string csv)
        {
            csv = csv.TrimStart('\uFEFF'); // BOM: lo necesita Excel para leer las tildes
            int  headerEnd = csv.IndexOf('\n');
            char separator = (headerEnd < 0 ? csv : csv.Substring(0, headerEnd)).IndexOf(';') >= 0 ? ';' : ',';

            var  lines  = new List<List<string>>();
            var  fields = new List<string>();
            var  field  = new StringBuilder();
            bool quoted = false;

            for (int i = 0; i < csv.Length; i++)
            {
                char c = csv[i];
                if (quoted)
                {
                    if (c != '"') { if (c != '\r') field.Append(c); }
                    else if (i + 1 < csv.Length && csv[i + 1] == '"') { field.Append('"'); i++; }
                    else quoted = false;
                }
                else if (c == '"' && field.Length == 0) quoted = true;
                else if (c == separator) { fields.Add(field.ToString()); field.Clear(); }
                else if (c == '\n')
                {
                    fields.Add(field.ToString()); field.Clear();
                    lines.Add(fields); fields = new List<string>();
                }
                else if (c != '\r') field.Append(c);
            }
            if (quoted) throw new FormatException("La tabla de textos tiene unas comillas sin cerrar.");
            if (field.Length > 0 || fields.Count > 0) { fields.Add(field.ToString()); lines.Add(fields); }
            return lines;
        }
    }
}
