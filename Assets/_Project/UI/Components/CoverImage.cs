using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Lutra.UI.Components
{
    /// <summary>
    /// Hace que una Image (tipo Simple) cubra su rect sin deformarse, como "background-size: cover":
    /// recorta por los lados o por arriba/abajo lo que sobre en lugar de estirar el arte.
    ///
    /// Para los fondos a pantalla completa: el arte está hecho a 1080×1920 (9:16) y, estirado a
    /// un móvil más alargado (19,5:9, 20:9…) o a una tableta, se deformaría. Con este componente
    /// el fondo mantiene sus proporciones y la interfaz encima no cambia.
    ///
    /// _focus elige qué parte del arte se conserva al recortar (0,5 / 0,5 = el centro).
    /// </summary>
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public class CoverImage : BaseMeshEffect
    {
        [Tooltip("Parte del arte que se conserva al recortar (0 = izquierda/abajo, 1 = derecha/arriba).")]
        [SerializeField] private Vector2 _focus = new Vector2(0.5f, 0.5f);

        private Image _image;
        private readonly List<UIVertex> _vertices = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;

            if (_image == null) _image = GetComponent<Image>();
            if (_image == null || _image.sprite == null || _image.type != Image.Type.Simple || _image.preserveAspect) return;

            Rect rect = _image.rectTransform.rect;
            Rect spriteRect = _image.sprite.rect;
            if (rect.width <= 0f || rect.height <= 0f || spriteRect.width <= 0f || spriteRect.height <= 0f) return;

            float rectAspect   = rect.width / rect.height;
            float spriteAspect = spriteRect.width / spriteRect.height;
            if (Mathf.Abs(rectAspect - spriteAspect) < 0.001f) return;

            // Fracción del arte que se ve en cada eje (1 = entero)
            Vector2 visible = rectAspect > spriteAspect
                ? new Vector2(1f, spriteAspect / rectAspect)   // más ancho que el arte: recorta arriba/abajo
                : new Vector2(rectAspect / spriteAspect, 1f);  // más alto que el arte: recorta los lados
            Vector2 offset = new Vector2((1f - visible.x) * Mathf.Clamp01(_focus.x),
                                         (1f - visible.y) * Mathf.Clamp01(_focus.y));

            _vertices.Clear();
            vh.GetUIVertexStream(_vertices);
            if (_vertices.Count == 0) return;

            Vector2 uvMin = _vertices[0].uv0, uvMax = _vertices[0].uv0;
            foreach (var v in _vertices)
            {
                uvMin = Vector2.Min(uvMin, v.uv0);
                uvMax = Vector2.Max(uvMax, v.uv0);
            }
            Vector2 uvSize = uvMax - uvMin;
            if (uvSize.x <= 0f || uvSize.y <= 0f) return;

            for (int i = 0; i < _vertices.Count; i++)
            {
                var v = _vertices[i];
                Vector2 t = new Vector2((v.uv0.x - uvMin.x) / uvSize.x, (v.uv0.y - uvMin.y) / uvSize.y);
                t = offset + Vector2.Scale(t, visible);
                v.uv0 = new Vector4(uvMin.x + t.x * uvSize.x, uvMin.y + t.y * uvSize.y, 0f, 0f);
                _vertices[i] = v;
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(_vertices);
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (graphic != null) graphic.SetVerticesDirty();
        }
    }
}
