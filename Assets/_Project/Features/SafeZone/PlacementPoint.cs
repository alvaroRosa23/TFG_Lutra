using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lutra.Features.SafeZone
{
    /// <summary>
    /// Hueco de la habitación donde se coloca un objeto (baldas, muebles, alféizar, pared).
    ///
    /// El RectTransform es el hueco del mapa de diseño en píxeles del fondo, con el pivote abajo en
    /// el centro (0.5, 0): ahí se apoya la base del objeto. Sin cuadrados: vacío no se ve; durante la
    /// colocación los huecos donde cabe muestran el propio objeto semitransparente (vista previa de
    /// cómo quedará); ocupado se ve el sprite del objeto a su tamaño (ver SafeZoneItem.roomScale).
    ///
    /// Acepta drops de DraggableItem y toques (colocar aquí / gestionar el objeto colocado).
    /// </summary>
    public class PlacementPoint : MonoBehaviour, IDropHandler, IPointerClickHandler
    {
        [Header("Configuración")]
        [Tooltip("Se guarda en SQLite y Firestore: nunca cambiar el de un hueco existente; los nuevos, al final")]
        public int      placementIndex;
        [Tooltip("Pared, Grande, Mediano o Pequeño (ver ItemSizeRules)")]
        public ItemSize slotSize = ItemSize.Medium;

        [Header("Referencias")]
        [Tooltip("Opcional: padre del objeto colocado (por defecto, el propio hueco)")]
        [SerializeField] private Transform _itemAnchor;
        [Tooltip("Zona táctil del hueco: Image transparente que lo cubre entero (se ajusta sola)")]
        [SerializeField] private Image     _highlightImage;

        [Header("Vista previa al colocar")]
        [Tooltip("Opacidad media de la vista previa del objeto en los huecos donde cabe")]
        [SerializeField, Range(0f, 1f)] private float _previewAlpha = 0.45f;
        [Tooltip("Cuánto oscila la opacidad (latido para que se vea que se puede tocar)")]
        [SerializeField, Range(0f, 0.5f)] private float _previewPulse = 0.12f;

        public bool   IsOccupied     { get; private set; }
        public string OccupiedItemId { get; private set; }

        /// <summary>Se dispara cuando se recibe un drop de DraggableItem.</summary>
        public event Action<int, string> OnDropReceived;   // (placementIndex, itemId)

        /// <summary>Se dispara cuando el usuario toca este punto.</summary>
        public event Action<int> OnTapped;                 // (placementIndex)

        public Transform ItemAnchor => _itemAnchor != null ? _itemAnchor : transform;

        private bool       _placementModeActive;
        private bool       _validTarget;
        private GameObject _placedItemGo;
        private Image      _itemImage;
        private Image      _preview;
        private float      _time;

        // ── Unity lifecycle ────────────────────────────────────────────

        private void Awake()
        {
            _setupHitArea();
            _refresh();
        }

        private void Update()
        {
            if (_preview == null || !_preview.enabled) return;
            // El latido ayuda a ver los huecos válidos sobre el arte
            _time += Time.unscaledDeltaTime;
            float alpha = Mathf.Clamp01(_previewAlpha + _previewPulse * Mathf.Sin(_time * 4f));
            _preview.color = new Color(1f, 1f, 1f, alpha);
        }

        // ── API pública ────────────────────────────────────────────────

        /// <summary>Ocupa o vacía el hueco. Con definición, pinta su prefab o, si no tiene, su sprite.</summary>
        public void SetOccupied(bool occupied, string itemId = null, SafeZoneItem definition = null)
        {
            IsOccupied     = occupied;
            OccupiedItemId = occupied ? itemId : null;

            if (_placedItemGo != null)
            {
                _placedItemGo.SetActive(false);
                Destroy(_placedItemGo);
                _placedItemGo = null;
            }

            if (occupied && definition != null && definition.prefab != null)
                _placedItemGo = Instantiate(definition.prefab, ItemAnchor, false);

            _itemImage = _showSprite(_itemImage, "Item",
                occupied && definition != null && definition.prefab == null ? definition : null, 1f);
            _refresh();
        }

        /// <summary>Entra o sale de la colocación de <paramref name="pending"/> (null al salir).</summary>
        public void SetPlacementMode(bool active, SafeZoneItem pending)
        {
            _placementModeActive = active;
            _validTarget         = active && pending != null && !IsOccupied && Accepts(pending.size);
            _time                = 0f;
            _preview = _showSprite(_preview, "Preview", _validTarget ? pending : null, _previewAlpha);
            _refresh();
        }

        public bool Accepts(ItemSize itemSize) => itemSize.Fits(slotSize);

        // ── IDropHandler ───────────────────────────────────────────────

        public void OnDrop(PointerEventData eventData)
        {
            var draggable = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<DraggableItem>() : null;
            if (draggable == null || IsOccupied) return;
            if (!Accepts(draggable.Size)) return;

            OnDropReceived?.Invoke(placementIndex, draggable.ItemId);
        }

        // ── IPointerClickHandler ───────────────────────────────────────

        public void OnPointerClick(PointerEventData eventData)
        {
            OnTapped?.Invoke(placementIndex);
        }

        // ── Privados ───────────────────────────────────────────────────

        /// <summary>
        /// Solo recibe toques donde hace falta: huecos válidos durante la colocación (para colocar)
        /// y huecos ocupados fuera de ella (para guardar/vender). El resto deja pasar el toque.
        /// _highlightImage nunca se desactiva: es transparente y solo cambia su raycastTarget.
        /// </summary>
        private void _refresh()
        {
            if (_highlightImage != null)
            {
                _highlightImage.enabled       = true;
                _highlightImage.color         = Color.clear;
                _highlightImage.raycastTarget = _placementModeActive ? _validTarget : IsOccupied;
            }

            // Durante la colocación los objetos no tapan los huecos de detrás
            if (_itemImage != null) _itemImage.raycastTarget = IsOccupied && !_placementModeActive;
        }

        private void _setupHitArea()
        {
            if (_highlightImage == null) return;
            var rt = _highlightImage.rectTransform;
            if (rt.parent != transform) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _highlightImage.sprite = null;
        }

        /// <summary>
        /// Pinta el sprite de <paramref name="definition"/> con la base en el pivote del hueco, a su
        /// tamaño en el fondo (null lo oculta). Se usa para el objeto colocado y para la vista previa.
        /// </summary>
        private Image _showSprite(Image image, string objectName, SafeZoneItem definition, float alpha)
        {
            if (definition == null || definition.previewSprite == null)
            {
                if (image != null) image.enabled = false;
                return image;
            }

            if (image == null)
            {
                var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(ItemAnchor, false);
                go.transform.SetAsFirstSibling();
                image = go.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget  = false;
                var rt = image.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot     = new Vector2(0.5f, 0f);
                rt.anchoredPosition = Vector2.zero;
            }

            var sprite = definition.previewSprite;
            float scale = definition.roomScale > 0f ? definition.roomScale : 1f;
            image.sprite  = sprite;
            image.color   = new Color(1f, 1f, 1f, alpha);
            image.enabled = true;
            image.rectTransform.sizeDelta = sprite.rect.size * scale;
            return image;
        }
    }
}
