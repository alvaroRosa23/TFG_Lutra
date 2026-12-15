using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using TMPro;

namespace Lutra.Minigames
{
    /// <summary>
    /// Fila del secuenciador (prefab): etiqueta del sonido + 8 botones de step.
    /// BeatmakerView instancia una fila por pista y escucha OnStepClicked.
    ///
    /// Con el arte del minijuego cada step es un cuadrado (vacío o relleno del color del
    /// instrumento) con el icono del instrumento encima: el icono es un hijo "Icon" que se crea
    /// aquí en Awake (no hay que montarlo en el prefab). La etiqueta de texto queda oculta.
    /// </summary>
    public class BeatmakerTrackRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _label;
        [FormerlySerializedAs("_beatButtons")] [SerializeField] private Button[] _stepButtons = new Button[BeatmakerPatternState.StepCount];

        /// <summary>Índice del step pulsado (0-7).</summary>
        public event Action<int> OnStepClicked;

        public int StepCount => _stepButtons != null ? _stepButtons.Length : 0;

        // Margen del icono dentro del cuadrado (fracción del lado; el icono conserva su proporción)
        private const float IconInset = 0.2f;

        private Image[] _icons;

        private void Awake()
        {
            if (_stepButtons == null) return;

            for (int i = 0; i < _stepButtons.Length; i++)
            {
                if (_stepButtons[i] == null) continue;
                int step = i; // captura local: evita el bug de cierre sobre variable de bucle
                _stepButtons[i].onClick.AddListener(() => OnStepClicked?.Invoke(step));
            }

            _createIcons();
        }

        private void OnDestroy() => OnStepClicked = null;

        public void SetLabel(string text)
        {
            if (_label != null) _label.text = text;
        }

        public void SetStepColor(int step, Color color)
        {
            if (_stepButtons == null || step < 0 || step >= _stepButtons.Length) return;

            var button = _stepButtons[step];
            if (button == null || button.image == null) return;
            button.image.color = color;
        }

        /// <summary>
        /// Arte de un step: cuadrado de fondo y icono (con su color). El cuadrado se dibuja en
        /// 9-slice (borde de 20 px en su .meta): llena la celda sin deformar las esquinas.
        /// Sin sprite de fondo se deja el que traiga el prefab.
        /// </summary>
        public void SetStepVisual(int step, Sprite background, Sprite icon, Color iconColor)
        {
            if (_stepButtons == null || step < 0 || step >= _stepButtons.Length) return;

            var button = _stepButtons[step];
            if (button != null && button.image != null && background != null)
            {
                button.image.sprite         = background;
                button.image.type           = background.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                button.image.preserveAspect = button.image.type == Image.Type.Simple;
                button.image.color          = Color.white;
            }

            var iconImage = _icons != null && step < _icons.Length ? _icons[step] : null;
            if (iconImage == null) return;

            iconImage.sprite  = icon;
            iconImage.color   = iconColor;
            iconImage.enabled = icon != null;
        }

        public RectTransform GetStepRect(int step)
        {
            if (_stepButtons == null || step < 0 || step >= _stepButtons.Length) return null;
            return _stepButtons[step] != null ? _stepButtons[step].transform as RectTransform : null;
        }

        /// <summary>Un Image "Icon" centrado en cada step, sin recibir toques (los recibe el botón).</summary>
        private void _createIcons()
        {
            _icons = new Image[_stepButtons.Length];

            for (int i = 0; i < _stepButtons.Length; i++)
            {
                if (_stepButtons[i] == null) continue;

                var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(_stepButtons[i].transform, false);
                rect.anchorMin = new Vector2(IconInset, IconInset);
                rect.anchorMax = new Vector2(1f - IconInset, 1f - IconInset);
                rect.offsetMin = rect.offsetMax = Vector2.zero;

                var image = go.GetComponent<Image>();
                image.raycastTarget  = false;
                image.preserveAspect = true;
                image.enabled        = false;
                _icons[i] = image;
            }
        }
    }
}
