using System.Globalization;
using UnityEngine;
using Lutra.Core.Events;

namespace Lutra.Core.Localization
{
    /// <summary>
    /// Textos de la app en el idioma actual. Única forma de obtener un texto visible:
    ///   Loc.T("settings.saved") · Loc.T("home.hello", ("name", nombre)) · Loc.Plural("units.days", 5)
    /// Los textos fijos de las escenas llevan el componente LocalizedText. Al cambiar de idioma se
    /// emite EventBus.OnLanguageChanged. Ver docs/LOCALIZATION.md.
    /// </summary>
    public static class Loc
    {
        private const string TableResource = "Localization/Strings";

        private static LocalizationTable _table;
        private static Localizer         _current;

        private static LocalizationTable Table   => _table   ??= _loadTable();
        private static Localizer         Current => _current ??= new Localizer(Table, Languages.Source);

        /// <summary>Idioma que se está mostrando.</summary>
        public static string Language => Current.Language;

        /// <summary>Cultura para fechas y números que no van dentro de un texto de la tabla.</summary>
        public static CultureInfo Culture => Current.Culture;

        public static string T(string key, params (string name, object value)[] args)
        {
            _warnIfMissing(key);
            return Current.T(key, args);
        }

        /// <summary>
        /// Texto de un asset (estrella, objeto, minijuego) por su clave. Si aún no está en la tabla,
        /// el escrito en el asset, para que un asset nuevo no enseñe la clave.
        /// </summary>
        public static string Asset(string key, string assetText)
            => Table.Contains(key) ? T(key) : assetText;

        public static string Plural(string key, int count, params (string name, object value)[] args)
        {
            _warnIfMissing(Localizer.PluralKey(key, count));
            return Current.Plural(key, count, args);
        }

        /// <summary>Textos en un idioma distinto del de la app, sin cambiarlo.</summary>
        public static Localizer For(string language) => new Localizer(Table, language);

        /// <summary>Cambia el idioma mostrado y avisa. Lo llama SettingsManager, que decide cuál toca.</summary>
        public static void SetLanguage(string language)
        {
            if (Language == language) return;
            _current = new Localizer(Table, language);
            EventBus.EmitLanguageChanged(language);
        }

        /// <summary>Idioma del móvil, como código de <see cref="Languages"/>.</summary>
        public static string DeviceLanguage()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Spanish:
                case SystemLanguage.Catalan:
                case SystemLanguage.Basque:
                    return Languages.Spanish;
                default:
                    return Languages.English;
            }
        }

        /// <summary>Sustituye la tabla (tests y recarga desde el editor) conservando el idioma.</summary>
        public static void UseTable(LocalizationTable table)
        {
            string language = _current?.Language ?? Languages.Source;
            _table   = table;
            _current = new Localizer(table, language);
        }

        private static LocalizationTable _loadTable()
        {
            var asset = Resources.Load<TextAsset>(TableResource);
            if (asset == null)
                Debug.LogError($"[Loc] No se encontró Resources/{TableResource}: se verán las claves en vez de los textos.");
            return LocalizationTable.Parse(asset != null ? asset.text : null);
        }

        private static void _warnIfMissing(string key)
        {
            if (!Table.Contains(key)) Debug.LogWarning($"[Loc] Falta la clave \"{key}\" en la tabla de textos.");
        }
    }
}
