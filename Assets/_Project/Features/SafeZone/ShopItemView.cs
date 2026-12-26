using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Localization;

namespace Lutra.Features.SafeZone
{
    /// <summary>
    /// Tarjeta de un item en la tienda de la Zona Segura.
    /// </summary>
    public class ShopItemView : MonoBehaviour
    {
        [SerializeField] private Image           _previewImage;
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField] private TextMeshProUGUI _priceLabel;
        [SerializeField] private Button          _buyButton;

        /// <param name="locked">Objeto de racha aún no alcanzada: se ve, pero el botón no se puede pulsar.</param>
        public void Setup(SafeZoneItem item, Action<SafeZoneItem> onBuy, bool locked = false)
        {
            if (_nameLabel != null)
                _nameLabel.text = item.Name;

            if (_priceLabel != null)
            {
                _priceLabel.text = item.requiredStreakDays > 0
                    ? Loc.T("safezone.streak_price", ("n", item.requiredStreakDays))
                    : Loc.Plural("units.coins", item.coinCost);
            }

            if (_previewImage != null && item.previewSprite != null)
            {
                _previewImage.sprite         = item.previewSprite;
                _previewImage.preserveAspect = true;
            }

            if (_buyButton != null)
            {
                _buyButton.onClick.RemoveAllListeners();
                SafeZoneItem captured = item;
                _buyButton.onClick.AddListener(() => onBuy?.Invoke(captured));
                _buyButton.interactable = !locked;

                var buyLabel = _buyButton.GetComponentInChildren<TextMeshProUGUI>();
                if (buyLabel != null)
                    buyLabel.text = Loc.T(locked ? "safezone.locked" : "safezone.buy");
            }
        }

        private void OnDestroy()
        {
            _buyButton?.onClick.RemoveAllListeners();
        }
    }
}
