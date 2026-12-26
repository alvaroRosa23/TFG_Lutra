using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Data.Models;
using Lutra.Core.Data.ScriptableObjects;
using Lutra.Core.Localization;

namespace Lutra.Features.StarCollection
{
    /// <summary>Datos de una fila del libro de colección.</summary>
    public struct StarBookEntryData
    {
        public StarDefinition Star;
        public bool           Discovered;
        public int            TimesCaught;
        public Color          RarityColor;
    }

    /// <summary>
    /// Casilla del libro de colección. Descubierta: imagen de la estrella (la misma que la ficha de
    /// captura), nombre y franja del color de su rareza. Sin descubrir: el candado
    /// (<c>_lockedSprite</c>) y "Sin descubrir"; no se puede abrir.
    /// Todos los campos son opcionales (sirve tanto para filas como para casillas).
    /// </summary>
    public class StarBookEntryView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Image           _icon;
        [SerializeField] private Image           _rarityStripe;
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField] private TextMeshProUGUI _subtitleLabel;
        [SerializeField] private TextMeshProUGUI _countLabel;

        [SerializeField] private Color _undiscoveredIconColor = new Color(0.08f, 0.08f, 0.15f, 0.9f);

        [Tooltip("Candado de las no descubiertas (Sprites/Minigames/bloqueado). Sin él se usa la silueta oscura")]
        [SerializeField] private Sprite _lockedSprite;
        [Tooltip("Opcional: se atenúa la casilla de las no descubiertas")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField, Range(0f, 1f)] private float _undiscoveredAlpha = 0.75f;

        private StarBookEntryData _data;
        private Action<StarBookEntryData> _onClicked;

        public void Setup(StarBookEntryData data, int streakDays, Action<StarBookEntryData> onClicked)
        {
            _data      = data;
            _onClicked = onClicked;

            var star = data.Star;
            if (_icon != null)
            {
                if (data.Discovered)
                {
                    _icon.sprite = StarSpriteFactory.Or(star.sprite);
                    _icon.color  = star.sprite != null ? Color.white : star.tint;
                }
                else if (_lockedSprite != null)
                {
                    _icon.sprite = _lockedSprite;
                    _icon.color  = Color.white;
                }
                else
                {
                    _icon.sprite = StarSpriteFactory.Or(star.sprite);
                    _icon.color  = _undiscoveredIconColor;
                }
                _icon.preserveAspect = true;
            }

            if (_rarityStripe != null) _rarityStripe.color = data.Discovered ? data.RarityColor : _undiscoveredIconColor;
            if (_nameLabel != null)    _nameLabel.text = data.Discovered ? star.Name : Loc.T("stars.undiscovered");

            if (_subtitleLabel != null)
            {
                _subtitleLabel.text = data.Discovered
                    ? star.rarity.ToDisplayName()
                    : star.isStreakSpecial ? Loc.T("stars.streak_unlock", ("n", streakDays)) : string.Empty;
            }

            if (_countLabel != null) _countLabel.text = data.Discovered ? $"x{data.TimesCaught}" : string.Empty;
            if (_group != null) _group.alpha = data.Discovered ? 1f : _undiscoveredAlpha;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.dragging) return; // estaba desplazando la lista
            if (_data.Discovered) _onClicked?.Invoke(_data);
        }
    }
}
