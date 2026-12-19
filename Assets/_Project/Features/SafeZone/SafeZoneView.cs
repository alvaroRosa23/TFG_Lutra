using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Data.Models;

namespace Lutra.Features.SafeZone
{
    /// <summary>
    /// Vista de la Zona Segura. Gestiona la habitación decorable, el inventario de objetos
    /// comprados y la tienda. No contiene lógica de negocio.
    /// </summary>
    public class SafeZoneView : MonoBehaviour
    {
        // ── Tabs ───────────────────────────────────────────────────────

        [Header("Tabs")]
        [SerializeField] private Button     _roomTabButton;
        [SerializeField] private Button     _shopTabButton;
        [Tooltip("Color de la pestaña elegida (Tienda/Habitación y Decoración/Accesorios); se mantiene " +
                 "aunque se toque otra cosa")]
        [SerializeField] private Color      _tabSelectedColor   = new Color(0.9607843f, 0.9607843f, 0.9607843f, 1f);
        [SerializeField] private Color      _tabUnselectedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        [SerializeField] private GameObject _roomPanel;
        [SerializeField] private GameObject _shopPanel;

        // ── Habitación ─────────────────────────────────────────────────

        [Header("Habitación")]
        [Tooltip("Habitación panorámica (Panel_Room): fondo deslizable y día/noche")]
        [SerializeField] private SafeZoneRoom        _room;
        [SerializeField] private PlacementPoint[]    _placementPoints;
        [SerializeField] private TextMeshProUGUI     _coinsLabel;
        [Tooltip("Libro fijo de la habitación: abre la colección de estrellas")]
        [SerializeField] private Button              _starBookButton;
        [Tooltip("Telescopio dibujado en el fondo: activo cuando la colección de estrellas está completa")]
        [SerializeField] private TelescopeHotspot    _telescope;

        // ── Inventario (barra inferior de items sin colocar) ───────────

        [Header("Inventario")]
        [SerializeField] private Canvas     _rootCanvasOverride;
        [SerializeField] private GameObject _inventoryBar;
        [Tooltip("Abre y cierra la barra de inventario (plegada por defecto). Sin asignar, la barra está siempre abierta")]
        [SerializeField] private Button          _inventoryToggleButton;
        [SerializeField] private TextMeshProUGUI _inventoryToggleLabel;
        [SerializeField] private Transform  _inventoryContainer;
        [SerializeField] private GameObject _inventoryItemPrefab;

        // ── Tienda ─────────────────────────────────────────────────────

        [Header("Tienda")]
        [SerializeField] private Transform  _shopContainer;
        [SerializeField] private GameObject _shopItemPrefab;
        [SerializeField] private Button     _shopTabDecorationButton;
        [SerializeField] private Button     _shopTabAccessoryButton;
        [Tooltip("Texto \"PRÓXIMAMENTE\" de la pestaña Accesorios (los accesorios de la mascota no se venden aún)")]
        [SerializeField] private GameObject _shopComingSoonLabel;

        // ── Diálogo de confirmación de compra ──────────────────────────

        [Header("Diálogo compra")]
        [SerializeField] private GameObject      _confirmBuyDialog;
        [SerializeField] private Image           _confirmBuyPreview;
        [SerializeField] private TextMeshProUGUI _confirmBuyNameLabel;
        [SerializeField] private TextMeshProUGUI _confirmBuyPriceLabel;
        [SerializeField] private TextMeshProUGUI _confirmBuyCurrentCoinsLabel;
        [SerializeField] private TextMeshProUGUI _confirmBuyAfterCoinsLabel;
        [SerializeField] private Button          _confirmBuyButton;
        [SerializeField] private Button          _cancelBuyButton;

        // ── Diálogo de opciones de item en habitación (guardar / vender) ─────

        [Header("Diálogo opciones habitación")]
        [SerializeField] private GameObject      _roomItemOptionsDialog;
        [SerializeField] private TextMeshProUGUI _roomItemNameLabel;
        [SerializeField] private Button          _removeButton;
        [SerializeField] private Button          _sellButton;
        [SerializeField] private Button          _cancelRoomOptionsButton;
        [Tooltip("Solo visible en ítems con interacción (p. ej. telescopio)")]
        [SerializeField] private Button          _useItemButton;
        [SerializeField] private TextMeshProUGUI _useItemButtonLabel;

