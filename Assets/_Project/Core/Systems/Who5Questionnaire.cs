using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lutra.Core.Localization;

namespace Lutra.Core.Systems
{
    /// <summary>
    /// Contenido, puntuación y calendario del WHO-5 (Índice de bienestar de la OMS).
    /// Clase estática pura (sin Unity) para poder probarla. Ver docs/PROFESSIONAL_REPORT.md §3
    /// y docs/METRICS.md §4.8.
    ///
    /// Los textos (tabla, who5.item.* y who5.option.*) son los de la versión oficial de la OMS (2024) en
    /// inglés y su traducción al español: no reescribirlos, el cuestionario dejaría de estar validado.
    /// Las formas "/a" del español son una adaptación de lenguaje inclusivo.
    /// </summary>
    public static class Who5Questionnaire
    {
        public const int ItemCount    = 5;
        public const int MaxItemValue = 5;

        /// <summary>Días entre aplicaciones: coincide con la ventana de la escala ("últimas dos semanas").</summary>
        public const int IntervalDays = 14;

        /// <summary>Monedas por enviar el cuestionario completo (independientes de las respuestas).</summary>
        public const int CoinReward = 20;

        // Puntos de corte (Topp et al., 2015). Solo se interpretan en el informe profesional.
        public const int LowWellBeingCutoff       = 50;
        public const int ProbableDepressionCutoff = 28;
        public const int RelevantChange           = 10;

        public static string NotificationTitle => StoredText.Of("who5.notification.title");
        public static string NotificationBody  => StoredText.Of("who5.notification.body");

        public static string Instructions => Loc.T("who5.instructions");
        /// <summary>Cita de la OMS: la exige la licencia del cuestionario.</summary>
        public static string Citation     => Loc.T("who5.citation");
        public static string ItemPrefix   => Loc.T("who5.item_prefix");

        public static string[] Items => Enumerable.Range(1, ItemCount).Select(i => Loc.T($"who5.item.{i}")).ToArray();

        /// <summary>Opciones en el orden en que se muestran (de "Todo el tiempo" a "Nunca"), con su puntuación.</summary>
        public static (string label, int value)[] Options
            => Enumerable.Range(0, MaxItemValue + 1).Select(i => MaxItemValue - i)
                         .Select(value => (Loc.T($"who5.option.{value}"), value)).ToArray();

        // ── Puntuación ─────────────────────────────────────────────────

        /// <summary>Suma de los 5 ítems (0-25). Lanza si faltan respuestas o hay valores fuera de rango.</summary>
        public static int RawScore(IReadOnlyList<int> answers)
        {
            if (answers == null || answers.Count != ItemCount)
                throw new ArgumentException($"El WHO-5 necesita {ItemCount} respuestas.");

            int sum = 0;
            foreach (int value in answers)
            {
                if (value < 0 || value > MaxItemValue)
                    throw new ArgumentOutOfRangeException(nameof(answers), $"Respuesta fuera de rango: {value}");
                sum += value;
            }
            return sum;
        }

        /// <summary>Índice 0-100 (bruta × 4).</summary>
        public static int ToIndex(int rawScore) => rawScore * 4;

        // ── Calendario ─────────────────────────────────────────────────

        /// <summary>
        /// Día desde el que el cuestionario está disponible, o null si aún no toca.
        /// Sin respuestas previas: desde el alta del perfil (línea base). Con respuestas: 14 días
        /// después del último envío.
        /// </summary>
        public static DateTime? GetAvailableSince(DateTime profileCreated, DateTime? lastCompletedAt, DateTime today)
        {
            if (lastCompletedAt == null)
            {
                // Perfiles sin fecha de alta válida: disponible desde hoy
                DateTime baseline = profileCreated.Year < 2000 ? today.Date : profileCreated.Date;
                return baseline <= today.Date ? baseline : today.Date;
            }

            DateTime next = NextAvailableDate(lastCompletedAt.Value);
            return next <= today.Date ? next : (DateTime?)null;
        }

        /// <summary>Día en que vuelve a estar disponible tras un envío.</summary>
        public static DateTime NextAvailableDate(DateTime completedAt) => completedAt.Date.AddDays(IntervalDays);

        /// <summary>Id determinista de la notificación anclada: no se duplica entre dispositivos.</summary>
        public static string NotificationRemoteId(DateTime availableSince) => $"who5-{availableSince:yyyy-MM-dd}";

        /// <summary>Fecha de disponibilidad a partir del id de la notificación ("who5-yyyy-MM-dd").</summary>
        public static bool TryParseAvailableSince(string remoteId, out DateTime availableSince)
        {
            availableSince = default;
            if (string.IsNullOrEmpty(remoteId) || !remoteId.StartsWith("who5-")) return false;
            return DateTime.TryParseExact(remoteId.Substring(5), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                          DateTimeStyles.None, out availableSince);
        }
    }
}
