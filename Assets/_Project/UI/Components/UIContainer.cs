using UnityEngine;

namespace Lutra.UI.Components
{
    /// <summary>Limpieza de contenedores de UI que se rellenan por código (listas, rejillas, etiquetas).</summary>
    public static class UIContainer
    {
        /// <summary>
        /// Destruye los hijos de <paramref name="container"/>. Destroy no es inmediato, así que antes se
        /// desactivan: el LayoutGroup ignora los inactivos en el mismo frame.
        /// </summary>
        /// <param name="keep">Hijo que se conserva (p. ej. un botón "Cargar más" dentro de la lista).</param>
        public static void Clear(Transform container, Transform keep = null)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                var child = container.GetChild(i);
                if (keep != null && child == keep) continue;
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
        }
    }
}
