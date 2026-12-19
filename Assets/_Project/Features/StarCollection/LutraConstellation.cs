using System.Collections.Generic;
using UnityEngine;
using Lutra.Core.Data.Models;
using Lutra.Core.Data.ScriptableObjects;

namespace Lutra.Features.StarCollection
{
    /// <summary>
    /// Forma de la constelación Lutra: la cara de la nutria de Lutra, de frente, hecha con las 30
    /// estrellas normales (una por punto). Cada parte de la cara tiene la rareza que le da su color:
    ///
    /// · Contorno de la cabeza: 12 comunes (blanco)
    /// · Orejas y bigotes: 8 poco comunes (verde)
    /// · Hocico y boca: 5 raras (azul)
    /// · Nariz: 3 épicas (morado)
    /// · Ojos: 2 legendarias (dorado), sueltos; son lo último que aparece
    ///
    /// Se ve por el telescopio de la Zona Segura al completar la colección. Coordenadas tomadas del
    /// dibujo de la cara (1169 × 863 px, y hacia abajo) y pasadas a un lienzo con el centro en (0, 0) y
    /// la y hacia arriba. Para cambiar el dibujo basta con tocar <see cref="FacePoints"/> y <see cref="Lines"/>.
    /// </summary>
    public static class LutraConstellation
    {
        /// <summary>Tamaño del lienzo de las coordenadas (para escalarlo a la pantalla).</summary>
        public static readonly Vector2 CanvasSize = new Vector2(1200f, 900f);

        /// <summary>Centro del dibujo de referencia (px).</summary>
        private static readonly Vector2 ArtCenter = new Vector2(585f, 430f);

        /// <summary>Punto en píxeles del dibujo de la cara (y hacia abajo) y rareza de su estrella.</summary>
        private readonly struct FacePoint
        {
            public readonly Vector2    Pixel;
            public readonly StarRarity Rarity;
            public FacePoint(float x, float y, StarRarity rarity) { Pixel = new Vector2(x, y); Rarity = rarity; }
        }

        private static readonly FacePoint[] FacePoints =
        {
            // Contorno de la cabeza (Común)
            new FacePoint( 100, 690, StarRarity.Common),     //  0 mandíbula izquierda
            new FacePoint(  85, 480, StarRarity.Common),     //  1 lado izquierdo
            new FacePoint( 140, 330, StarRarity.Common),     //  2 bajo la oreja izquierda
            new FacePoint( 225, 180, StarRarity.Common),     //  3 sobre la oreja izquierda
            new FacePoint( 390,  75, StarRarity.Common),     //  4 coronilla izquierda
            new FacePoint( 780,  75, StarRarity.Common),     //  5 coronilla derecha
            new FacePoint( 945, 180, StarRarity.Common),     //  6 sobre la oreja derecha
            new FacePoint(1030, 330, StarRarity.Common),     //  7 bajo la oreja derecha
            new FacePoint(1085, 480, StarRarity.Common),     //  8 lado derecho
            new FacePoint(1070, 690, StarRarity.Common),     //  9 mandíbula derecha
            new FacePoint( 820, 805, StarRarity.Common),     // 10 barbilla derecha
            new FacePoint( 350, 805, StarRarity.Common),     // 11 barbilla izquierda

            // Orejas redondeadas, por fuera de la cabeza (Poco común)
            new FacePoint( 160, 160, StarRarity.Uncommon),   // 12 oreja izquierda, arriba
            new FacePoint(  95, 240, StarRarity.Uncommon),   // 13 oreja izquierda, fuera
            new FacePoint(1010, 160, StarRarity.Uncommon),   // 14 oreja derecha, arriba
            new FacePoint(1075, 240, StarRarity.Uncommon),   // 15 oreja derecha, fuera

            // Bigotes (Poco común)
            new FacePoint(  15, 590, StarRarity.Uncommon),   // 16 bigote izquierdo de arriba
            new FacePoint(  25, 690, StarRarity.Uncommon),   // 17 bigote izquierdo de abajo
            new FacePoint(1150, 590, StarRarity.Uncommon),   // 18 bigote derecho de arriba
            new FacePoint(1140, 690, StarRarity.Uncommon),   // 19 bigote derecho de abajo

            // Hocico y boca (Rara)
            new FacePoint( 395, 585, StarRarity.Rare),       // 20 hocico izquierdo
            new FacePoint( 775, 585, StarRarity.Rare),       // 21 hocico derecho
            new FacePoint( 480, 665, StarRarity.Rare),       // 22 boca izquierda
            new FacePoint( 690, 665, StarRarity.Rare),       // 23 boca derecha
            new FacePoint( 585, 610, StarRarity.Rare),       // 24 centro de la boca

            // Nariz (Épica)
            new FacePoint( 510, 495, StarRarity.Epic),       // 25 nariz izquierda
            new FacePoint( 655, 495, StarRarity.Epic),       // 26 nariz derecha
            new FacePoint( 585, 560, StarRarity.Epic),       // 27 punta de la nariz

            // Ojos (Legendaria)
            new FacePoint( 335, 470, StarRarity.Legendary),  // 28 ojo izquierdo
            new FacePoint( 815, 470, StarRarity.Legendary),  // 29 ojo derecho
        };