        // ── Diálogo de confirmación de venta ───────────────────────────

        [Header("Diálogo confirmación venta")]
        [SerializeField] private GameObject      _sellConfirmDialog;
        [SerializeField] private TextMeshProUGUI _sellMessageLabel;
        [SerializeField] private TextMeshProUGUI _sellCoinsLabel;
        [SerializeField] private Button          _confirmSellButton;
        [SerializeField] private Button          _cancelSellButton;

        // ── Popup de opciones de item del inventario ───────────────────

        [Header("Popup inventario")]
        [SerializeField] private GameObject      _inventoryItemPopup;
        [SerializeField] private TextMeshProUGUI _popupNameLabel;
        [SerializeField] private Button          _popupPlaceButton;
        [SerializeField] private Button          _popupSellButton;
        /// <summary>Botón invisible que cubre la pantalla; cierra el popup al pulsar fuera.</summary>
        [SerializeField] private Button          _popupBackdrop;

        // ── Feedback ───────────────────────────────────────────────────

        [Header("Feedback")]
        [SerializeField] private GameObject _notEnoughCoinsPanel;

        // ── Eventos públicos ───────────────────────────────────────────

        public Action<SafeZoneItem> OnBuyRequested;
        public Action               OnBuyConfirmed;
        public Action               OnBuyCancelled;

        public Action<SafeZoneItem> OnPlaceRequested;
        public Action<int>          OnPlacementConfirmed;
        public Action               OnPlacementCancelled;

        /// <summary>El usuario pulsa "Vender" en un ítem del inventario (no colocado).</summary>
        public Action<SafeZoneItem> OnSellInventoryRequested;

        public Action<int>          OnRoomItemTapped;
        public Action               OnRemoveConfirmed;
        /// <summary>El usuario pulsa "Vender" en el contextMenu; la View muestra SellConfirm.</summary>
        public Action               OnSellPreviewRequested;
        public Action               OnSellConfirmed;
        public Action               OnSellCancelled;

        /// <summary>Se dispara cuando DraggableItem suelta sobre un PlacementPoint.</summary>
        public Action<int, string>  OnDropReceived;

        /// <summary>El usuario pulsa el libro de la habitación.</summary>
        public Action               OnStarBookRequested;
        /// <summary>El usuario pulsa "Usar" en el menú de un ítem colocado con interacción.</summary>
        public Action               OnUseItemRequested;
        /// <summary>El usuario toca el telescopio del fondo (solo si está activo).</summary>
        public Action               OnTelescopeRequested;

        // ── Estado interno ─────────────────────────────────────────────

        private bool          _placementModeActive;
        private ItemSize _pendingSize;
        private Canvas        _rootCanvas;
        private SafeZoneItem  _selectedInventoryItem;
        private int           _unplacedCount;
        private bool          _inventoryOpen;
        private bool          _shopOpen;
        private bool?         _activeShopFilter;   // null = todos, false = decoración, true = accesorios

        private readonly List<(GameObject go, ItemCategory category)> _shopItems = new();

        // ── Unity lifecycle ────────────────────────────────────────────

