using System;
using System.Collections.Generic;
using System.Linq;
using Lutra.Core.Data.Models;
using Lutra.Core.Localization;

namespace Lutra.Features.Charts
{
    /// <summary>Rangos y textos de los periodos de la pantalla de Estadísticas.</summary>
    public static class ChartPeriodExtensions
    {
        /// <summary>
        /// Semana = últimos 7 días; Mes = últimos 30 días (ventanas móviles: así el periodo anterior
        /// tiene la misma duración y la comparación es justa); Todo = desde el alta.
        /// </summary>
        public static (DateTime from, DateTime to) GetRange(this ChartPeriod period, DateTime now)
        {
            switch (period)
            {
                case ChartPeriod.Month:   return (now.Date.AddDays(-29), now);
                case ChartPeriod.AllTime: return (DateTime.MinValue, now);
                default:                  return (now.Date.AddDays(-6), now);
            }
        }

        /// <summary>
        /// Apariciones mínimas de un motivo para salir en "Qué influye en ti": crece con el periodo
        /// para que en una semana salga desde el primer check-in y en "Todo" solo los habituales.
        /// </summary>
        public static int MinMotiveOccurrences(this ChartPeriod period)
        {
            switch (period)
            {
                case ChartPeriod.Month:   return 3;
                case ChartPeriod.AllTime: return 10;
                default:                  return 1;
            }
        }

        /// <summary>false en Todo: no hay periodo anterior con el que comparar.</summary>
        public static bool HasPrevious(this ChartPeriod period) => period != ChartPeriod.AllTime;

        /// <summary>Parte de la clave de las frases que cambian con el periodo ("week", "month", "alltime").</summary>
        internal static string KeyPart(this ChartPeriod period) => period.ToString().ToLowerInvariant();
    }

    /// <summary>
    /// Frases de la pantalla de Estadísticas a partir de ReportData (docs/PROFESSIONAL_REPORT.md §2.2).
    /// Lenguaje sencillo y en positivo, sin términos técnicos ni etiquetas clínicas: los valores
    /// técnicos solo van en el informe profesional. null = ocultar el bloque.
    /// Clase estática pura, con tests.
    /// </summary>
    public static class StatsTextBuilder
    {
        /// <summary>Diferencia de ánimo medio a partir de la que se habla de "mejor" o "más bajo".</summary>
        public const float TrendThreshold = 0.3f;

        /// <summary>Cambio relativo de la variabilidad día a día para hablar de "más estable".</summary>
        public const float StabilityThreshold = 0.10f;

        // ── Resumen ────────────────────────────────────────────────────

        /// <summary>+1 mejor, −1 más bajo, 0 parecido, null sin comparación posible.</summary>
        public static int? TrendDirection(ReportData data)
        {
            float? change = data?.Mood.ChangeVsPrevious;
            if (!change.HasValue) return null;
            if (change.Value >= TrendThreshold)  return 1;
            if (change.Value <= -TrendThreshold) return -1;
            return 0;
        }

        public static string Summary(ReportData data, ChartPeriod period)
        {
            var mood = data.Mood;
            if (!mood.Mean.HasValue)
            {
                int missing = ReportCalculator.MinDaysForMean - mood.N;
                return Loc.Plural("stats.summary.missing", missing);
            }

            string trend = "none";
            if (period.HasPrevious())
                switch (TrendDirection(data))
                {
                    case 1:  trend = "better";  break;
                    case -1: trend = "lower";   break;
                    case 0:  trend = "similar"; break;
                }
            return Loc.T($"stats.summary.{period.KeyPart()}.{trend}", ("mean", mood.Mean.Value));
        }

        /// <summary>Carita del resumen: 1-5 (redondeo de la media) o null sin datos suficientes.</summary>
        public static int? SummaryMoodLevel(ReportData data)
            => data.Mood.Mean.HasValue ? Math.Max(1, Math.Min(5, (int)Math.Round(data.Mood.Mean.Value))) : (int?)null;

        public static string MoodChartEmpty(ReportData data)
            => data.Mood.N == 0 ? Loc.T("stats.mood.empty") : null;

        /// <summary>Texto bajo el gráfico de ánimo; null sin datos (se oculta junto al gráfico).</summary>
        public static string MoodChartCaption(ReportData data)
            => data.Mood.N == 0 ? null
             : Loc.T("stats.mood.caption");

        /// <summary>Etiqueta del eje X: "9 sep".</summary>
        public static string AxisDate(DateTime date)
            => Loc.For(Loc.Language).ShortDate(date);

        public static string AxisToday => Loc.T("stats.axis_today");

        // ── Emociones ──────────────────────────────────────────────────

        public static string EmotionsSummary(ReportData data)
        {
            var e = data.Emotions;
            if (e.Total == 0) return Loc.T("stats.emotions.empty");

            return e.MostFrequent.HasValue && e.DistinctEmotions > 1
                ? Loc.T("stats.emotions.frequent", ("n", e.DistinctEmotions), ("emotion", e.MostFrequent.Value.ToDisplayName()))
                : Loc.Plural("stats.emotions.count", e.DistinctEmotions);
        }

