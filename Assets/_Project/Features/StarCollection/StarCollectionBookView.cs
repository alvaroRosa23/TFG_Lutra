using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Data.Models;

namespace Lutra.Features.StarCollection
{
    /// <summary>Estrellas de una rareza en el libro, con su contador.</summary>
    public struct StarBookSection
    {
        public StarRarity              Rarity;
        public Color                   Color;
        public int                     Discovered;
        public int                     Total;
        public List<StarBookEntryData> Entries;
        /// <summary>Opcional: título en lugar del nombre de la rareza (sección de la estrella de racha).</summary>
        public string                  Title;
        /// <summary>Opcional: texto tras el título en lugar del contador.</summary>
        public string                  Hint;
    }

    /// <summary>
    /// Vista del libro de colección de estrellas: secciones por rareza (o lista con filtro),
    /// contador de descubiertas y ficha de detalle (nombre, peso, edad, rareza, descripción, frase
    /// y veces pescada). Se usa dentro de StarFisher y en SafeZone. Sin lógica de negocio.
    /// Si el controlador tiene <c>DetailOverride</c> (StarFisher), la ficha es la de captura.
    /// </summary>
    public class StarCollectionBookView : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject      _root;
        [SerializeField] private Button          _closeButton;
        [SerializeField] private TextMeshProUGUI _counterLabel;

        [Header("Filtros (Todas + una por rareza, de Común a Legendaria)")]
        [SerializeField] private Button   _filterAllButton;
        [SerializeField] private Button[] _filterRarityButtons = new Button[StarRarityExtensions.Count];
        [SerializeField] private Color    _filterSelectedColor   = Color.white;
        [SerializeField] private Color    _filterUnselectedColor = new Color(1f, 1f, 1f, 0.45f);

        [Header("Lista")]
        [SerializeField] private Transform         _listContainer;
        [SerializeField] private StarBookEntryView _entryPrefab;
        [SerializeField] private GameObject        _emptyLabel;
        [Tooltip("Opcional: plantilla INACTIVA de una sección (fuera de _listContainer): TMP 'Header' + hijo 'Grid' para las casillas. Sin ella, lista plana")]
        [SerializeField] private RectTransform     _sectionTemplate;

        [Header("Ficha")]
        [SerializeField] private GameObject      _detailPanel;
        [SerializeField] private Image           _detailImage;
        [SerializeField] private TextMeshProUGUI _detailName;
        [SerializeField] private TextMeshProUGUI _detailRarity;
        [SerializeField] private TextMeshProUGUI _detailWeight;
        [SerializeField] private TextMeshProUGUI _detailAge;
        [SerializeField] private TextMeshProUGUI _detailDescription;
        [SerializeField] private TextMeshProUGUI _detailPhrase;
        [SerializeField] private TextMeshProUGUI _detailTimesCaught;
        [SerializeField] private Button          _detailCloseButton;

        public event Action              OnCloseRequested;
        /// <summary>null = todas las rarezas.</summary>
        public event Action<StarRarity?> OnFilterSelected;
        public event Action<StarBookEntryData> OnEntrySelected;

        private void Awake()
        {
            if (_root == null) _root = gameObject;

            if (_closeButton != null)       _closeButton.onClick.AddListener(() => OnCloseRequested?.Invoke());
            if (_detailCloseButton != null) _detailCloseButton.onClick.AddListener(HideDetail);
            if (_filterAllButton != null)   _filterAllButton.onClick.AddListener(() => OnFilterSelected?.Invoke(null));

            for (int i = 0; i < _filterRarityButtons.Length; i++)
            {
                var rarity = (StarRarity)i;
                if (_filterRarityButtons[i] != null)
                    _filterRarityButtons[i].onClick.AddListener(() => OnFilterSelected?.Invoke(rarity));
            }
        }

        private void OnDestroy()
        {
            OnCloseRequested = null;
            OnFilterSelected = null;
            OnEntrySelected  = null;
        }

        // ── API pública ────────────────────────────────────────────────

        public void Show(bool show)
        {
            if (!show) HideDetail();
            _root.SetActive(show);
        }

        public void SetCounter(int discovered, int total)
        {
            if (_counterLabel != null) _counterLabel.text = $"{discovered}/{total} descubiertas";
        }

        public void SetFilter(StarRarity? filter)
        {
            _tintFilter(_filterAllButton, filter == null);
            for (int i = 0; i < _filterRarityButtons.Length; i++)
                _tintFilter(_filterRarityButtons[i], filter.HasValue && (int)filter.Value == i);
        }