        private void Awake()
        {
            _rootCanvas = _rootCanvasOverride != null
                ? _rootCanvasOverride
                : GetComponentInParent<Canvas>();

            _roomTabButton?.onClick.AddListener(_onRoomTabClicked);
            _shopTabButton?.onClick.AddListener(_onShopTabClicked);
            _confirmBuyButton?.onClick.AddListener(() => OnBuyConfirmed?.Invoke());
            _cancelBuyButton?.onClick.AddListener(() => OnBuyCancelled?.Invoke());
            _removeButton?.onClick.AddListener(() => OnRemoveConfirmed?.Invoke());
            _sellButton?.onClick.AddListener(() => OnSellPreviewRequested?.Invoke());
            _cancelRoomOptionsButton?.onClick.AddListener(() => OnSellCancelled?.Invoke());
            _confirmSellButton?.onClick.AddListener(() => OnSellConfirmed?.Invoke());
            _cancelSellButton?.onClick.AddListener(() => OnSellCancelled?.Invoke());
            _starBookButton?.onClick.AddListener(() => OnStarBookRequested?.Invoke());
            _useItemButton?.onClick.AddListener(() => OnUseItemRequested?.Invoke());
            if (_telescope != null) _telescope.OnTapped += _onTelescopeTapped;

            _shopTabDecorationButton?.onClick.AddListener(_onShopDecorationTabClicked);
            _shopTabAccessoryButton?.onClick.AddListener(_onShopAccessoryTabClicked);
            _popupBackdrop?.onClick.AddListener(HideInventoryItemPopup);
            _popupPlaceButton?.onClick.AddListener(_onPopupPlaceClicked);
            _popupSellButton?.onClick.AddListener(_onPopupSellClicked);
            _refreshTabs();

            _confirmBuyDialog?.SetActive(false);
            _roomItemOptionsDialog?.SetActive(false);
            _sellConfirmDialog?.SetActive(false);
            _inventoryItemPopup?.SetActive(false);
            // El backdrop es invisible y ocupa toda la pantalla: si se queda activo bloquea la habitación
            _popupBackdrop?.gameObject.SetActive(false);
            _notEnoughCoinsPanel?.SetActive(false);
            _shopPanel?.SetActive(false);
            _inventoryBar?.SetActive(false);
            _inventoryToggleButton?.gameObject.SetActive(false);
            _inventoryToggleButton?.onClick.AddListener(_onInventoryToggleClicked);

            _subscribeToPlacementPoints();
        }

        private void OnDestroy()
        {
            _roomTabButton?.onClick.RemoveAllListeners();
            _shopTabButton?.onClick.RemoveAllListeners();
            _confirmBuyButton?.onClick.RemoveAllListeners();
            _cancelBuyButton?.onClick.RemoveAllListeners();
            _removeButton?.onClick.RemoveAllListeners();
            _sellButton?.onClick.RemoveAllListeners();
            _cancelRoomOptionsButton?.onClick.RemoveAllListeners();
            _confirmSellButton?.onClick.RemoveAllListeners();
            _cancelSellButton?.onClick.RemoveAllListeners();
            _starBookButton?.onClick.RemoveAllListeners();
            _useItemButton?.onClick.RemoveAllListeners();
            if (_telescope != null) _telescope.OnTapped -= _onTelescopeTapped;
            _shopTabDecorationButton?.onClick.RemoveAllListeners();
            _shopTabAccessoryButton?.onClick.RemoveAllListeners();
            _popupBackdrop?.onClick.RemoveAllListeners();
            _popupPlaceButton?.onClick.RemoveAllListeners();
            _popupSellButton?.onClick.RemoveAllListeners();
            _inventoryToggleButton?.onClick.RemoveAllListeners();

            _unsubscribeFromPlacementPoints();

            OnBuyRequested           = null;
            OnBuyConfirmed           = null;
            OnBuyCancelled           = null;
            OnPlaceRequested         = null;
            OnPlacementConfirmed     = null;
            OnPlacementCancelled     = null;
            OnSellInventoryRequested = null;
            OnRoomItemTapped         = null;
            OnRemoveConfirmed        = null;
            OnSellPreviewRequested   = null;
            OnSellConfirmed          = null;
            OnSellCancelled          = null;
            OnDropReceived           = null;
            OnStarBookRequested      = null;
            OnUseItemRequested       = null;
        }

        // ── API pública ────────────────────────────────────────────────

        /// <summary>Al abrir la Zona Segura: muestra el trozo central de la habitación y pliega el inventario.</summary>
        public void ResetRoom()
        {
            if (_room != null && _room.isActiveAndEnabled)
                _room.CenterView();

            _inventoryOpen = false;
            _updateInventoryVisibility();
        }

        /// <summary>Actualiza la habitación con los ítems colocados.</summary>
        public void RefreshRoom(List<InventoryItem> inventory, SafeZoneItem[] allItems)
        {
            if (_placementPoints == null) return;

            // Limpiar todos los puntos
            foreach (var point in _placementPoints)
                if (point != null) point.SetOccupied(false);

            if (inventory == null || allItems == null) return;

            foreach (var inv in inventory)
            {
                if (!inv.IsPlaced || inv.PlacementIndex < 0) continue;
                if (inv.PlacementIndex >= _placementPoints.Length) continue;

                var point = _placementPoints[inv.PlacementIndex];
                if (point == null) continue;

                var def = _findItem(inv.ItemId, allItems);
                if (def == null) continue;

                if (def.category != ItemCategory.MascotAccessory)
                    point.SetOccupied(true, inv.ItemId, def);
            }
        }