        // ── Estabilidad ────────────────────────────────────────────────

        /// <summary>Solo con suficientes días seguidos (≥ 14 pares); si no, null y el bloque se oculta.</summary>
        public static string Stability(ReportData data, ChartPeriod period)
        {
            var d = data.Dynamics;
            if (!d.Mssd.HasValue) return null;

            if (period.HasPrevious() && d.PreviousMssd.HasValue && d.PreviousMssd.Value > 0f)
            {
                float  relative = (d.Mssd.Value - d.PreviousMssd.Value) / d.PreviousMssd.Value;
                string change   = relative <= -StabilityThreshold ? "more" : relative >= StabilityThreshold ? "less" : "same";
                return Loc.T($"stats.stability.{period.KeyPart()}.{change}");
            }

            // Sin comparación: cambio típico de un día a otro (raíz del MSSD), en puntos de ánimo
            return Loc.T("stats.stability.daily", ("points", Math.Sqrt(d.Mssd.Value)));
        }

        // ── Qué influye en ti ──────────────────────────────────────────

        /// <summary>Hasta <paramref name="max"/> motivos con la mayor diferencia de ánimo (≥ 0,3 puntos).</summary>
        public static List<string> MotiveLines(ReportData data, int max = 3)
        {
            return data.Motives
                .Where(m => m.Difference.HasValue && Math.Abs(m.Difference.Value) >= TrendThreshold)
                .OrderByDescending(m => Math.Abs(m.Difference.Value))
                .Take(max)
                .Select(m => Loc.T(m.Difference.Value > 0 ? "stats.motives.higher" : "stats.motives.lower",
                                   ("motive", m.DisplayName), ("with", m.MeanMoodWith), ("without", m.MeanMoodWithout.Value)))
                .ToList();
        }

        public static string MotivesEmpty(ReportData data)
            => data.Motives.Count == 0
                ? Loc.T("stats.motives.empty")
                : Loc.T("stats.motives.no_difference");

        // ── Qué te ayuda ───────────────────────────────────────────────

        /// <summary>Minijuegos que mejoran el ánimo (≥ 3 partidas válidas), de más a menos.</summary>
        public static List<string> HelpLines(ReportData data, int max = 3)
        {
            return data.Minigames.ByGame
                .Where(g => g.MeanDelta.HasValue && g.MeanDelta.Value > 0f)
                .OrderByDescending(g => g.MeanDelta.Value)
                .Take(max)
                .Select(g => Loc.T("stats.help.line", ("game", g.Type.ToDisplayName()),
                                   ("points", g.MeanDelta.Value), ("n", g.ValidSessions)))
                .ToList();
        }

        public static string HelpEmpty(ReportData data)
        {
            if (data.Minigames.Sessions == 0)
                return Loc.T("stats.help.empty");
            return Loc.T("stats.help.need_mood", ("n", ReportCalculator.MinValidSessions));
        }

        /// <summary>Evolución del ritmo de respiración en Breath Jump; null sin partidas con esa métrica.</summary>
        public static string Breathing(ReportData data)
        {
            var points = data.Minigames.Breathing;
            if (points.Count == 0) return null;

            float  last = points[points.Count - 1].BreathsPerMinute;
            string game = MinigameType.BreathJump.ToDisplayName();
            if (points.Count == 1)
                return Loc.T("stats.breathing.single", ("game", game), ("rate", last));

            return Loc.T("stats.breathing.change", ("game", game),
                         ("first", points[0].BreathsPerMinute), ("rate", last));
        }

        // ── Bienestar (WHO-5) ──────────────────────────────────────────

        public static string Who5(ReportData data)
        {
            if (data.Who5.Count == 0)
                return Loc.T("stats.who5.empty");

            var last = data.Who5[data.Who5.Count - 1];
            return last.ChangeVsPrevious.HasValue && last.ChangeVsPrevious.Value != 0
                ? Loc.T("stats.who5.score_change", ("score", last.Score), ("change", last.ChangeVsPrevious.Value))
                : Loc.T("stats.who5.score", ("score", last.Score));
        }

        // ── Hábitos ────────────────────────────────────────────────────

        public static string Adherence(ReportData data)
        {
            var a = data.Adherence;
            if (a.DaysInRange <= 0 || !a.Pct.HasValue) return Loc.T("stats.adherence.empty");
            return Loc.Plural("stats.adherence", a.DaysInRange,
                              ("done", a.DaysWithCheckIn), ("pct", Math.Round(a.Pct.Value)));
        }

        public static string Diary(ReportData data)
        {
            var d = data.Diary;
            if (d.Entries == 0) return Loc.T("stats.diary.empty");
            return Loc.T("stats.diary.line",
                         ("entries", Loc.Plural("stats.diary.entries", d.Entries)),
                         ("words",   Loc.Plural("stats.diary.words", d.TotalWords)));
        }
    }
}