        public void ShowEntries(List<StarBookEntryData> entries, int streakDays)
        {
            _clearContainer(_listContainer);

            if (_emptyLabel != null) _emptyLabel.SetActive(entries.Count == 0);
            if (_listContainer == null || _entryPrefab == null) return;

            foreach (var entry in entries)
            {
                var view = Instantiate(_entryPrefab, _listContainer, false);
                view.Setup(entry, streakDays, data => OnEntrySelected?.Invoke(data));
            }

            if (_listContainer is RectTransform rt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                if (rt.parent is RectTransform parentRt)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
            }
        }

        /// <summary>Una sección por rareza (título con su contador y casillas). Sin plantilla, lista plana.</summary>
        public void ShowSections(List<StarBookSection> sections, int streakDays)
        {
            if (_sectionTemplate == null)
            {
                var flat = new List<StarBookEntryData>();
                foreach (var section in sections) flat.AddRange(section.Entries);
                ShowEntries(flat, streakDays);
                return;
            }

            _clearContainer(_listContainer);
            if (_emptyLabel != null) _emptyLabel.SetActive(sections.Count == 0);
            if (_listContainer == null || _entryPrefab == null) return;

            foreach (var section in sections)
            {
                var sectionRt = Instantiate(_sectionTemplate, _listContainer, false);
                sectionRt.gameObject.SetActive(true);
                sectionRt.name = $"Section_{section.Rarity}";

                var header = sectionRt.Find("Header")?.GetComponent<TextMeshProUGUI>();
                if (header != null)
                {
                    // Texto claro = página oscura: el color de la rareza se aclara en vez de oscurecerse
                    bool darkPage = header.color.grayscale > 0.5f;
                    string hex    = ColorUtility.ToHtmlStringRGB(_readable(section.Color, darkPage));
                    string title  = string.IsNullOrEmpty(section.Title) ? section.Rarity.ToDisplayName() : section.Title;
                    string detail = section.Hint ?? $"{section.Discovered}/{section.Total}";
                    header.text = $"<color=#{hex}><b><cspace=0.1em>{title.ToUpperInvariant()}</cspace></b></color>" +
                                  $"<space=0.8em><size=85%>{detail}</size>";
                }

                var grid = sectionRt.Find("Grid") ?? sectionRt;
                foreach (var entry in section.Entries)
                {
                    var view = Instantiate(_entryPrefab, grid, false);
                    view.gameObject.SetActive(true);
                    view.Setup(entry, streakDays, data => OnEntrySelected?.Invoke(data));
                }

                if (grid is RectTransform gridRt) LayoutRebuilder.ForceRebuildLayoutImmediate(gridRt);
                LayoutRebuilder.ForceRebuildLayoutImmediate(sectionRt);
            }

            if (_listContainer is RectTransform rt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                if (rt.parent is RectTransform parentRt)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
            }
        }

        public void ShowDetail(StarBookEntryData data)
        {
            if (_detailPanel == null) return;

            var star = data.Star;
            if (_detailImage != null)
            {
                _detailImage.sprite = StarSpriteFactory.Or(star.sprite);
                _detailImage.color  = star.sprite != null ? Color.white : star.tint;
                _detailImage.preserveAspect = true;
            }

            _setText(_detailName, star.displayName);
            if (_detailRarity != null)
            {
                _detailRarity.text  = star.rarity.ToDisplayName();
                _detailRarity.color = data.RarityColor;
            }
            _setText(_detailWeight,      $"Peso: {star.weight}");
            _setText(_detailAge,         $"Edad: {star.age}");
            _setText(_detailDescription, star.description);
            _setText(_detailPhrase,      string.IsNullOrEmpty(star.phrase) ? string.Empty : $"“{star.phrase}”");
            _setText(_detailTimesCaught, data.TimesCaught == 1 ? "Pescada 1 vez" : $"Pescada {data.TimesCaught} veces");

            _detailPanel.SetActive(true);
        }

        public void HideDetail()
        {
            if (_detailPanel != null) _detailPanel.SetActive(false);
        }

        // ── Helpers privados ───────────────────────────────────────────

        private void _tintFilter(Button button, bool selected)
        {
            if (button != null && button.targetGraphic != null)
                button.targetGraphic.color = selected ? _filterSelectedColor : _filterUnselectedColor;
        }

        /// <summary>El color de la rareza ajustado para leerse sobre la página (clara u oscura).</summary>
        private static Color _readable(Color color, bool darkPage)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            if (darkPage) return Color.HSVToRGB(h, Mathf.Min(s, 0.75f), Mathf.Max(v, 0.85f));
            if (s < 0.15f) return new Color(0.25f, 0.27f, 0.3f);
            return Color.HSVToRGB(h, Mathf.Max(s, 0.6f), Mathf.Min(v, 0.6f));
        }

        private static void _setText(TextMeshProUGUI label, string text)
        {
            if (label != null) label.text = text ?? string.Empty;
        }

        private void _clearContainer(Transform container)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i);
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
    }
}
