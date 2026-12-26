using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Lutra.Core.Data.Models;
using Lutra.Core.Localization;
using Lutra.Minigames;

namespace Lutra.Features.Charts
{
    /// <summary>
    /// Datos en bruto del informe en CSV para Excel, SPSS, R o Python (docs/PROFESSIONAL_REPORT.md §4.4).
    /// Formato: separador coma, decimales con punto, fechas ISO 8601, una fila por observación,
    /// identificadores secuenciales anónimos (nunca los RemoteId). El texto libre del usuario
    /// (notas, motivos escritos, diario) solo se incluye si <c>includeNotes</c> es true.
    /// La codificación (UTF-8 con BOM) la pone quien escribe los archivos. Clase pura, con tests.
    /// </summary>
    public static class ReportCsvBuilder
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Nombre de archivo → contenido.</summary>
        public static List<(string name, string content)> Build(ReportInput input, ReportData data,
                                                                 bool includeNotes, string appVersion, Localizer l = null)
        {
            l ??= Loc.For(Loc.Language);
            var files = new List<(string, string)>
            {
                (l.T("csv.records.file"), _records(input, includeNotes, l)),
                (l.T("csv.sessions.file"), _sessions(input, l)),
                (l.T("csv.metrics.file"), _sessionMetrics(input, l)),
                (l.T("csv.who5.file"), _who5(data, l)),
                (l.T("csv.diary_weeks.file"), _diaryWeeks(data, l)),
                (l.T("csv.support.file"), _support(data, l))
            };
            if (includeNotes) files.Add((l.T("csv.diary.file"), _diary(input, l)));
            files.Add((l.T("csv.readme.file"), _readme(data, includeNotes, appVersion, l)));
            return files;
        }

        // ── Archivos ───────────────────────────────────────────────────

        private static string _records(ReportInput input, bool includeNotes, Localizer l)
        {
            var sb = new StringBuilder();
            _header(sb, "csv.records.header", l);

            int id = 1;
            foreach (var r in (input.Records ?? new List<EmotionRecord>())
                              .Where(r => r.Source == RecordSource.User).OrderBy(r => r.Timestamp))
            {
                var tags = MotiveTags.Parse(r.SelectedMotiveTags)
                    .Select(t => MotiveTags.FixedName(includeNotes ? t : MotiveTags.GroupKey(t), l)).Distinct();
                _row(sb, (id++).ToString(Inv), r.Timestamp.ToString("yyyy-MM-dd", Inv), r.Timestamp.ToString("HH:mm", Inv),
                     l.T(r.IsMorningCheck ? "csv.code.day" : "csv.code.moment"), r.MoodLevel.ToString(Inv), r.EmotionType.ToString(),
                     _valence(r.EmotionType.ValenceOf(), l), l.T(r.EmotionType.ArousalOf() == Arousal.High ? "csv.code.high" : "csv.code.low"),
                     string.Join("|", tags), includeNotes ? r.Notes : string.Empty);
            }
            return sb.ToString();
        }

        private static string _sessions(ReportInput input, Localizer l)
        {
            var sb = new StringBuilder();
            _header(sb, "csv.sessions.header", l);

            int id = 1;
            foreach (var s in _orderedSessions(input))
            {
                string minutesSince = s.MoodBeforeRecordedAt.HasValue
                    ? ((s.StartTime - s.MoodBeforeRecordedAt.Value).TotalMinutes).ToString("0", Inv)
                    : string.Empty;
                _row(sb, (id++).ToString(Inv), s.StartTime.ToString("yyyy-MM-ddTHH:mm:ss", Inv), s.MinigameId.ToString(),
                     s.DurationSeconds.ToString("0", Inv), s.EmotionBefore.ToString(), s.EmotionAfter.ToString(),
                     _opt(s.MoodBefore), minutesSince, _opt(s.MoodAfter),
                     s.IsValidForMoodEffect() ? "1" : "0", MinigameOutcome.ToDisplayScore(s.RelaxationScore).ToString(Inv));
            }
            return sb.ToString();
        }

