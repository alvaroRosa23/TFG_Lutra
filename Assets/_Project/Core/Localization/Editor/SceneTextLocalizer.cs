#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Lutra.UI.Components;

namespace Lutra.Core.Localization.EditorTools
{
    /// <summary>
    /// <b>Lutra > Localización > Localizar textos de la escena abierta</b>: pone LocalizedText en los
    /// textos fijos de la escena, según SceneTexts.csv (escena, id del texto en el archivo, clave y
    /// texto que tenía). Los textos que escribe el código no están en la lista.
    /// Se puede repetir (no duplica nada), se deshace con Ctrl+Z y no guarda la escena.
    /// Si un texto ya no es el esperado (se ha editado o borrado) no lo toca y lo avisa.
    /// </summary>
    public static class SceneTextLocalizer
    {
        private const string MapPath   = "Assets/_Project/Core/Localization/Editor/SceneTexts.csv";
        private const string TablePath = "Assets/Resources/Localization/Strings.csv";
        private const string Title     = "Localizar textos de la escena";

        [MenuItem("Lutra/Localización/Localizar textos de la escena abierta")]
        private static void _localizeOpenScene()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog(Title, "Sal del modo Play antes de ejecutarlo.", "Aceptar");
                return;
            }

            var scene   = EditorSceneManager.GetActiveScene();
            var map     = LocalizationTable.Parse(File.ReadAllText(MapPath));
            var table   = LocalizationTable.Parse(File.ReadAllText(TablePath));
            var entries = map.Keys.Where(k => map.Get(k, "scene") == scene.name).ToList();
            if (entries.Count == 0)
            {
                EditorUtility.DisplayDialog(Title, $"\"{scene.name}\" no tiene textos fijos que localizar.", "Aceptar");
                return;
            }

            var labels  = _labelsById(scene);
            var skipped = new StringBuilder();
            int added   = 0, already = 0;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Title);
            int group = Undo.GetCurrentGroup();

            foreach (string entry in entries)
            {
                string key      = map.Get(entry, "text_key");
                string expected = map.Get(entry, "current");
                string spanish  = table.Get(key, Languages.Spanish);

                if (spanish == null) { skipped.AppendLine($"· {key}: no está en la tabla"); continue; }
                if (!labels.TryGetValue(map.Get(entry, "file_id"), out var label))
                { skipped.AppendLine($"· {key}: no se encuentra el texto \"{expected}\""); continue; }

                if (label.GetComponent<LocalizedText>() != null) { already++; continue; }

                string current = _normalize(_getText(label));
                if (current != _normalize(expected) && current != _normalize(spanish))
                { skipped.AppendLine($"· {key}: ahora pone \"{current}\" y se esperaba \"{expected}\""); continue; }

                var localized  = Undo.AddComponent<LocalizedText>(label.gameObject);
                var serialized = new SerializedObject(localized);
                serialized.FindProperty("_key").stringValue = key;
                serialized.ApplyModifiedProperties();
                if (current != _normalize(spanish)) _setText(label, spanish);
                added++;
            }

            Undo.CollapseUndoOperations(group);
            if (added > 0) EditorSceneManager.MarkSceneDirty(scene);

            string summary = $"{scene.name}: {added} textos localizados, {already} ya lo estaban, " +
                             $"{entries.Count - added - already} sin tocar.";
            if (skipped.Length > 0) Debug.LogWarning($"[Localización] {summary}\n{skipped}");
            else                    Debug.Log($"[Localización] {summary}");
            EditorUtility.DisplayDialog(Title, summary + (skipped.Length > 0 ? "\n\nLos que no se han tocado están en la consola." : string.Empty)
                                               + (added > 0 ? "\n\nGuarda la escena (Ctrl+S)." : string.Empty), "Aceptar");
        }

        /// <summary>Textos de la escena (también los de paneles apagados) por su id en el archivo .unity.</summary>
        private static Dictionary<string, MaskableGraphic> _labelsById(UnityEngine.SceneManagement.Scene scene)
        {
            var labels = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MaskableGraphic>(true))
                .Where(g => g is TMP_Text || g is Text).ToArray();
            var ids = new GlobalObjectId[labels.Length];
            GlobalObjectId.GetGlobalObjectIdsSlow(labels.Cast<Object>().ToArray(), ids);

            var result = new Dictionary<string, MaskableGraphic>();
            for (int i = 0; i < labels.Length; i++)
                if (ids[i].targetPrefabId == 0) result[ids[i].targetObjectId.ToString()] = labels[i];
            return result;
        }

        private static string _getText(MaskableGraphic label) => label is TMP_Text tmp ? tmp.text : ((Text)label).text;

        private static void _setText(MaskableGraphic label, string text)
        {
            Undo.RecordObject(label, Title);
            if (label is TMP_Text tmp) tmp.text = text;
            else ((Text)label).text = text;
            EditorUtility.SetDirty(label);
        }

        /// <summary>Compara sin importar espacios ni saltos de línea.</summary>
        private static string _normalize(string text)
            => string.Join(" ", (text ?? string.Empty).Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries));
    }
}
#endif
