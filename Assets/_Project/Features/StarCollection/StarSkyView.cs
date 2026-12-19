using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lutra.Core.Data.ScriptableObjects;

namespace Lutra.Features.StarCollection
{
    /// <summary>
    /// Pantalla del telescopio (SafeZone): cielo a pantalla completa en el que las estrellas de la
    /// colección aparecen y desaparecen cada una a su ritmo, en posiciones aleatorias. Cada
    /// estrella repite: oculta → aparece → brilla (late) → se apaga → cambia de sitio.
    /// Solo se ven las estrellas descubiertas.
    ///
    /// Con la colección completa se ve en cambio la constelación Lutra (<see cref="LutraConstellation"/>):
    /// las estrellas aparecen una a una en su sitio, las líneas se van trazando y al final sale el
    /// título; después siguen latiendo suavemente. Alrededor titilan puntitos de fondo.
    /// </summary>
    public class StarSkyView : MonoBehaviour
    {
        [SerializeField] private GameObject      _root;
        [SerializeField] private RectTransform   _skyArea;
        [SerializeField] private Button          _closeButton;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [Tooltip("Opcional: texto bajo el título de la constelación")]
        [SerializeField] private TextMeshProUGUI _subtitleLabel;

        [Header("Constelación Lutra")]
        [SerializeField] private Color   _lineColor       = new Color(0.78f, 0.86f, 1f, 0.6f);
        [SerializeField] private float   _lineWidth       = 5f;
        [SerializeField] private float   _starInterval    = 0.07f;
        [SerializeField] private float   _starFadeSeconds = 0.5f;
        [SerializeField] private float   _lineInterval    = 0.11f;
        [SerializeField] private float   _lineSeconds     = 0.35f;
        [SerializeField] private int     _backgroundDots  = 45;
        [Tooltip("Cuánto toman las estrellas sin arte propio el color de su rareza (0 = blancas)")]
        [SerializeField, Range(0f, 1f)] private float _rarityTint = 0.7f;
        [Tooltip("Cuánto toman las líneas el color de las estrellas que unen")]
        [SerializeField, Range(0f, 1f)] private float _lineRarityTint = 0.35f;

        [Header("Estrellas")]
        [SerializeField] private Vector2 _starSize        = new Vector2(70f, 140f);
        [SerializeField] private Vector2 _hiddenSeconds   = new Vector2(0.5f, 4f);
        [SerializeField] private Vector2 _fadeSeconds     = new Vector2(0.8f, 1.6f);
        [SerializeField] private Vector2 _visibleSeconds  = new Vector2(2.5f, 6f);
        [SerializeField] private float   _twinkleAmount   = 0.12f;
        [SerializeField] private float   _glowScale       = 2.2f;
        [SerializeField, Range(0f, 1f)] private float _glowAlpha = 0.35f;

        private enum StarState { Hidden, FadingIn, Visible, FadingOut }

        private class SkyStar
        {
            public RectTransform Rect;
            public Image         Body;
            public Image         Glow;
            public Color         Color;
            public StarState     State;
            public float         Timer;
            public float         Duration;
            public float         Phase;
        }

        private readonly List<SkyStar> _stars = new List<SkyStar>();

        private class ConstellationStar
        {
            public RectTransform Rect;
            public Image Body, Glow;
            public Color Color;
            public float AppearAt;
            public float Phase;
        }

        private class ConstellationLine
        {
            public RectTransform Rect;
            public float Length;
            public float StartAt;
        }

        private class BackgroundDot
        {
            public Image Image;
            public float Speed, Phase, MaxAlpha;
        }

        private readonly List<ConstellationStar> _cStars = new List<ConstellationStar>();
        private readonly List<ConstellationLine> _cLines = new List<ConstellationLine>();
        private readonly List<BackgroundDot>     _dots   = new List<BackgroundDot>();
        private RectTransform _constellationRoot;
        private bool  _constellationMode;
        private float _constellationTime;
        private float _titleAt;

        private void Awake()
        {
            if (_root == null) _root = gameObject;
            if (_closeButton != null) _closeButton.onClick.AddListener(Close);
        }

        // ── API pública ────────────────────────────────────────────────

        /// <param name="constellation">Colección completa: se dibuja la constelación Lutra.</param>
        public void Open(List<StarDefinition> stars, StarCatalog catalog, bool constellation = false)
        {
            _clear();
            _root.SetActive(true);
            _fitToScreen();
            _constellationMode = constellation;

            if (constellation)
            {
                _buildConstellation(stars, catalog);
                return;
            }

            _setLabel(_titleLabel, stars.Count > 0 ? "Tus estrellas" : "Todavía no has pescado ninguna estrella", 1f);
            _setLabel(_subtitleLabel, string.Empty, 0f);

            foreach (var star in stars)
                if (star != null) _stars.Add(_createStar(star, catalog));
        }

