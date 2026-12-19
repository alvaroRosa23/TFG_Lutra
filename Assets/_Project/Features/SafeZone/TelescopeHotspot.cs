using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lutra.Features.SafeZone
{
    /// <summary>
    /// Zona táctil sobre el telescopio dibujado en el fondo de la habitación (cuelga de RoomContent,
    /// así que se mueve con el arte). Solo responde cuando la colección de estrellas está completa;
    /// entonces un destello late en la lente para indicar que se puede usar.
    /// Mientras está bloqueado no recibe toques: el arrastre pasa directamente a la habitación.
    /// Lo crea el menú Lutra > Zona Segura > Montar telescopio.
    /// </summary>
    public class TelescopeHotspot : MonoBehaviour, IPointerClickHandler
    {
        [Tooltip("Zona táctil transparente (alfa 0) que cubre el telescopio")]
        [SerializeField] private Image         _hitArea;
        [Tooltip("Destello sobre la lente; solo se ve cuando el telescopio está activo")]
        [SerializeField] private Image         _sparkle;
        [SerializeField] private float         _sparkleSpeed = 2.2f;
        [SerializeField] private Vector2       _sparkleAlpha = new Vector2(0.35f, 1f);

        public event Action OnTapped;

        public bool IsInteractive { get; private set; }

        private float _time;

        private void Awake() => SetInteractive(false);

        /// <summary>Activa o bloquea el telescopio (activo = colección completa).</summary>
        public void SetInteractive(bool interactive)
        {
            IsInteractive = interactive;
            if (_hitArea != null)
            {
                _hitArea.enabled       = true;           // transparente; solo cambia si recibe toques
                _hitArea.raycastTarget = interactive;
            }
            if (_sparkle != null) _sparkle.gameObject.SetActive(interactive);
        }

        private void Update()
        {
            if (!IsInteractive || _sparkle == null) return;

            _time += Time.unscaledDeltaTime * _sparkleSpeed;
            float t = 0.5f + 0.5f * Mathf.Sin(_time);
            var color = _sparkle.color;
            color.a = Mathf.Lerp(_sparkleAlpha.x, _sparkleAlpha.y, t);
            _sparkle.color = color;
            float scale = Mathf.Lerp(0.85f, 1.1f, t);
            _sparkle.rectTransform.localScale = new Vector3(scale, scale, 1f);
            _sparkle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _time * 12f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!IsInteractive || eventData.dragging) return;
            OnTapped?.Invoke();
        }

        private void OnDestroy() => OnTapped = null;
    }
}
