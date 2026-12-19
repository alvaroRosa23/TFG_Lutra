using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Audio;
using Lutra.Core.Data.Models;
using Lutra.Core.Data.Persistence;
using Lutra.Core.Data.ScriptableObjects;
using Lutra.Core.Events;
using Lutra.Core.Systems;
using Lutra.Features.StarCollection;
using Lutra.UI.Components;

namespace Lutra.Features.SafeZone
{
    /// <summary>
    /// Controlador de la Zona Segura.
    /// Gestiona inventario, compras con confirmación, colocación en la habitación
    /// y venta de ítems a un 50% de su precio original.
    /// Las colocaciones se sincronizan con Firestore para restaurarlas en otro dispositivo.
    /// También abre el libro de colección de estrellas (objeto fijo de la habitación) y el cielo
    /// del telescopio (ítem con interacción StarSky).
    /// </summary>
    public class SafeZoneController : MonoBehaviour
    {
        [SerializeField] private SafeZoneView   _view;
        [SerializeField] private SafeZoneItem[] _allItems;

        [Header("Estrellas (StarFisher)")]
        [SerializeField] private StarCatalog                  _starCatalog;
        [SerializeField] private StarCollectionBookController _starBook;
        [SerializeField] private StarSkyView                  _starSky;

        // ── Servicios (lazy) ───────────────────────────────────────────

        private DataRepository _dataRepository;
        private StreakManager  _streakManager;

        private DataRepository   Repo      => _dataRepository  ??= ServiceLocator.Get<DataRepository>();
        private StreakManager    Streak    => _streakManager    ??= ServiceLocator.Get<StreakManager>();

        // ── Estado ─────────────────────────────────────────────────────

        private List<InventoryItem> _inventory    = new();
        private UserProfile         _cachedProfile;
        private int                 _cachedStreak;   // racha actual: bloquea en la tienda los objetos de racha no alcanzada
        private SafeZoneItem        _pendingBuy;
        private SafeZoneItem        _pendingPlace;
        private SafeZoneItem        _pendingSell;
        private SafeZoneItem        _pendingRemove;

        // ── Unity lifecycle ────────────────────────────────────────────

        private void Awake()
        {
            if (_view == null)
                _view = GetComponentInChildren<SafeZoneView>();
        }

        private void OnEnable()  => _subscribeToView();
        private void OnDisable() => _unsubscribeFromView();

        // ── API pública ────────────────────────────────────────────────

        public async Task OpenSafeZone()
        {
            _view?.ResetRoom();

            try
            {
                _cachedProfile = await Repo.GetUserProfile();
                if (_cachedProfile == null)
                {
                    Debug.LogWarning("[SafeZoneController] OpenSafeZone: sin perfil de usuario.");
                    return;
                }

                await _loadInventory();
                await _unlockDefaultItems();
                await _unlockStreakItems();
                if (await _grantStarCollectionReward())
                    await _loadInventory();
                await _refreshTelescope();

                _refreshView();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SafeZoneController] OpenSafeZone: {ex.Message}\n{ex.StackTrace}");
                ToastNotification.ShowError("Algo fue mal, inténtalo de nuevo");
            }
        }

        // ── Handlers de vista ──────────────────────────────────────────

        private void _onBuyRequested(SafeZoneItem item)
        {
            if (item == null || _cachedProfile == null) return;
            _pendingBuy = item;
            int coinsAfter = _cachedProfile.Coins - item.coinCost;
            _view?.ShowConfirmBuyDialog(item, _cachedProfile.Coins, coinsAfter);
        }

        private void _onBuyConfirmed()
            => _ = _safeBuyConfirmed();