        /// <summary>Posición de cada punto en el lienzo (centro en 0, y hacia arriba).</summary>
        public static readonly Vector2[] Points = _toCanvas();

        /// <summary>Pares de índices de <see cref="Points"/> unidos por una línea, en orden de dibujo.</summary>
        public static readonly Vector2Int[] Lines =
        {
            // Contorno de la cabeza, de la mandíbula izquierda a la derecha y cerrando por la barbilla
            new Vector2Int(0, 1),   new Vector2Int(1, 2),   new Vector2Int(2, 3),   new Vector2Int(3, 4),
            new Vector2Int(4, 5),   new Vector2Int(5, 6),   new Vector2Int(6, 7),   new Vector2Int(7, 8),
            new Vector2Int(8, 9),   new Vector2Int(9, 10),  new Vector2Int(10, 11), new Vector2Int(11, 0),
            // Orejas
            new Vector2Int(3, 12),  new Vector2Int(12, 13), new Vector2Int(13, 2),
            new Vector2Int(6, 14),  new Vector2Int(14, 15), new Vector2Int(15, 7),
            // Nariz
            new Vector2Int(25, 26), new Vector2Int(26, 27), new Vector2Int(27, 25),
            // Hocico y boca
            new Vector2Int(25, 20), new Vector2Int(26, 21), new Vector2Int(27, 24),
            new Vector2Int(24, 22), new Vector2Int(24, 23), new Vector2Int(22, 20), new Vector2Int(23, 21),
            // Bigotes
            new Vector2Int(20, 16), new Vector2Int(20, 17), new Vector2Int(21, 18), new Vector2Int(21, 19),
        };

        /// <summary>
        /// Asigna a cada punto una estrella de la rareza que le toca (en el orden del catálogo). Si el
        /// catálogo no cuadra con el dibujo, los huecos se rellenan con las estrellas que sobren y,
        /// si aun así faltan, quedan a null (se dibujan con la estrella genérica).
        /// </summary>
        public static StarDefinition[] AssignStars(IList<StarDefinition> stars)
        {
            var result = new StarDefinition[Points.Length];
            if (stars == null) return result;

            var pool = new List<StarDefinition>();
            // La estrella de racha no forma parte de la cara (no cuenta para completar la colección)
            foreach (var star in stars) if (star != null && !star.isStreakSpecial) pool.Add(star);

            for (int i = 0; i < FacePoints.Length; i++)
            {
                int match = pool.FindIndex(s => s.rarity == FacePoints[i].Rarity);
                if (match < 0) continue;
                result[i] = pool[match];
                pool.RemoveAt(match);
            }

            for (int i = 0; i < result.Length && pool.Count > 0; i++)
            {
                if (result[i] != null) continue;
                result[i] = pool[0];
                pool.RemoveAt(0);
            }
            return result;
        }

        /// <summary>Rareza prevista para un punto (color de la estrella genérica si falta la estrella).</summary>
        public static StarRarity RarityAt(int index) => FacePoints[index].Rarity;

        /// <summary>Tamaño de una estrella de la constelación según su rareza.</summary>
        public static float StarSize(StarDefinition star)
            => star == null ? 40f : 44f + 11f * (int)star.rarity;

        /// <summary>Orden de aparición de los puntos: siguiendo las líneas, y luego los sueltos (los ojos).</summary>
        public static List<int> AppearanceOrder()
        {
            var order = new List<int>();
            foreach (var line in Lines)
            {
                if (!order.Contains(line.x)) order.Add(line.x);
                if (!order.Contains(line.y)) order.Add(line.y);
            }
            for (int i = 0; i < Points.Length; i++) if (!order.Contains(i)) order.Add(i);
            return order;
        }

        private static Vector2[] _toCanvas()
        {
            var points = new Vector2[FacePoints.Length];
            for (int i = 0; i < FacePoints.Length; i++)
            {
                var p = FacePoints[i].Pixel;
                points[i] = new Vector2(p.x - ArtCenter.x, ArtCenter.y - p.y);
            }
            return points;
        }
    }
}
