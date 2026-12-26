using System.Collections.Generic;
using System.Globalization;

namespace Lutra.Core.Localization
{
    /// <summary>
    /// Idiomas de la app. Añadir uno: constante, <see cref="All"/>, <see cref="Culture"/> y su columna
    /// en Resources/Localization/Strings.csv. Clase pura (con tests).
    /// </summary>
    public static class Languages
    {
        public const string Spanish = "es";
        public const string English = "en";

        /// <summary>Pseudoidioma de pruebas: español alargado y entre corchetes, para ver textos
        /// sin localizar y textos que no caben. Solo se elige desde el menú del editor.</summary>
        public const string Pseudo = "qps";

        /// <summary>Idioma de referencia: el que se usa si falta una traducción.</summary>
        public const string Source = Spanish;

        /// <summary>Columnas de la tabla.</summary>
        public static readonly IReadOnlyList<string> All = new[] { Spanish, English };

        /// <summary>
        /// Idiomas que se ofrecen al usuario. Uno nuevo se añade aquí cuando toda la app esté
        /// localizada (en el editor se ve antes con Lutra > Localización > Vista previa).
        /// </summary>
        public static readonly IReadOnlyList<string> Released = new[] { Spanish, English };

        /// <summary>
        /// Idioma que se muestra: el elegido por el usuario o, si no ha elegido (vacío), el del móvil.
        /// Si no está disponible: inglés, y si tampoco, español.
        /// </summary>
        public static string Resolve(string chosen, string device, IReadOnlyList<string> available)
        {
            string wanted = string.IsNullOrWhiteSpace(chosen) ? device : chosen;
            foreach (string candidate in new[] { wanted, English })
                foreach (string language in available)
                    if (language == candidate) return language;
            return Source;
        }

        /// <summary>Formato de fechas y números. Inglés británico: día/mes, como en el resto de Europa.</summary>
        public static CultureInfo Culture(string language)
            => language == English ? _english : _spanish;

        private static readonly CultureInfo _spanish = new CultureInfo("es-ES");
        private static readonly CultureInfo _english = new CultureInfo("en-GB");
    }
}