        private static string _sessionMetrics(ReportInput input, Localizer l)
        {
            var sb = new StringBuilder();
            _header(sb, "csv.metrics.header", l);

            int id = 1;
            foreach (var s in _orderedSessions(input))
            {
                foreach (var kv in s.Metrics.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                    _row(sb, id.ToString(Inv), s.MinigameId.ToString(), kv.Key, kv.Value.ToString("0.####", Inv));
                id++;
            }
            return sb.ToString();
        }

        private static string _who5(ReportData data, Localizer l)
        {
            var sb = new StringBuilder();
            _header(sb, "csv.who5.header", l);

            int id = 1;
            foreach (var p in data.Who5)
            {
                var items = Enumerable.Range(0, 5).Select(i => i < p.Answers.Count ? p.Answers[i].ToString(Inv) : string.Empty);
                var fields = new List<string> { (id++).ToString(Inv), p.AvailableSince.ToString("yyyy-MM-dd", Inv),
                                                p.CompletedAt.ToString("yyyy-MM-ddTHH:mm:ss", Inv) };
                fields.AddRange(items);
                fields.Add(p.Raw.ToString(Inv));
                fields.Add(p.Score.ToString(Inv));
                fields.Add(p.DurationSeconds.ToString("0", Inv));
                _row(sb, fields.ToArray());
            }
            return sb.ToString();
        }

        private static string _diaryWeeks(ReportData data, Localizer l)
        {
            var sb = new StringBuilder();
            _header(sb, "csv.diary_weeks.header", l);
            foreach (var w in data.Diary.Weeks)
                _row(sb, w.WeekStart.ToString("yyyy-MM-dd", Inv), w.Entries.ToString(Inv), w.Words.ToString(Inv),
                     _opt(w.PctFirstPerson), _opt(w.PctNegative), _opt(w.PctPositive));
            return sb.ToString();
        }

        private static string _diary(ReportInput input, Localizer l)
        {
            var sb = new StringBuilder();
            _header(sb, "csv.diary.header", l);
            int id = 1;
            foreach (var e in (input.DiaryEntries ?? new List<DiaryEntry>()).OrderBy(e => e.Date))
                _row(sb, (id++).ToString(Inv), e.Date.ToString("yyyy-MM-ddTHH:mm", Inv), e.Title, e.Content, e.Mood);
            return sb.ToString();
        }

        private static string _support(ReportData data, Localizer l)
        {
            var sb = new StringBuilder();
            _header(sb, "csv.support.header", l);
            foreach (var a in data.SupportActivations)
                _row(sb, a.At.ToString("yyyy-MM-ddTHH:mm", Inv), _trigger(a.Trigger, l));
            return sb.ToString();
        }

        private static string _readme(ReportData data, bool includeNotes, string appVersion, Localizer l)
        {
            string emotions = string.Join(", ", Enum.GetValues(typeof(EmotionType)).Cast<EmotionType>()
                .Select(e => $"{e} = {l.T(e.LocKey())}"));
            string games = string.Join(", ", Enum.GetValues(typeof(MinigameType)).Cast<MinigameType>()
                .Select(g => $"{g} = {l.T(g.LocKey())}"));

            string records = l.T("csv.readme.records", ("emotions", emotions),
                                 ("motives", l.T(includeNotes ? "csv.readme.motives_on" : "csv.readme.motives_off")),
                                 ("notes",   l.T(includeNotes ? "csv.readme.notes_on"   : "csv.readme.notes_off")));

            var sections = new List<string>
            {
                l.T("csv.readme.intro", ("from", data.From), ("to", data.To), ("now", DateTime.Now), ("version", appVersion)),
                records,
                l.T("csv.readme.sessions", ("games", games)),
                l.T("csv.readme.metrics"),
                l.T("csv.readme.who5"),
                l.T("csv.readme.diary_weeks")
            };
            if (includeNotes) sections.Add(l.T("csv.readme.diary"));
            sections.Add(l.T("csv.readme.support"));
            sections.Add(l.T("csv.readme.excluded", ("n", data.ExcludedPlaceholders)));
            return string.Join("\n\n", sections) + "\n";
        }

        // ── Helpers ────────────────────────────────────────────────────

        private static IEnumerable<MinigameSession> _orderedSessions(ReportInput input)
            => (input.Sessions ?? new List<MinigameSession>()).OrderBy(s => s.StartTime);

        private static string _valence(Valence v, Localizer l)
            => l.T(v == Valence.Pleasant ? "csv.code.pleasant" : v == Valence.Unpleasant ? "csv.code.unpleasant" : "csv.code.mixed");

        /// <summary>Motivo del aviso de apoyo (NotificationCenter lo guarda en español).</summary>
        private static string _trigger(string trigger, Localizer l)
            => trigger == "animo_bajo_3_dias" ? l.T("csv.trigger.low_mood") : trigger == "who5_bajo" ? l.T("csv.trigger.low_who5") : trigger;

        private static void _header(StringBuilder sb, string key, Localizer l) => _row(sb, l.T(key).Split(','));

        private static string _opt(int? v) => v.HasValue ? v.Value.ToString(Inv) : string.Empty;

        private static string _opt(float? v) => v.HasValue ? v.Value.ToString("0.##", Inv) : string.Empty;

        private static void _row(StringBuilder sb, params string[] fields)
        {
            for (int i = 0; i < fields.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Escape(fields[i]));
            }
            sb.Append("\r\n");
        }

        /// <summary>Entre comillas si contiene coma, comillas o saltos de línea (RFC 4180).</summary>
        public static string Escape(string field)
        {
            if (string.IsNullOrEmpty(field)) return string.Empty;
            bool quote = field.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
            string escaped = field.Replace("\"", "\"\"");
            return quote ? $"\"{escaped}\"" : escaped;
        }
    }
}
