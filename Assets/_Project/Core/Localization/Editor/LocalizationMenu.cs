#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lutra.Core.Localization.EditorTools
{
    /// <summary>
    /// Menús de Lutra > Localización: ver la app en otro idioma sin publicarlo y recargar la tabla.
    /// La vista previa dura lo que la sesión del editor y manda sobre el idioma del usuario.
    /// (Está dentro de LutraCore, por eso va entero en #if UNITY_EDITOR.)
    /// </summary>
    public static class LocalizationMenu
    {
        private const string Root      = "Lutra/Localización/";
        private const string TablePath = "Assets/Resources/Localization/Strings.csv";

        [MenuItem(Root + "Vista previa/Desactivada (idioma del usuario)")]
        private static void _previewOff() => _setPreview(string.Empty);

        [MenuItem(Root + "Vista previa/Inglés")]
        private static void _previewEnglish() => _setPreview(Languages.English);

        [MenuItem(Root + "Vista previa/Pseudoidioma (textos largos)")]
        private static void _previewPseudo() => _setPreview(Languages.Pseudo);

        [MenuItem(Root + "Recargar tabla de textos")]
        private static void _reload()
        {
            AssetDatabase.ImportAsset(TablePath);
            Loc.UseTable(LocalizationTable.Parse(File.ReadAllText(TablePath)));
            Events.EventBus.EmitLanguageChanged(Loc.Language);
            Debug.Log("[Localización] Tabla de textos recargada.");
        }

        private static void _setPreview(string language)
        {
            SessionState.SetString(Systems.SettingsManager.LanguagePreviewKey, language);
            if (Application.isPlaying && Architecture.ServiceLocator.TryGet<Systems.SettingsManager>(out var settings))
                settings.ApplyLanguage();
            Debug.Log($"[Localización] Vista previa: {(language.Length == 0 ? "desactivada" : language)}.");
        }
    }
}
#endif