        public void Close()
        {
            _clear();
            _root.SetActive(false);
        }

        // ── Unity lifecycle ────────────────────────────────────────────

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            foreach (var star in _stars) _tickStar(star, deltaTime);
            if (_constellationMode) _tickConstellation(deltaTime);
        }

        // ── Privado ────────────────────────────────────────────────────

        private SkyStar _createStar(StarDefinition definition, StarCatalog catalog)
        {
            var parent = _skyArea != null ? _skyArea : (RectTransform)_root.transform;
            var color  = definition.sprite != null ? Color.white : definition.tint;

            var go = new GameObject(definition.starId, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);

            var glow = _createImage("Glow", rect, StarSpriteFactory.Glow);
            glow.color = catalog != null ? catalog.GetRarityColor(definition.rarity) : color;

            var body = _createImage("Body", rect, StarSpriteFactory.Or(definition.sprite));
            body.preserveAspect = true;

            // El cuerpo ocupa toda la estrella; el brillo, centrado y más grande
            float size = Random.Range(_starSize.x, _starSize.y);
            rect.sizeDelta = new Vector2(size, size);
            var glowRect = glow.rectTransform;
            glowRect.anchorMin = glowRect.anchorMax = new Vector2(0.5f, 0.5f);
            glowRect.sizeDelta = new Vector2(size, size) * _glowScale;

            var star = new SkyStar
            {
                Rect = rect, Body = body, Glow = glow, Color = color,
                State = StarState.Hidden,
                // Arranque desfasado: cada estrella empieza en un momento distinto
                Duration = Random.Range(0f, _hiddenSeconds.y),
                Phase = Random.Range(0f, 10f)
            };
            _applyAlpha(star, 0f);
            return star;
        }

        private void _tickStar(SkyStar star, float deltaTime)
        {
            star.Timer += deltaTime;
            float t = star.Duration > 0f ? Mathf.Clamp01(star.Timer / star.Duration) : 1f;

            switch (star.State)
            {
                case StarState.Hidden:
                    _applyAlpha(star, 0f);
                    if (t >= 1f)
                    {
                        _moveToRandomPosition(star);
                        _setState(star, StarState.FadingIn, _fadeSeconds);
                    }
                    break;

                case StarState.FadingIn:
                    _applyAlpha(star, Mathf.SmoothStep(0f, 1f, t));
                    if (t >= 1f) _setState(star, StarState.Visible, _visibleSeconds);
                    break;

                case StarState.Visible:
                    star.Phase += deltaTime;
                    _applyAlpha(star, 1f - _twinkleAmount + _twinkleAmount * Mathf.Sin(star.Phase * 3f));
                    if (t >= 1f) _setState(star, StarState.FadingOut, _fadeSeconds);
                    break;

                case StarState.FadingOut:
                    _applyAlpha(star, 1f - Mathf.SmoothStep(0f, 1f, t));
                    if (t >= 1f) _setState(star, StarState.Hidden, _hiddenSeconds);
                    break;
            }
        }

        private static void _setState(SkyStar star, StarState state, Vector2 durationRange)
        {
            star.State    = state;
            star.Timer    = 0f;
            star.Duration = Random.Range(durationRange.x, durationRange.y);
        }

        private void _applyAlpha(SkyStar star, float alpha)
        {
            var body = star.Color;
            body.a *= alpha;
            star.Body.color = body;

            var glow = star.Glow.color;
            glow.a = alpha * _glowAlpha;
            star.Glow.color = glow;

            float scale = 0.85f + 0.15f * alpha;
            star.Rect.localScale = new Vector3(scale, scale, 1f);
        }

        private void _moveToRandomPosition(SkyStar star)
        {
            var area = ((RectTransform)star.Rect.parent).rect;
            float margin = star.Rect.sizeDelta.x * 0.5f;
            star.Rect.anchorMin = star.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            star.Rect.anchoredPosition = new Vector2(
                Random.Range(area.xMin + margin, area.xMax - margin) - area.center.x,
                Random.Range(area.yMin + margin, area.yMax - margin) - area.center.y);
        }

