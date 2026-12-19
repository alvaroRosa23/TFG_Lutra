using UnityEngine;
using UnityEngine.UI;

namespace Lutra.UI.Theme
{
    /// <summary>
    /// Aspecto único de una opción elegida en toda la app (etiquetas, respuestas, rangos...).
    /// Para cambiar el color de selección del juego basta con tocar <see cref="Fill"/>.
    /// Ninguna pantalla debe tener su propio color de "seleccionado".
    /// </summary>
    public static class SelectionStyle
    {
        /// <summary>Fondo de la opción elegida.</summary>
        public static readonly Color Fill = new Color(0.4f, 0.8f, 0.6f, 1f);

        /// <summary>Texto sobre <see cref="Fill"/>.</summary>
        public static readonly Color Text = Color.white;

        /// <summary>Opacidad de los iconos no elegidos cuando ya hay uno elegido (caritas de ánimo).</summary>
        public const float IconDimAlpha = 0.45f;

        /// <summary>Escala del icono elegido.</summary>
        public const float IconSelectedScale = 1.12f;

        /// <summary>Pinta el fondo de una opción: <see cref="Fill"/> si está elegida, <paramref name="normal"/> si no.</summary>
        public static void ApplyFill(Graphic background, bool selected, Color normal)
        {
            if (background != null)
                background.color = selected ? Fill : normal;
        }

        /// <summary>
        /// Iconos con color propio (caritas): no se tiñen, porque el color multiplicaría el del arte.
        /// El elegido se ve a color y algo más grande; los demás se atenúan si ya hay uno elegido.
        /// </summary>
        public static void ApplyIcon(Image icon, bool selected, bool anySelected)
        {
            if (icon == null) return;
            icon.color = new Color(1f, 1f, 1f, anySelected && !selected ? IconDimAlpha : 1f);
            icon.rectTransform.localScale = Vector3.one * (selected ? IconSelectedScale : 1f);
        }
    }
}
