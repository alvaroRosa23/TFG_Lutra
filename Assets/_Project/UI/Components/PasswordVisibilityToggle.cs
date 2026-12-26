using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Events;
using Lutra.Core.Localization;

namespace Lutra.UI.Components
{
    /// <summary>
    /// Botón que muestra u oculta la contraseña de uno o varios campos. Va en el GameObject del
    /// Button. Con _label cambia el texto ("Ver" / "Ocultar"); con _icon y los dos sprites cambia
    /// el icono (si diseño añade un ojo). Empieza siempre oculta.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PasswordVisibilityToggle : MonoBehaviour
    {
        [SerializeField] private TMP_InputField[]  _inputs;

        [Header("Aspecto (opcional)")]
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private Image           _icon;
        [SerializeField] private Sprite          _showSprite;
        [SerializeField] private Sprite          _hideSprite;

        private Button _button;
        private bool   _visible;

        public bool IsVisible => _visible;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(_onClicked);
            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(_onClicked);
        }

        /// <summary>true = texto en claro; false = asteriscos.</summary>
        public void SetVisible(bool visible)
        {
            _visible = visible;

            if (_inputs != null)
                foreach (var input in _inputs)
                {
                    if (input == null) continue;
                    input.contentType = visible ? TMP_InputField.ContentType.Standard
                                                : TMP_InputField.ContentType.Password;
                    input.ForceLabelUpdate();
                }

            _refreshLabel();
            if (_icon != null)
            {
                var sprite = visible ? _hideSprite : _showSprite;
                if (sprite != null) _icon.sprite = sprite;
            }
        }

        private void OnEnable()
        {
            EventBus.OnLanguageChanged += _onLanguageChanged;
            _refreshLabel();
        }

        private void OnDisable() => EventBus.OnLanguageChanged -= _onLanguageChanged;

        private void _onLanguageChanged(string language) => _refreshLabel();

        private void _refreshLabel()
        {
            if (_label != null) _label.text = Loc.T(_visible ? "form.password_hide" : "form.password_show");
        }

        private void _onClicked() => SetVisible(!_visible);
    }
}