        private static Image _createImage(string name, RectTransform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private void _clear()
        {
            foreach (var star in _stars)
                if (star.Rect != null) Destroy(star.Rect.gameObject);
            _stars.Clear();

            if (_constellationRoot != null) Destroy(_constellationRoot.gameObject);
            _constellationRoot = null;
            _cStars.Clear();
            _cLines.Clear();
            _dots.Clear();
            _constellationMode = false;
        }

        /// <summary>
        /// El panel ocupa siempre la pantalla entera (el Canvas raíz), cuelgue de donde cuelgue: si su
        /// padre es pequeño (p. ej. el objeto de SafeZoneController, de 100 × 100) se recoloca encima.
        /// </summary>
        private void _fitToScreen()
        {
            var rt     = _root.transform as RectTransform;
            var canvas = rt != null ? rt.GetComponentInParent<Canvas>(true) : null;
            if (canvas != null && canvas.transform == rt) canvas = rt.parent != null ? rt.parent.GetComponentInParent<Canvas>(true) : null;
            if (rt == null || canvas == null || rt.parent == null) return;

            var screen = (RectTransform)canvas.rootCanvas.transform;
            Vector3 parentScale = rt.parent.lossyScale;
            Vector3 screenScale = screen.lossyScale;
            if (Mathf.Approximately(parentScale.x, 0f) || Mathf.Approximately(parentScale.y, 0f)) return;

            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(screen.rect.width  * screenScale.x / parentScale.x,
                                       screen.rect.height * screenScale.y / parentScale.y);
            rt.position  = screen.TransformPoint(screen.rect.center);
            rt.localScale = Vector3.one;
            Canvas.ForceUpdateCanvases();
        }

        // ── Constelación Lutra ─────────────────────────────────────────

        private void _buildConstellation(List<StarDefinition> stars, StarCatalog catalog)
        {
            var area = _skyArea != null ? _skyArea : (RectTransform)_root.transform;

            _constellationRoot = (RectTransform)new GameObject("LutraConstellation", typeof(RectTransform)).transform;
            _constellationRoot.SetParent(area, false);
            _constellationRoot.anchorMin = _constellationRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _constellationRoot.sizeDelta = Vector2.zero;
            _constellationRoot.anchoredPosition = Vector2.zero;

            // Puntitos de fondo por toda la zona (debajo de la constelación)
            Rect rect = area.rect;
            for (int i = 0; i < _backgroundDots; i++)
            {
                var dot = _createImage("Dot", _constellationRoot, StarSpriteFactory.Star);
                var dotRect = dot.rectTransform;
                dotRect.anchorMin = dotRect.anchorMax = new Vector2(0.5f, 0.5f);
                float size = Random.Range(10f, 24f);
                dotRect.sizeDelta = new Vector2(size, size);
                dotRect.anchoredPosition = new Vector2(Random.Range(rect.xMin, rect.xMax) - rect.center.x,
                                                       Random.Range(rect.yMin, rect.yMax) - rect.center.y);
                dot.color = new Color(1f, 1f, 1f, 0f);
                _dots.Add(new BackgroundDot
                {
                    Image = dot, Speed = Random.Range(0.6f, 1.8f), Phase = Random.Range(0f, 6.3f),
                    MaxAlpha = Random.Range(0.2f, 0.6f)
                });
            }

            // Escala: el dibujo cabe en la zona, con margen
            float scale = Mathf.Min(rect.width / (LutraConstellation.CanvasSize.x * 1.1f),
                                    rect.height / (LutraConstellation.CanvasSize.y * 1.1f));
            if (scale <= 0f) scale = 1f;

            var assigned = LutraConstellation.AssignStars(stars);
            var points   = LutraConstellation.Points;

            // Líneas (debajo de las estrellas)
            float linesStart = LutraConstellation.Points.Length * _starInterval * 0.6f;
            for (int i = 0; i < LutraConstellation.Lines.Length; i++)
            {
                var pair = LutraConstellation.Lines[i];
                Vector2 a = points[pair.x] * scale, b = points[pair.y] * scale;
                var line = _createImage("Line", _constellationRoot, null);
                line.color = _lineColorFor(pair, assigned, catalog);
                var lineRect = line.rectTransform;
                lineRect.anchorMin = lineRect.anchorMax = new Vector2(0.5f, 0.5f);
                lineRect.pivot = new Vector2(0f, 0.5f);
                lineRect.anchoredPosition = a;
                lineRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                lineRect.sizeDelta = new Vector2(0f, _lineWidth);
                _cLines.Add(new ConstellationLine
                {
                    Rect = lineRect, Length = Vector2.Distance(a, b), StartAt = linesStart + i * _lineInterval
                });
            }

            // Estrellas, una a una siguiendo el dibujo
            var order = LutraConstellation.AppearanceOrder();
            for (int n = 0; n < order.Count; n++)
            {
                int i = order[n];
                var definition = assigned[i];
                float size = LutraConstellation.StarSize(definition) * Mathf.Max(scale, 0.6f);

                var starRect = (RectTransform)new GameObject($"Star_{i}", typeof(RectTransform)).transform;
                starRect.SetParent(_constellationRoot, false);
                starRect.anchorMin = starRect.anchorMax = new Vector2(0.5f, 0.5f);
                starRect.sizeDelta = new Vector2(size, size);
                starRect.anchoredPosition = points[i] * scale;

                Color rarityColor = catalog != null
                    ? catalog.GetRarityColor(definition != null ? definition.rarity : LutraConstellation.RarityAt(i))
                    : Color.white;
                var glow = _createImage("Glow", starRect, StarSpriteFactory.Glow);
                var glowRect = glow.rectTransform;
                glowRect.anchorMin = glowRect.anchorMax = new Vector2(0.5f, 0.5f);
                glowRect.sizeDelta = new Vector2(size, size) * _glowScale;
                glow.color = new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0f);

                var body = _createImage("Body", starRect, StarSpriteFactory.Or(definition != null ? definition.sprite : null));
                body.preserveAspect = true;
                // Sin arte propio, el cuerpo toma el color de su rareza: la cara se lee por colores
                Color color = definition != null && definition.sprite != null
                    ? Color.white
                    : Color.Lerp(definition != null ? definition.tint : Color.white, rarityColor, _rarityTint);

                _cStars.Add(new ConstellationStar
                {
                    Rect = starRect, Body = body, Glow = glow, Color = color,
                    AppearAt = n * _starInterval, Phase = Random.Range(0f, 6.3f)
                });
            }

            _titleAt = linesStart + LutraConstellation.Lines.Length * _lineInterval + _lineSeconds + 0.3f;
            _constellationTime = 0f;
            _setLabel(_titleLabel, "Constelación Lutra", 0f);
            _setLabel(_subtitleLabel, "Todas las estrellas que has pescado, juntas en el cielo", 0f);
            _tickConstellation(0f);
        }

