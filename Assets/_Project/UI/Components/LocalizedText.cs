using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Lutra.Core.Events;
using Lutra.Core.Localization;

namespace Lutra.UI.Components
{
    /// <summary>
    /// Texto fijo de una escena o prefab: muestra su clave de la tabla en el idioma actual. No ponerlo
    /// en textos que escribe el código (esos usan Loc.T) ni en objetos que se clonan: se pisarían.
    /// Sirve para TextMeshPro y para el Text antiguo (casillas del registro).
    /// </summary>
    [DisallowMultipleComponent]
    public class LocalizedText : MonoBehaviour
    {
        [Tooltip("Clave en Resources/Localization/Strings.csv")]
        [SerializeField] private string _key;

        private TMP_Text _label;
        private Text     _legacyLabel;

        private void Awake()
        {
            _label       = GetComponent<TMP_Text>();
            _legacyLabel = GetComponent<Text>();
        }

        private void OnEnable()
        {
            EventBus.OnLanguageChanged += _onLanguageChanged;
            _refresh();
        }

        /// <summary>Cambia la clave por código (copias de un texto de la escena); null deja de traducirlo.</summary>
        public void SetKey(string key)
        {
            _key = key;
            _refresh();
        }

        private void OnDisable() => EventBus.OnLanguageChanged -= _onLanguageChanged;

        private void _onLanguageChanged(string language) => _refresh();

        private void _refresh()
        {
            if (string.IsNullOrEmpty(_key)) return;
            string text = Loc.T(_key);
            if (_label       != null) _label.text       = text;
            if (_legacyLabel != null) _legacyLabel.text = text;
        }
    }
}