        private async Task _safeBuyConfirmed()
        {
            if (_pendingBuy == null) return;
            var item = _pendingBuy;
            _pendingBuy = null;
            AudioManager.SuppressClickSound(); // suena la compra (o el error)

            try
            {
                _view?.HideAllDialogs();

                // Desbloqueo por racha (gratis)
                if (item.requiredStreakDays > 0)
                {
                    int streak = await Streak.GetCurrentStreak();
                    if (streak < item.requiredStreakDays)
                    {
                        ToastNotification.ShowError(
                            $"Necesitas {item.requiredStreakDays} días de racha");
                        return;
                    }
                    await _addToInventory(item.itemId);
                }
                else
                {
                    bool ok = await Repo.SpendCoins(item.coinCost);
                    if (!ok)
                    {
                        AudioManager.Play(SoundId.UiError);
                        _view?.ShowNotEnoughCoins();
                        return;
                    }
                    await _addToInventory(item.itemId);

                    _cachedProfile = await Repo.GetUserProfile();
                    EventBus.EmitCoinsChanged(_cachedProfile?.Coins ?? 0);
                }

                AudioManager.Play(SoundId.ShopBuy);
                await _loadInventory();
                _refreshView();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SafeZoneController] _safeBuyConfirmed: {ex.Message}");
                ToastNotification.ShowError("Algo fue mal, inténtalo de nuevo");
            }
        }

        private void _onBuyCancelled()
        {
            _pendingBuy = null;
            _view?.HideAllDialogs();
        }

        private void _onPlaceRequested(SafeZoneItem item)
        {
            if (_view != null && !_view.HasFreeSlotFor(item.size))
            {
                _view.HideInventoryItemPopup();
                ToastNotification.ShowError(item.size == ItemSize.Wall
                    ? "No queda pared libre: guarda un cuadro para hacer sitio"
                    : $"No queda ningún hueco libre donde quepa ({item.size.ToDisplayName().ToLowerInvariant()})");
                return;
            }

            _pendingPlace = item;
            _view?.EnterPlacementMode(item, revealValidPoint: true);
        }

        private void _onPlacementConfirmed(int pointIndex)
            => _ = _safePlacementConfirmed(pointIndex);

        private async Task _safePlacementConfirmed(int pointIndex)
        {
            if (_pendingPlace == null || _cachedProfile == null) return;
            var item = _pendingPlace;
            _pendingPlace = null;
            AudioManager.SuppressClickSound(); // suena la colocación

            try
            {
                _view?.ExitPlacementMode();

                // Liberar el punto si ya tenía otro item del mismo tipo
                var existing = _inventory.Find(i =>
                    i.IsPlaced && i.PlacementIndex == pointIndex && i.UserId == _cachedProfile.Id);

                if (existing != null)
                    await _setPlacement(existing.ItemId, false, -1);

                await _setPlacement(item.itemId, true, pointIndex);
                AudioManager.Play(SoundId.ItemPlace);

                await _loadInventory();
                _refreshView();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SafeZoneController] _safePlacementConfirmed: {ex.Message}");
                ToastNotification.ShowError("Algo fue mal, inténtalo de nuevo");
            }
        }

        private void _onPlacementCancelled()
        {
            _pendingPlace = null;
            _view?.ExitPlacementMode();
        }

        private void _onSellInventoryRequested(SafeZoneItem item)
        {
            if (item == null) return;
            _pendingSell   = item;
            _pendingRemove = null;
            _view?.ShowSellConfirmDialog(item, item.coinCost / 2);
        }

        private void _onRoomItemTapped(int pointIndex)
        {
            var invItem = _inventory.Find(i =>
                i.IsPlaced && i.PlacementIndex == pointIndex);

            if (invItem == null) return;

            var def = _findItem(invItem.ItemId);
            if (def == null) return;

            _pendingSell   = def;
            _pendingRemove = def;
            _view?.ShowRoomItemOptions(def);
        }

        private void _onSellPreviewRequested()
        {
            if (_pendingSell == null) return;
            int refund = _pendingSell.coinCost / 2;
            _view?.ShowSellConfirmDialog(_pendingSell, refund);
        }

        private void _onRemoveConfirmed()
            => _ = _safeRemoveConfirmed();

        private async Task _safeRemoveConfirmed()
        {
            if (_pendingRemove == null || _cachedProfile == null) return;
            var item = _pendingRemove;
            _pendingRemove = null;
            _pendingSell   = null;
            AudioManager.SuppressClickSound(); // suena el guardado

            try
            {
                _view?.HideAllDialogs();
                await _setPlacement(item.itemId, false, -1);
                AudioManager.Play(SoundId.ItemStore);
                await _loadInventory();
                _refreshView();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SafeZoneController] _safeRemoveConfirmed: {ex.Message}");
                ToastNotification.ShowError("Algo fue mal, inténtalo de nuevo");
            }
        }

        private void _onSellConfirmed()
            => _ = _safeSellConfirmed();

        private async Task _safeSellConfirmed()
        {
            if (_pendingSell == null || _cachedProfile == null) return;
            var item = _pendingSell;
            _pendingSell   = null;
            _pendingRemove = null;

            if (item.isRewardOnly) return; // las recompensas no se venden
            AudioManager.SuppressClickSound(); // suena la venta

            try
            {
                _view?.HideAllDialogs();
                int refund = item.coinCost / 2;

                // Si el ítem está colocado en la habitación, descolocarlo primero
                var invItem = _inventory.Find(i => i.ItemId == item.itemId);
                if (invItem != null && invItem.IsPlaced)
                    await _setPlacement(item.itemId, false, -1);

                await Repo.RemoveItem(_cachedProfile.Id, item.itemId);
                if (refund > 0)
                    await Repo.AddCoins(refund);
                AudioManager.Play(SoundId.ItemSell);

                _cachedProfile = await Repo.GetUserProfile();
                EventBus.EmitCoinsChanged(_cachedProfile?.Coins ?? 0);

                await _loadInventory();
                _refreshView();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SafeZoneController] _safeSellConfirmed: {ex.Message}");
                ToastNotification.ShowError("Algo fue mal, inténtalo de nuevo");
            }
        }

        private void _onSellCancelled()
        {
            _pendingSell   = null;
            _pendingRemove = null;
            _view?.HideAllDialogs();
        }

        private void _onDropReceived(int pointIndex, string itemId)
            => _ = _safePlacementFromDrop(pointIndex, itemId);

        private async Task _safePlacementFromDrop(int pointIndex, string itemId)
        {
            if (_cachedProfile == null) return;

            try
            {
                _view?.ExitPlacementMode();

                var existing = _inventory.Find(i =>
                    i.IsPlaced && i.PlacementIndex == pointIndex);

                if (existing != null)
                    await _setPlacement(existing.ItemId, false, -1);

                await _setPlacement(itemId, true, pointIndex);
                AudioManager.Play(SoundId.ItemPlace);

                await _loadInventory();
                _refreshView();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SafeZoneController] _safePlacementFromDrop: {ex.Message}");
                ToastNotification.ShowError("Algo fue mal, inténtalo de nuevo");
            }
        }

        // ── Estrellas: libro y telescopio ──────────────────────────────

        private void _onStarBookRequested()
        {
            if (_starBook == null)
            {
                Debug.LogWarning("[SafeZoneController] _starBook no asignado en Inspector.");
                return;
            }
            _view?.HideAllDialogs();
            _starBook.Open();
        }

        private void _onUseItemRequested()
        {
            var item = _pendingRemove;
            _pendingRemove = null;
            _pendingSell   = null;
            _view?.HideAllDialogs();

            if (item != null && item.interaction == SafeZoneItemInteraction.StarSky)
                _ = _safeOpenStarSky();
        }

        /// <summary>El telescopio del fondo solo se puede usar con la colección completa.</summary>
        private async Task _refreshTelescope()
        {
            bool complete = false;
            if (_starCatalog != null)
            {
                var collection = new StarCollectionStore(_starCatalog);
                await collection.LoadAsync();
                complete = collection.IsComplete;
            }
            _view?.SetTelescopeInteractive(complete);
        }

        private void _onTelescopeRequested()
        {
            _view?.HideAllDialogs();
            _ = _safeOpenStarSky();
        }

        private async Task _safeOpenStarSky()
        {
            try
            {
                if (_starSky == null || _starCatalog == null)
                {
                    Debug.LogWarning("[SafeZoneController] Falta asignar _starSky o _starCatalog.");
                    return;
                }

                var collection = new StarCollectionStore(_starCatalog);
                await collection.LoadAsync();

                var discovered = new List<StarDefinition>();
                if (_starCatalog.stars != null)
                    foreach (var star in _starCatalog.stars)
                        if (star != null && collection.IsDiscovered(star.starId)) discovered.Add(star);

                _starSky.Open(discovered, _starCatalog, constellation: collection.IsComplete);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SafeZoneController] _safeOpenStarSky: {ex.Message}");
                ToastNotification.ShowError("Algo fue mal, inténtalo de nuevo");
            }
        }

        /// <summary>
        /// Red de seguridad: si la colección está completa pero el telescopio no está en el
        /// inventario (p. ej. falló el guardado al pescar), se entrega ahora.
        /// </summary>
        private async Task<bool> _grantStarCollectionReward()
        {
            if (_starCatalog == null) return false;
            try
            {
                var collection = new StarCollectionStore(_starCatalog);
                await collection.LoadAsync();
                bool granted = await collection.GrantRewardIfCompleteAsync();
                if (granted) ToastNotification.ShowSuccess("¡Has registrado todas las estrellas! Ya puedes usar el telescopio");
                return granted;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SafeZoneController] _grantStarCollectionReward: {ex.Message}");
                return false;
            }
        }

        // ── Helpers ────────────────────────────────────────────────────

        /// <summary>Guarda la colocación (DataRepository la sube sola a Firestore).</summary>
        private async Task _setPlacement(string itemId, bool isPlaced, int placementIndex)
        {
            if (_cachedProfile == null) return;
            await Repo.SetItemPlacement(_cachedProfile.Id, itemId, isPlaced, placementIndex);
        }

        private async Task _loadInventory()
        {
            if (_cachedProfile == null) return;
            _inventory = await Repo.GetInventoryItems(_cachedProfile.Id);
        }

        private void _refreshView()
        {
            if (_cachedProfile == null) return;

            var ownedIds = _inventory.ConvertAll(i => i.ItemId);
            _view?.RefreshRoom(_inventory, _allItems);
            _view?.RefreshInventoryBar(_inventory, _allItems);
            _view?.RefreshShop(_allItems, ownedIds, _cachedProfile.Coins, _cachedStreak);
            _view?.UpdateCoins(_cachedProfile.Coins);
        }

        private async Task _addToInventory(string itemId)
        {
            if (_cachedProfile == null) return;
            await Repo.UnlockItem(_cachedProfile.Id, itemId);
        }

        private async Task _unlockDefaultItems()
        {
            if (_allItems == null || _cachedProfile == null) return;
            var ownedIds = await Repo.GetUnlockedItemIds(_cachedProfile.Id);

            foreach (var item in _allItems)
            {
                if (item == null || !item.isUnlockedByDefault) continue;
                if (ownedIds.Contains(item.itemId)) continue;

                await Repo.UnlockItem(_cachedProfile.Id, item.itemId);
            }
        }

        private async Task _unlockStreakItems()
        {
            if (_allItems == null || _cachedProfile == null) return;
            int streak   = await Streak.GetCurrentStreak();
            _cachedStreak = streak;
            var ownedIds = await Repo.GetUnlockedItemIds(_cachedProfile.Id);

            foreach (var item in _allItems)
            {
                if (item == null || item.requiredStreakDays <= 0) continue;
                if (ownedIds.Contains(item.itemId)) continue;
                if (streak < item.requiredStreakDays) continue;

                await Repo.UnlockItem(_cachedProfile.Id, item.itemId);
                EventBus.EmitRewardEarned(item.itemId, RewardType.RoomDecoration);
            }
        }

        private SafeZoneItem _findItem(string itemId)
        {
            if (_allItems == null) return null;
            foreach (var item in _allItems)
                if (item != null && item.itemId == itemId) return item;
            return null;
        }

        // ── Suscripciones ──────────────────────────────────────────────

        private void _subscribeToView()
        {
            if (_view == null) return;
            _view.OnBuyRequested             += _onBuyRequested;
            _view.OnBuyConfirmed             += _onBuyConfirmed;
            _view.OnBuyCancelled             += _onBuyCancelled;
            _view.OnPlaceRequested           += _onPlaceRequested;
            _view.OnPlacementConfirmed       += _onPlacementConfirmed;
            _view.OnPlacementCancelled       += _onPlacementCancelled;
            _view.OnSellInventoryRequested   += _onSellInventoryRequested;
            _view.OnRoomItemTapped           += _onRoomItemTapped;
            _view.OnRemoveConfirmed          += _onRemoveConfirmed;
            _view.OnSellPreviewRequested     += _onSellPreviewRequested;
            _view.OnSellConfirmed            += _onSellConfirmed;
            _view.OnSellCancelled            += _onSellCancelled;
            _view.OnDropReceived             += _onDropReceived;
            _view.OnStarBookRequested        += _onStarBookRequested;
            _view.OnUseItemRequested         += _onUseItemRequested;
            _view.OnTelescopeRequested       += _onTelescopeRequested;
        }

        private void _unsubscribeFromView()
        {
            if (_view == null) return;
            _view.OnBuyRequested             -= _onBuyRequested;
            _view.OnBuyConfirmed             -= _onBuyConfirmed;
            _view.OnBuyCancelled             -= _onBuyCancelled;
            _view.OnPlaceRequested           -= _onPlaceRequested;
            _view.OnPlacementConfirmed       -= _onPlacementConfirmed;
            _view.OnPlacementCancelled       -= _onPlacementCancelled;
            _view.OnSellInventoryRequested   -= _onSellInventoryRequested;
            _view.OnRoomItemTapped           -= _onRoomItemTapped;
            _view.OnRemoveConfirmed          -= _onRemoveConfirmed;
            _view.OnSellPreviewRequested     -= _onSellPreviewRequested;
            _view.OnSellConfirmed            -= _onSellConfirmed;
            _view.OnSellCancelled            -= _onSellCancelled;
            _view.OnDropReceived             -= _onDropReceived;
            _view.OnStarBookRequested        -= _onStarBookRequested;
            _view.OnUseItemRequested         -= _onUseItemRequested;
            _view.OnTelescopeRequested       -= _onTelescopeRequested;
        }
    }
}