        private Color _lineColorFor(Vector2Int pair, StarDefinition[] assigned, StarCatalog catalog)
        {
            if (catalog == null) return _lineColor;
            Color a = catalog.GetRarityColor(assigned[pair.x] != null ? assigned[pair.x].rarity : LutraConstellation.RarityAt(pair.x));
            Color b = catalog.GetRarityColor(assigned[pair.y] != null ? assigned[pair.y].rarity : LutraConstellation.RarityAt(pair.y));
            Color mixed = Color.Lerp(_lineColor, Color.Lerp(a, b, 0.5f), _lineRarityTint);
            mixed.a = _lineColor.a;
            return mixed;
        }

        private void _tickConstellation(float deltaTime)
        {
            _constellationTime += deltaTime;
            float time = _constellationTime;

            foreach (var dot in _dots)
            {
                float a = dot.MaxAlpha * (0.5f + 0.5f * Mathf.Sin(time * dot.Speed + dot.Phase));
                dot.Image.color = new Color(1f, 1f, 1f, a * Mathf.Clamp01(time / 1.5f));
            }

            foreach (var star in _cStars)
            {
                float t = _starFadeSeconds > 0f ? Mathf.Clamp01((time - star.AppearAt) / _starFadeSeconds) : 1f;
                float appear = Mathf.SmoothStep(0f, 1f, t);
                float twinkle = t >= 1f ? 1f - _twinkleAmount + _twinkleAmount * Mathf.Sin(time * 2.4f + star.Phase) : 1f;

                var body = star.Color;
                body.a *= appear * twinkle;
                star.Body.color = body;

                var glow = star.Glow.color;
                glow.a = appear * twinkle * _glowAlpha;
                star.Glow.color = glow;

                // Pequeño rebote al aparecer
                float pop = t < 1f ? 1f + 0.35f * Mathf.Sin(t * Mathf.PI) : 1f;
                star.Rect.localScale = new Vector3(appear * pop, appear * pop, 1f);
            }

            foreach (var line in _cLines)
            {
                float t = _lineSeconds > 0f ? Mathf.Clamp01((time - line.StartAt) / _lineSeconds) : 1f;
                line.Rect.sizeDelta = new Vector2(line.Length * Mathf.SmoothStep(0f, 1f, t), _lineWidth);
            }

            float title = Mathf.Clamp01((time - _titleAt) / 0.8f);
            _setAlpha(_titleLabel, title);
            _setAlpha(_subtitleLabel, Mathf.Clamp01((time - _titleAt - 0.5f) / 0.8f));
        }

        private static void _setLabel(TextMeshProUGUI label, string text, float alpha)
        {
            if (label == null) return;
            label.text = text;
            label.gameObject.SetActive(!string.IsNullOrEmpty(text));
            _setAlpha(label, alpha);
        }

        private static void _setAlpha(TextMeshProUGUI label, float alpha)
        {
            if (label == null) return;
            var color = label.color;
            color.a = alpha;
            label.color = color;
        }
    }
}
