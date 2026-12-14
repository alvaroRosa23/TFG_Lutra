using UnityEngine;
using UnityEngine.UI;

namespace Lutra.UI.Components
{
    /// <summary>
    /// Reproduce en bucle una animación por fotogramas sobre una Image de la UI (p. ej. la nutria
    /// en reposo del menú principal). Usa tiempo sin escalar, así que no se para con timeScale.
    /// Con _pauseBetweenLoops la nutria se queda quieta un rato entre una repetición y otra.
    ///
    /// Fotogramas recortados (cada PNG con un tamaño distinto, como los de la nutria): con
    /// _keepPixelScale cada uno se pinta a la misma escala de píxel, con su propio tamaño y
    /// alineado abajo en el centro. Si se metieran en una caja fija, los más anchos se verían
    /// más pequeños. La escala sale del alto del RectTransform respecto al primer fotograma.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] _frames;
        [SerializeField, Min(1f)] private float _framesPerSecond = 24f;
        [Tooltip("Segundos en el primer fotograma entre una repetición y la siguiente")]
        [SerializeField, Min(0f)] private float _pauseBetweenLoops = 0f;
        [Tooltip("Fotogramas de distinto tamaño: misma escala para todos, alineados abajo en el centro")]
        [SerializeField] private bool _keepPixelScale = true;

        private Image         _image;
        private RectTransform _rect;
        private float         _pixelScale;
        private int           _frame;
        private float         _timer;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _rect  = (RectTransform)transform;

            if (_keepPixelScale && _frames != null && _frames.Length > 0 && _frames[0] != null)
            {
                // Escala fijada por el primer fotograma y la altura que tiene la Image en la escena
                _pixelScale = _rect.rect.height / _frames[0].rect.height;

                // Pivote abajo-centro sin mover la imagen: los cambios de tamaño crecen hacia arriba
                Vector2 size = _rect.rect.size;
                Vector2 pivotDelta = new Vector2(0.5f, 0f) - _rect.pivot;
                _rect.anchoredPosition += Vector2.Scale(pivotDelta, size);
                _rect.pivot = new Vector2(0.5f, 0f);
                _image.preserveAspect = false;
            }
        }

        private void OnEnable()
        {
            _frame = 0;
            _timer = 0f;
            _show(0);
        }

        private void Update()
        {
            if (_frames == null || _frames.Length < 2) return;

            _timer += Time.unscaledDeltaTime;
            float frameTime = 1f / _framesPerSecond;
            float hold      = _frame == 0 ? frameTime + _pauseBetweenLoops : frameTime;
            if (_timer < hold) return;

            _timer -= hold;
            _frame  = (_frame + 1) % _frames.Length;
            _show(_frame);
        }

        private void _show(int index)
        {
            if (_image == null || _frames == null || index >= _frames.Length) return;
            var sprite = _frames[index];
            if (sprite == null) return;

            _image.sprite = sprite;
            if (_pixelScale > 0f)
                _rect.sizeDelta = sprite.rect.size * _pixelScale;
        }
    }
}
