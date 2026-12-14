using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Lutra.UI.Components
{
    /// <summary>
    /// Controla la apariencia visual de un icono de día en la barra de racha.
    /// Diseñado para un prefab sencillo: un círculo + (opcional) un texto central.
    ///
    /// Setup en Inspector:
    ///   - _circleImage: Image del círculo de fondo.
    ///   - _completedSprite / _missedSprite: iconos de diseño (YES_ICON / NO_ICON). Con sprite,
    ///     el círculo se pinta en blanco para que el icono se vea con sus colores.
    ///   - _checkmark: texto central opcional; ya no se usa ("OK", "o", "X") y se deja vacío.
    ///   - Colores para los estados sin icono (hoy pendiente, vacío) y como respaldo.
    /// </summary>
    public class StreakIconPrefabSetup : MonoBehaviour
    {
        [SerializeField] private Image           _circleImage;
        [SerializeField] private TextMeshProUGUI _checkmark;

        [Header("Iconos")]
        [SerializeField] private Sprite _completedSprite;
        [SerializeField] private Sprite _missedSprite;

        [Header("Colores")]
        [SerializeField] private Color _completedColor = new Color(0.5921569f, 0.7098039f, 0.5372549f, 1f); // #97B589 verde
        [SerializeField] private Color _todayColor     = new Color(0.910f, 0.451f, 0.228f, 1f); // #E8733A naranja
        [SerializeField] private Color _emptyColor     = new Color(0.9137256f, 0.8980393f, 0.8588236f, 1f); // #E9E5DB gris
        [SerializeField] private Color _missedColor    = new Color(0.886f, 0.294f, 0.290f, 1f); // #E24B4A rojo

        private Sprite _circleSprite;

        private void Awake()
        {
            if (_circleImage != null) _circleSprite = _circleImage.sprite;
            if (_checkmark   != null) _checkmark.text = string.Empty;
        }

        // ── API pública ────────────────────────────────────────────────

        /// <summary>
        /// Aplica el estado visual del icono según su posición en la racha.
        /// - completed: icono de hecho (o círculo verde).
        /// - isToday y !completed: círculo naranja (día pendiente).
        /// - !completed y !isToday: círculo gris.
        /// </summary>
        public void SetState(bool completed, bool isToday)
        {
            if (completed)    _apply(_completedSprite, _completedColor);
            else if (isToday) _apply(null, _todayColor);
            else              _apply(null, _emptyColor);
        }

        /// <summary>Estado de día pasado sin registro: icono de aspa (o círculo rojo).</summary>
        public void SetMissed() => _apply(_missedSprite, _missedColor);

        // ── Métodos privados ───────────────────────────────────────────

        private void _apply(Sprite icon, Color fallbackColor)
        {
            if (_checkmark != null) _checkmark.text = string.Empty;
            if (_circleImage == null) return;

            if (icon != null)
            {
                _circleImage.sprite         = icon;
                _circleImage.color          = Color.white;
                _circleImage.preserveAspect = true;
            }
            else
            {
                _circleImage.sprite = _circleSprite;
                _circleImage.color  = fallbackColor;
            }
        }
    }
}