        /// <summary>Actualiza la barra de inventario con los ítems comprados pero no colocados.</summary>
        public void RefreshInventoryBar(List<InventoryItem> inventory, SafeZoneItem[] allItems)
        {
            _clearContainer(_inventoryContainer);

            if (inventory == null || allItems == null || _inventoryItemPrefab == null) return;

            int unplaced = 0;

            foreach (var inv in inventory)
            {
                if (inv.IsPlaced) continue;

                var def = _findItem(inv.ItemId, allItems);
                if (def == null || def.category == ItemCategory.MascotAccessory) continue;
                if (def.size == ItemSize.None) continue;

                unplaced++;

                var go   = Instantiate(_inventoryItemPrefab, _inventoryContainer, false);
                var view = go.GetComponent<InventoryItemView>();

                if (view != null)
                    view.Setup(def, (item, anchor) => _showInventoryItemPopup(item, anchor));

                // Reutilizar DraggableItem si el prefab ya lo tiene, si no añadir uno nuevo
                // (sin ??: el fake-null de Unity no es null de C#)
                var draggable = go.GetComponent<DraggableItem>();
                if (draggable == null) draggable = go.AddComponent<DraggableItem>();
                draggable.Setup(def.itemId, def.size, _rootCanvas);
                draggable.OnDragStarted   += d => { HideInventoryItemPopup(); EnterPlacementMode(def); };
                draggable.OnDragMoved     += (d, screenPos) => { if (_room != null) _room.SetDragPointer(screenPos); };
                draggable.OnDragCancelled += d => ExitPlacementMode();
            }

            _unplacedCount = unplaced;
            _updateInventoryVisibility();

            if (_inventoryContainer is RectTransform rt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        /// <summary>Actualiza la tienda con los ítems disponibles para comprar.</summary>
        public void RefreshShop(SafeZoneItem[] items, List<string> ownedIds, int coins, int currentStreak)
        {
            _shopItems.Clear();
            _clearContainer(_shopContainer);
            UpdateCoins(coins);

            if (items == null || _shopItemPrefab == null) return;

            foreach (var item in items)
            {
                if (item == null) continue;
                if (item.isUnlockedByDefault || item.isRewardOnly) continue;
                if (ownedIds != null && ownedIds.Contains(item.itemId)) continue;

                var go   = Instantiate(_shopItemPrefab, _shopContainer, false);
                var view = go.GetComponent<ShopItemView>();
                if (view != null)
                {
                    SafeZoneItem captured = item;
                    view.Setup(item, i => OnBuyRequested?.Invoke(i),
                               locked: item.requiredStreakDays > currentStreak);
                }
                _shopItems.Add((go, item.category));
            }

            _filterShopItems();
        }

        /// <summary>Muestra el diálogo de confirmación de compra.</summary>
        public void ShowConfirmBuyDialog(SafeZoneItem item, int currentCoins, int coinsAfter)
        {
            if (_confirmBuyDialog == null) return;

            if (_confirmBuyNameLabel  != null) _confirmBuyNameLabel.text  = item.displayName;
            if (_confirmBuyPreview    != null && item.previewSprite != null)
            {
                _confirmBuyPreview.sprite         = item.previewSprite;
                _confirmBuyPreview.preserveAspect = true; // sin achatar: los sprites tienen proporciones distintas
            }

            // Como una resta: Tienes / − Precio / ──── / Te quedan (etiqueta a la izquierda,
            // cifra a la derecha, en la columna junto a la foto)
            bool byStreak = item.requiredStreakDays > 0;
            if (_confirmBuyCurrentCoinsLabel != null)
                _confirmBuyCurrentCoinsLabel.text = _moneyRow("Tienes", $"{currentCoins}", null);

            if (_confirmBuyPriceLabel != null)
                _confirmBuyPriceLabel.text = byStreak
                    ? _moneyRow("Precio", "Gratis", "#8FE3A6")
                    : _moneyRow("Precio", $"- {item.coinCost}", "#FF9C8A");

            if (_confirmBuyAfterCoinsLabel != null)
                _confirmBuyAfterCoinsLabel.text = _moneyRow("Te quedan",
                    $"<b>{(byStreak ? currentCoins : coinsAfter)}</b>", coinsAfter < 0 && !byStreak ? "#FF9C8A" : "#8FE3A6");

            _confirmBuyDialog.SetActive(true);
        }

        /// <summary>Muestra el menú contextual de un item (mover / guardar / vender).</summary>
        public void ShowRoomItemOptions(SafeZoneItem item)
        {
            if (_roomItemOptionsDialog == null) return;

            if (_roomItemNameLabel != null) _roomItemNameLabel.text = item.displayName;
            if (_sellButton != null)
                _sellButton.gameObject.SetActive(item.CanBeSold);

            bool usable = item.interaction != SafeZoneItemInteraction.None;
            if (_useItemButton != null)      _useItemButton.gameObject.SetActive(usable);
            if (_useItemButtonLabel != null) _useItemButtonLabel.text = item.interactionLabel;

            _roomItemOptionsDialog.SetActive(true);
        }

        /// <summary>Muestra el diálogo de confirmación de venta con el precio de reembolso.</summary>
        public void ShowSellConfirmDialog(SafeZoneItem item, int refundAmount)
        {
            if (_sellConfirmDialog == null) return;

            _roomItemOptionsDialog?.SetActive(false);

            if (_sellMessageLabel != null) _sellMessageLabel.text = $"¿Vender {item.displayName}?";
            if (_sellCoinsLabel   != null)
                _sellCoinsLabel.text = refundAmount > 0
                    ? $"Recibirás: {refundAmount} monedas"
                    : "Sin reembolso";

            _sellConfirmDialog.SetActive(true);
        }

        public void HideAllDialogs()
        {
            _confirmBuyDialog?.SetActive(false);
            _roomItemOptionsDialog?.SetActive(false);
            _sellConfirmDialog?.SetActive(false);
            HideInventoryItemPopup();
        }

        public void HideInventoryItemPopup()
        {
            _inventoryItemPopup?.SetActive(false);
            _popupBackdrop?.gameObject.SetActive(false);
            _selectedInventoryItem = null;
        }

        public void UpdateCoins(int amount)
        {
            if (_coinsLabel != null)
                _coinsLabel.text = amount.ToString();
        }

        /// <summary>Activa el telescopio del fondo (colección de estrellas completa) o lo bloquea.</summary>
        public void SetTelescopeInteractive(bool interactive)
        {
            if (_telescope != null) _telescope.SetInteractive(interactive);
        }

        private void _onTelescopeTapped()
        {
            if (_placementModeActive) return;
            OnTelescopeRequested?.Invoke();
        }

        public void ShowNotEnoughCoins()
        {
            if (_notEnoughCoinsPanel == null) return;
            StartCoroutine(_notEnoughCoinsFeedback());
        }

        /// <summary>
        /// Entra en modo de colocación: resalta los PlacementPoints válidos.
        /// Con <paramref name="revealValidPoint"/>, si ninguno válido se ve en pantalla,
        /// desliza la habitación hasta el primero (no se usa al arrastrar: el dedo manda).
        /// </summary>
        public void EnterPlacementMode(SafeZoneItem item, bool revealValidPoint = false)
        {
            if (item == null) return;
            ItemSize size        = item.size;
            _placementModeActive = true;
            _pendingSize         = size;

            // Bloquear el resto del inventario para evitar drags simultáneos
            _setInventoryContainerRaycasts(false);
            // y esconder la barra para dejar libres los puntos de la parte de abajo
            _updateInventoryVisibility();

            if (_placementPoints == null) return;
            foreach (var p in _placementPoints)
                if (p != null) p.SetPlacementMode(true, item);

            if (revealValidPoint)
                _revealFirstValidPoint(size);
        }

        /// <summary>Hay algún hueco libre donde cabe un objeto de ese tamaño.</summary>
        public bool HasFreeSlotFor(ItemSize size)
        {
            if (_placementPoints == null) return false;
            foreach (var p in _placementPoints)
                if (p != null && !p.IsOccupied && p.Accepts(size)) return true;
            return false;
        }

        /// <summary>Sale del modo de colocación.</summary>
        public void ExitPlacementMode()
        {
            _placementModeActive = false;

            _setInventoryContainerRaycasts(true);
            _updateInventoryVisibility();
            if (_room != null) _room.ClearDragPointer();

            if (_placementPoints == null) return;
            foreach (var p in _placementPoints)
                if (p != null) p.SetPlacementMode(false, null);
        }

        // ── Métodos privados ───────────────────────────────────────────

        private void _revealFirstValidPoint(ItemSize size)
        {
            if (_room == null || !_room.isActiveAndEnabled) return;

            PlacementPoint first = null;
            foreach (var p in _placementPoints)
            {
                if (p == null || p.IsOccupied || !p.Accepts(size)) continue;
                var rt = (RectTransform)p.transform;
                if (_room.IsVisible(rt)) return;
                if (first == null) first = p;
            }

            if (first != null)
                _room.Reveal((RectTransform)first.transform);
        }

        /// <summary>
        /// Barra y botón del inventario. Durante la colocación la barra no se desactiva (el objeto
        /// arrastrado salió de ella y vuelve al soltarlo): se hace invisible con su CanvasGroup.
        /// </summary>
        private void _updateInventoryVisibility()
        {
            bool hasItems = _unplacedCount > 0;
            if (!hasItems) _inventoryOpen = false;

            bool hasToggle = _inventoryToggleButton != null;
            bool roomShown = !_shopOpen;

            if (hasToggle)
                _inventoryToggleButton.gameObject.SetActive(roomShown && hasItems && !_placementModeActive);

            if (_inventoryToggleLabel != null)
                _inventoryToggleLabel.text = _inventoryOpen ? "Cerrar" : $"Objetos\n{_unplacedCount}";

            if (_inventoryBar == null) return;
            _inventoryBar.SetActive(roomShown && hasItems && (_inventoryOpen || !hasToggle));

            var cg = _inventoryBar.GetComponent<CanvasGroup>();
            if (cg == null) cg = _inventoryBar.AddComponent<CanvasGroup>();
            cg.alpha          = _placementModeActive ? 0f : 1f;
            cg.blocksRaycasts = !_placementModeActive;
        }

        private void _onInventoryToggleClicked()
        {
            HideInventoryItemPopup();
            _inventoryOpen = !_inventoryOpen;
            _updateInventoryVisibility();
        }

        private void _setInventoryContainerRaycasts(bool enabled)
        {
            if (_inventoryContainer == null) return;
            var cg = _inventoryContainer.GetComponent<CanvasGroup>();
            if (cg == null) cg = _inventoryContainer.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = enabled;
        }

        private void _showInventoryItemPopup(SafeZoneItem item, RectTransform anchor)
        {
            if (_inventoryItemPopup == null) return;

            _selectedInventoryItem = item;

            if (_popupNameLabel  != null) _popupNameLabel.text = item.displayName;
            if (_popupSellButton != null) _popupSellButton.gameObject.SetActive(item.CanBeSold);

            // El backdrop (cierra al pulsar fuera) va justo debajo del popup
            if (_popupBackdrop != null)
            {
                var backdrop = _popupBackdrop.transform;
                var popup    = _inventoryItemPopup.transform;
                if (backdrop.parent == popup.parent && backdrop.GetSiblingIndex() > popup.GetSiblingIndex())
                    backdrop.SetSiblingIndex(popup.GetSiblingIndex());
                _popupBackdrop.gameObject.SetActive(true);
            }

            _inventoryItemPopup.SetActive(true);
        }

        private void _onPopupPlaceClicked()
        {
            var item = _selectedInventoryItem;
            HideInventoryItemPopup();
            OnPlaceRequested?.Invoke(item);
        }

        private void _onPopupSellClicked()
        {
            var item = _selectedInventoryItem;
            HideInventoryItemPopup();
            OnSellInventoryRequested?.Invoke(item);
        }

        private void _onShopDecorationTabClicked()
        {
            _activeShopFilter = false;
            _filterShopItems();
            _refreshTabs();
        }

        private void _onShopAccessoryTabClicked()
        {
            _activeShopFilter = true;
            _filterShopItems();
            _refreshTabs();
        }

        /// <summary>
        /// Los accesorios de la mascota aún no se venden: no aparecen en ninguna pestaña y la de
        /// Accesorios solo muestra "PRÓXIMAMENTE".
        /// </summary>
        private void _filterShopItems()
        {
            bool accessoriesTab = _activeShopFilter == true;
            foreach (var (go, category) in _shopItems)
            {
                if (go == null) continue;
                go.SetActive(!accessoriesTab && category != ItemCategory.MascotAccessory);
            }
            _shopComingSoonLabel?.SetActive(accessoriesTab);

            if (_shopContainer is RectTransform rt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        private void _onRoomTabClicked()
        {
            _shopOpen = false;
            _shopPanel?.SetActive(false);
            _roomPanel?.SetActive(true);
            _updateInventoryVisibility();
            HideAllDialogs();
            _refreshTabs();
        }

        private void _onShopTabClicked()
        {
            _shopOpen = true;
            _roomPanel?.SetActive(false);
            _shopPanel?.SetActive(true);
            _updateInventoryVisibility();
            HideInventoryItemPopup();
            _refreshTabs();
        }

        /// <summary>
        /// Pinta la pestaña elegida de cada par. El color "Selected" del Button se pierde en cuanto se
        /// toca otra cosa (el EventSystem cambia la selección), así que el estado va en el color Normal
        /// y Selected de cada botón. Sin filtro (null) se ve Decoración: es lo que se muestra.
        /// </summary>
        /// <summary>Fila "etiqueta ......... cifra" en un solo texto (dos alineaciones en la misma línea).</summary>
        private static string _moneyRow(string label, string value, string valueColorHex)
        {
            string shown = valueColorHex == null ? value : $"<color={valueColorHex}>{value}</color>";
            return $"<align=left><color=#FFFFFFB3>{label}</color><line-height=0>\n<align=right>{shown}<line-height=100%>";
        }

        private void _refreshTabs()
        {
            _setTabSelected(_shopTabButton, _shopOpen);
            _setTabSelected(_roomTabButton, !_shopOpen);

            bool accessories = _activeShopFilter == true;
            _setTabSelected(_shopTabDecorationButton, !accessories);
            _setTabSelected(_shopTabAccessoryButton,  accessories);
        }

        private void _setTabSelected(Button tab, bool selected)
        {
            if (tab == null) return;
            var colors   = tab.colors;
            Color color  = selected ? _tabSelectedColor : _tabUnselectedColor;
            colors.normalColor   = color;
            colors.selectedColor = color;
            tab.colors = colors;
        }

        private void _onPlacementPointTapped(int index)
        {
            if (_placementModeActive)
            {
                // Solo proceder si el punto es válido para el tipo pendiente
                var point = _getPoint(index);
                if (point != null && !point.IsOccupied && point.Accepts(_pendingSize))
                    OnPlacementConfirmed?.Invoke(index);
                else
                    OnPlacementCancelled?.Invoke();
            }
            else
            {
                // Ver si hay un item colocado para gestionar
                var point = _getPoint(index);
                if (point != null && point.IsOccupied)
                    OnRoomItemTapped?.Invoke(index);
            }
        }

        private void _onDropReceivedFromPoint(int index, string itemId)
        {
            OnDropReceived?.Invoke(index, itemId);
        }

        private void _subscribeToPlacementPoints()
        {
            if (_placementPoints == null) return;
            foreach (var p in _placementPoints)
            {
                if (p == null) continue;
                p.OnTapped       += _onPlacementPointTapped;
                p.OnDropReceived += _onDropReceivedFromPoint;
            }
        }

        private void _unsubscribeFromPlacementPoints()
        {
            if (_placementPoints == null) return;
            foreach (var p in _placementPoints)
            {
                if (p == null) continue;
                p.OnTapped       -= _onPlacementPointTapped;
                p.OnDropReceived -= _onDropReceivedFromPoint;
            }
        }

        private PlacementPoint _getPoint(int index)
        {
            if (_placementPoints == null || index < 0 || index >= _placementPoints.Length)
                return null;
            return _placementPoints[index];
        }

        private static SafeZoneItem _findItem(string itemId, SafeZoneItem[] all)
        {
            if (all == null) return null;
            foreach (var item in all)
                if (item != null && item.itemId == itemId) return item;
            return null;
        }

        private static void _clearContainer(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i);
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private IEnumerator _notEnoughCoinsFeedback()
        {
            _notEnoughCoinsPanel.SetActive(true);
            yield return new WaitForSeconds(2f);
            _notEnoughCoinsPanel.SetActive(false);
        }
    }
}
