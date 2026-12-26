using System;
using System.Collections.Generic;
using System.Linq;
using Lutra.Core.Data.Models;
using Lutra.Core.Localization;

namespace Lutra.Features.Charts
{
    /// <summary>Datos de cabecera y opciones del informe PDF.</summary>
    public class ReportPdfOptions
    {
        public string    PatientName;
        public DateTime? DateOfBirth;
        public DateTime? ProfileCreatedAt;
        public bool      IncludeNotes;
        public DateTime  GeneratedAt = DateTime.Now;
        public string    AppVersion  = "";
        /// <summary>Idioma del informe; null = el de la app.</summary>
        public Localizer Texts;
    }

    /// <summary>
    /// Maqueta el informe profesional en PDF (estructura de docs/PROFESSIONAL_REPORT.md §4.3) a partir
    /// de ReportData: las mismas cifras que la pantalla de Estadísticas. Cada cifra lleva su n y cada
    /// sección su nivel de evidencia (A validado · B autoinforme · C exploratorio).
    /// Clase pura (sin Unity), con tests.
    /// </summary>
    public class ReportPdfBuilder
    {
        // ── Página ─────────────────────────────────────────────────────

        private const float Left   = 50f;
        private const float Right  = PdfDocumentWriter.PageWidth - 50f;
        private const float Top    = 60f;
        private const float Bottom = PdfDocumentWriter.PageHeight - 60f;
        private const float Width  = Right - Left;

        private const float BodySize  = 9.5f;
        private const float SmallSize = 8f;

        private static readonly int EmotionCount = Enum.GetValues(typeof(EmotionType)).Length;

        private readonly PdfDocumentWriter _pdf = new PdfDocumentWriter();
        private readonly ReportInput       _input;
        private readonly ReportData        _data;
        private readonly ReportPdfOptions  _options;
        private readonly Localizer         _l;   // idioma del informe, que puede no ser el de la app
        private float _y;

        private ReportPdfBuilder(ReportInput input, ReportData data, ReportPdfOptions options)
        {
            _input   = input;
            _data    = data;
            _options = options ?? new ReportPdfOptions();
            _l       = _options.Texts ?? Loc.For(Loc.Language);
        }

        public static byte[] Build(ReportInput input, ReportData data, ReportPdfOptions options)
        {
            var builder = new ReportPdfBuilder(input, data, options);
            builder._build();
            return builder._pdf.ToBytes(builder._t("report.title"));
        }

        // ══════════════════════════════════════════════════════════════

        private void _build()
        {
            _newPage();
            _cover();
            _summary();
            _moodEvolution();
            _dynamics();
            _emotionProfile();
            _motives();
            _patterns();
            _who5();
            _minigames();
            _diary();
            _adherence();
            if (_options.IncludeNotes) _notes();
            _methodology();
            _glossary();
            _footers();
        }

        // ── 0. Portada ─────────────────────────────────────────────────

        private void _cover()
        {
            _pdf.FillRect(Left, _y, Width, 4f, PdfColor.Accent);
            _y += 30f;
            _text(_t("report.title"), 20f, true);
            _y += 8f;
            _text(_t("report.subtitle"), 11f, false, PdfColor.Gray);
            _y += 14f;

            var rows = new List<(string, string)>
            {
                (_t("report.cover.patient"), string.IsNullOrWhiteSpace(_options.PatientName) ? "—" : _options.PatientName),
                (_t("report.cover.age"), _age()),
                (_t("report.cover.period"), _t("report.cover.range", ("from", _data.From), ("to", _data.To), ("days", _days(_data.DaysInRange)))),
                (_t("report.cover.since"), _options.ProfileCreatedAt.HasValue && _options.ProfileCreatedAt.Value.Year >= 2000
                                    ? _date(_options.ProfileCreatedAt.Value) : "—"),
                (_t("report.cover.generated"), _options.GeneratedAt.ToString("dd/MM/yyyy HH:mm", _l.Culture))
            };
            _keyValues(rows);

            _y += 6f;
            _box(_t("report.cover.disclaimer"));
            _note(_t("report.cover.levels"));
        }

        // ── 1. Resumen ─────────────────────────────────────────────────

        private void _summary()
        {
            _heading(_t("report.h.summary"));
            var m = _data.Mood;
            var lastWho5 = _data.Who5.LastOrDefault();
            var best = _data.Minigames.ByGame.Where(g => g.MeanDelta.HasValue).OrderByDescending(g => g.MeanDelta.Value).FirstOrDefault();

            _keyValues(new List<(string, string)>
            {
                (_t("report.summary.consistency"), _data.Adherence.Pct.HasValue
                    ? _t("report.summary.consistency_value", ("done", _data.Adherence.DaysWithCheckIn), ("days", _days(_data.Adherence.DaysInRange)), ("pct", _pct(_n0(_data.Adherence.Pct.Value)))) : "—"),
                (_t("report.summary.mean"), m.Mean.HasValue
                    ? _t("report.summary.mean_value", ("mean", m.Mean.Value), ("days", _days(m.N))) +
                      (m.ChangeVsPrevious.HasValue ? " · " + _t("report.summary.mean_change", ("change", _signed(m.ChangeVsPrevious.Value))) : "")
                    : _t("report.no_data_n", ("n", m.N))),
                (_t("report.summary.good_bad"), m.PctGoodDays.HasValue ? $"{_pct(_n0(m.PctGoodDays.Value))} (≥ 4) · {_pct(_n0(m.PctBadDays.Value))} (≤ 2)" : "—"),
                (_t("report.summary.emotion"), _data.Emotions.MostFrequent.HasValue
                    ? _t("report.summary.emotion_value", ("emotion", _name(_data.Emotions.MostFrequent.Value)),
                         ("n", _data.Emotions.Counts[_data.Emotions.MostFrequent.Value]), ("total", _data.Emotions.Total)) : "—"),
                (_t("report.summary.last_who5"), lastWho5 != null
                    ? $"{lastWho5.Score} / 100 ({_date(lastWho5.CompletedAt)})" +
                      (lastWho5.ChangeVsPrevious.HasValue ? " · " + _t("report.summary.who5_change", ("change", _signedInt(lastWho5.ChangeVsPrevious.Value))) : "") : _t("report.summary.no_who5")),
                (_t("report.summary.best_game"), best != null
                    ? _t("report.summary.best_value", ("game", _name(best.Type)), ("change", _signed(best.MeanDelta.Value)), ("n", best.ValidSessions))
                    : _t("report.no_data"))
            });

            _subheading(_t("report.flags.title"));
            var flags = _attentionFlags();
            if (flags.Count == 0) _paragraph(_t("report.flags.none"));
            else foreach (string flag in flags) _bullet(flag, PdfColor.Warning);
        }

        private List<string> _attentionFlags()
        {
            var flags = new List<string>();
            foreach (var run in _lowMoodRuns())
                flags.Add(_t("report.flags.low_mood", ("n", run.days), ("date", run.start)));
            foreach (var p in _data.Who5)
            {
                if (p.ProbableDepression) flags.Add(_t("report.flags.who5_28", ("score", p.Score), ("date", p.CompletedAt)));
                else if (p.LowWellBeing)  flags.Add(_t("report.flags.who5_50", ("score", p.Score), ("date", p.CompletedAt)));
                if (p.RelevantChange)     flags.Add(_t("report.flags.who5_change", ("change", _signedInt(p.ChangeVsPrevious.Value)), ("date", p.CompletedAt)));
            }
            foreach (var a in _data.SupportActivations)
                flags.Add(_t("report.flags.support", ("date", a.At), ("reason", _triggerText(a.Trigger))));
            return flags;
        }

        private List<(DateTime start, int days)> _lowMoodRuns()
        {
            var runs = new List<(DateTime, int)>();
            DateTime? start = null; DateTime last = default; int length = 0;
            foreach (var d in _data.Mood.Daily)
            {
                bool low = d.Mood <= 2;
                bool consecutive = start.HasValue && (d.Date - last).Days == 1;
                if (low && consecutive) length++;
                else
                {
                    if (start.HasValue && length >= 3) runs.Add((start.Value, length));
                    start = low ? d.Date : (DateTime?)null;
                    length = low ? 1 : 0;
                }
                last = d.Date;
            }
            if (start.HasValue && length >= 3) runs.Add((start.Value, length));
            return runs;
        }

        // ── 2. Evolución del ánimo ─────────────────────────────────────

        private void _moodEvolution()
        {
            _heading(_t("report.h.mood"), "B");
            var m = _data.Mood;
            if (m.N == 0) { _paragraph(_t("report.mood.empty")); return; }

            DateTime first = _data.From;
            var points  = m.Daily.Select(d => ((float)(d.Date - first).TotalDays, (float)d.Mood)).ToList();
            var average = m.Daily.Select(d => ((float)(d.Date - first).TotalDays, d.MovingAverage7)).ToList();
            _chart(points, average, Math.Max(1f, (float)(_data.To - first).TotalDays), 1f, 5f,
                   new[] { 1f, 2f, 3f, 4f, 5f }, _date(_data.From), _date(_data.To),
                   _t("report.mood.chart"));

            _keyValues(new List<(string, string)>
            {
                (_t("report.mood.sd"), m.StdDev.HasValue ? _n2(m.StdDev.Value) : _t("report.min_7_days")),
                (_t("report.mood.trend"), m.SlopePerWeek.HasValue ? _t("report.mood.trend_value", ("change", _signed(m.SlopePerWeek.Value))) : _t("report.min_7_days")),
                (_t("report.mood.previous"), m.PreviousMean.HasValue ? _n2(m.PreviousMean.Value) : "—"),
                (_t("report.mood.intraday"), m.IntradayDelta.HasValue ? $"{_signed(m.IntradayDelta.Value)} (n = {m.IntradayPairs})" : _t("report.mood.intraday_min", ("n", m.IntradayPairs)))
            });

            var weeks = m.Daily.GroupBy(d => ReportCalculator.WeekStart(d.Date)).OrderBy(g => g.Key)
                .Select(g =>
                {
                    var values = g.Select(d => (double)d.Mood).ToList();
                    double mean = values.Average();
                    string sd = values.Count > 1 ? _n2((float)Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / (values.Count - 1))) : "—";
                    return new[] { _t("report.week_of", ("date", g.Key)), _n2((float)mean), sd, values.Count.ToString() };
                }).ToList();
            _table(new[] { _t("report.col.week"), _t("report.col.mean"), _t("report.col.sd"), "n" }, new[] { 0.55f, 0.15f, 0.15f, 0.15f }, weeks);
        }

        // ── 3. Dinámica ────────────────────────────────────────────────

        private void _dynamics()
        {
            _heading(_t("report.h.dynamics"), "B");
            var d = _data.Dynamics;
            _table(new[] { _t("report.col.indicator"), _t("report.col.period"), _t("report.col.previous") }, new[] { 0.5f, 0.25f, 0.25f }, new List<string[]>
            {
                new[] { _t("report.dynamics.mssd"), _opt2(d.Mssd), _opt2(d.PreviousMssd) },
                new[] { _t("report.dynamics.inertia"), _opt2(d.Inertia), _opt2(d.PreviousInertia) },
                new[] { _t("report.dynamics.pairs"), d.ConsecutivePairs.ToString(), d.PreviousConsecutivePairs.ToString() }
            });
            _note(_t("report.dynamics.note"));
        }

        // ── 4. Perfil emocional ────────────────────────────────────────

        private void _emotionProfile()
        {
            _heading(_t("report.h.emotions"), "B");
            var e = _data.Emotions;
            if (e.Total == 0) { _paragraph(_t("report.emotions.empty")); return; }

            var rows = e.Counts.OrderByDescending(kv => kv.Value)
                .Select(kv => new[] { _name(kv.Key), kv.Value.ToString(), _pct(_n0(100f * kv.Value / e.Total)),
                                      _t(kv.Key.QuadrantOf().LocKey()) }).ToList();
            _table(new[] { _t("report.col.emotion"), "n", "%", _t("report.col.quadrant") }, new[] { 0.35f, 0.15f, 0.15f, 0.35f }, rows);

            _keyValues(new List<(string, string)>
            {
                (_t("report.emotions.valence"), e.PctPleasant.HasValue
                    ? _t("report.emotions.valence_value", ("pleasant", _pct(_n0(e.PctPleasant.Value))),
                         ("unpleasant", _pct(_n0(e.PctUnpleasant.Value))), ("mixed", _pct(_n0(e.PctMixed.Value)))) : _t("report.emotions.min_5")),
                (_t("report.emotions.diversity"), e.Emodiversity.HasValue ? _n2(e.Emodiversity.Value) : _t("report.emotions.min_10")),
                (_t("report.emotions.distinct"), _t("report.emotions.distinct_value", ("n", e.DistinctEmotions), ("total", EmotionCount)))
            });
            _note(_t("report.emotions.note"));
        }

        // ── 5. Motivos ─────────────────────────────────────────────────

        private void _motives()
        {
            _heading(_t("report.h.motives"), "B");
            if (_data.Motives.Count == 0) { _paragraph(_t("report.motives.empty")); return; }

            var rows = _data.Motives.Select(m => new[]
            {
                MotiveTags.DisplayName(m.Key, _l), m.Count.ToString(), _pct(_n0(m.Pct)), _n2(m.MeanMoodWith),
                _opt2(m.MeanMoodWithout), m.Difference.HasValue ? _signed(m.Difference.Value) : "—",
                _name(m.MostFrequentEmotion)
            }).ToList();
            _table(new[] { _t("report.col.motive"), "n", "%", _t("report.col.mood_with"), _t("report.col.mood_without"),
                          _t("report.col.diff"), _t("report.col.frequent") },
                   new[] { 0.2f, 0.08f, 0.1f, 0.13f, 0.13f, 0.1f, 0.26f }, rows);
            _note(_t("report.motives.note"));
        }

        // ── 6. Patrones temporales ─────────────────────────────────────

        private void _patterns()
        {
            _heading(_t("report.h.patterns"), "B");
            string[] days = _t("format.weekdays").Split(',');
            var p = _data.Patterns;
            var rows = Enumerable.Range(0, 7).Select(i => new[]
            {
                days[i], p.MeanMoodByWeekday[i].HasValue ? _n2(p.MeanMoodByWeekday[i].Value) : "—", p.DayCheckInsByWeekday[i].ToString()
            }).ToList();
            _table(new[] { _t("report.col.day"), _t("report.col.mood"), "n" }, new[] { 0.5f, 0.25f, 0.25f }, rows);

            int morning = Enumerable.Range(6, 6).Sum(h => p.MomentRecordsByHour[h]);
            int afternoon = Enumerable.Range(12, 8).Sum(h => p.MomentRecordsByHour[h]);
            int night = p.MomentRecordsByHour.Sum() - morning - afternoon;
            _paragraph(_t("report.patterns.moments", ("morning", morning), ("afternoon", afternoon), ("night", night)));
        }

        // ── 7. WHO-5 ───────────────────────────────────────────────────

        private void _who5()
        {
            _heading(_t("report.h.who5"), "A");
            if (_data.Who5.Count == 0) { _paragraph(_t("report.who5.empty")); return; }

            if (_data.Who5.Count >= 2)
            {
                DateTime first = _data.Who5[0].CompletedAt.Date;
                var points = _data.Who5.Select(w => ((float)(w.CompletedAt.Date - first).TotalDays, (float)w.Score)).ToList();
                _chart(points, null, Math.Max(1f, points.Last().Item1), 0f, 100f, new[] { 0f, 28f, 50f, 100f },
                       _date(first), _date(_data.Who5.Last().CompletedAt), _t("report.who5.chart"),
                       maxGap: float.MaxValue);
            }

            var rows = _data.Who5.Select(w => new[]
            {
                _date(w.CompletedAt), w.Score.ToString(), w.ChangeVsPrevious.HasValue ? _signedInt(w.ChangeVsPrevious.Value) : "—",
                string.Join(" ", w.Answers), _n0(w.DurationSeconds) + " s", w.DelayDays + " d",
                string.Join(", ", new[] { w.ProbableDepression ? "≤ 28" : w.LowWellBeing ? "≤ 50" : null,
                                          w.RelevantChange ? _t("report.who5.flag_change") : null, w.PossiblyInattentive ? "< 10 s" : null }.Where(s => s != null))
            }).ToList();
            _table(new[] { _t("report.col.date"), _t("report.col.index"), _t("report.col.change"), _t("report.col.items"),
                          _t("report.col.time"), _t("report.col.delay"), _t("report.col.flags") },
                   new[] { 0.15f, 0.1f, 0.1f, 0.17f, 0.11f, 0.11f, 0.26f }, rows);
            _note(_t("report.who5.note"));
        }

        // ── 8. Minijuegos ──────────────────────────────────────────────

        private void _minigames()
        {
            _heading(_t("report.h.games"), "B/C");
            var mg = _data.Minigames;
            if (mg.Sessions == 0) { _paragraph(_t("report.games.empty")); return; }

            _paragraph(_t("report.games.total", ("n", mg.Sessions), ("minutes", _n0(mg.TotalMinutes)), ("valid", mg.ValidSessions)));

            var rows = mg.ByGame.Select(g => new[]
            {
                _name(g.Type), g.Sessions.ToString(), _n0(g.Minutes), g.ValidSessions.ToString(),
                g.MeanDelta.HasValue ? _signed(g.MeanDelta.Value) : "—",
                g.PctImproved.HasValue ? $"{_n0(g.PctImproved.Value)}/{_n0(g.PctSame.Value)}/{_n0(g.PctWorse.Value)}" : "—"
            }).ToList();
            _table(new[] { _t("report.col.game"), _t("report.col.games"), _t("report.col.minutes"), _t("report.col.valid"),
                          _t("report.col.mood_change"), _t("report.col.better_same_worse") },
                   new[] { 0.26f, 0.12f, 0.1f, 0.12f, 0.14f, 0.26f }, rows);

            if (mg.ByEmotionBefore.Count > 0)
            {
                _subheading(_t("report.games.by_emotion"));
                _table(new[] { _t("report.col.emotion_before"), _t("report.col.valid_games"), _t("report.col.mean_change") }, new[] { 0.4f, 0.3f, 0.3f },
                       mg.ByEmotionBefore.Select(e => new[] { _name(e.EmotionBefore), e.ValidSessions.ToString(),
                                                              e.MeanDelta.HasValue ? _signed(e.MeanDelta.Value) : "—" }).ToList());
            }

            if (mg.Breathing.Count > 0)
            {
                _subheading(_t("report.games.breathing", ("game", _name(MinigameType.BreathJump))));
                _table(new[] { _t("report.col.date"), _t("report.col.bpm"), _t("report.col.ratio"), _t("report.col.cv"), _t("report.col.perfect") },
                       new[] { 0.24f, 0.18f, 0.18f, 0.2f, 0.2f },
                       mg.Breathing.Select(b => new[] { _date(b.Date), _n1(b.BreathsPerMinute), _n2(b.ExhaleInhaleRatio),
                                                        _n2(b.BreathCv), _pct(_n0(b.PctPerfect)) }).ToList());
                _note(_t("report.games.breathing_note"));
            }
            _note(_t("report.games.note"));
        }

        // ── 9. Diario ──────────────────────────────────────────────────

        private void _diary()
        {
            _heading(_t("report.h.diary"), "C");
            var d = _data.Diary;
            if (d.Entries == 0) { _paragraph(_t("report.diary.empty")); return; }

            _paragraph(_t("report.diary.total", ("entries", d.Entries), ("words", d.TotalWords),
                          ("per_entry", d.WordsPerEntry ?? 0f), ("per_week", d.EntriesPerWeek)));

            if (!d.LanguageAnalysisEnabled)
            {
                _note(_t("report.diary.off"));
                return;
            }

            _table(new[] { _t("report.col.week"), _t("report.col.entries"), _t("report.col.words"), _t("report.col.first_person"),
                          _t("report.col.negative"), _t("report.col.positive") },
                   new[] { 0.24f, 0.12f, 0.12f, 0.17f, 0.17f, 0.18f },
                   d.Weeks.Select(w => new[] { _date(w.WeekStart), w.Entries.ToString(), w.Words.ToString(),
                                               _optPct(w.PctFirstPerson), _optPct(w.PctNegative), _optPct(w.PctPositive) }).ToList());
            _note(_t("report.diary.note"));
        }

        // ── 10. Adherencia ─────────────────────────────────────────────

        private void _adherence()
        {
            _heading(_t("report.h.habits"));
            var a = _data.Adherence;
            _keyValues(new List<(string, string)>
            {
                (_t("report.habits.days"), a.Pct.HasValue ? _t("report.habits.days_value", ("done", a.DaysWithCheckIn), ("total", a.DaysInRange), ("pct", _pct(_n0(a.Pct.Value)))) : "—"),
                (_t("report.habits.streak"), _t("report.habits.streak_value", ("current", a.CurrentStreak?.ToString() ?? "—"), ("longest", a.LongestStreak?.ToString() ?? "—"))),
                (_t("report.habits.gaps"), a.Gaps.Count == 0 ? _t("report.habits.no_gaps") : string.Join("; ", a.Gaps.Select(g => $"{_date(g.Start)} ({g.Days} d)"))),
                (_t("report.habits.mood_before_gap"), a.MeanMoodBeforeGaps.HasValue
                    ? _t("report.habits.mood_before_gap_value", ("mood", a.MeanMoodBeforeGaps.Value), ("mean", _opt2(_data.Mood.Mean))) : "—"),
                (_t("report.habits.who5"), a.Who5MeanDelayDays.HasValue ? _t("report.habits.who5_value", ("n", a.Who5Completed), ("delay", a.Who5MeanDelayDays.Value)) : a.Who5Completed.ToString())
            });
            _note(_t("report.habits.note"));
        }

        // ── 11. Notas del usuario ──────────────────────────────────────

        private void _notes()
        {
            _heading(_t("report.h.notes"));
            _note(_t("report.notes.intro"));

            var notes = (_input.Records ?? new List<EmotionRecord>())
                .Where(r => r.Source == RecordSource.User && !string.IsNullOrWhiteSpace(r.Notes))
                .OrderBy(r => r.Timestamp).ToList();
            _subheading(_t("report.notes.checkins"));
            if (notes.Count == 0) _paragraph(_t("report.notes.none"));
            foreach (var r in notes)
                _paragraph(_t("report.notes.line", ("date", r.Timestamp), ("emotion", _name(r.EmotionType)), ("mood", r.MoodLevel), ("note", r.Notes)));

            _subheading(_t("report.notes.diary"));
            var entries = (_input.DiaryEntries ?? new List<DiaryEntry>()).OrderBy(e => e.Date).ToList();
            if (entries.Count == 0) _paragraph(_t("report.notes.no_entries"));
            foreach (var e in entries)
            {
                _ensure(30f);
                _text($"{_date(e.Date)} — {(string.IsNullOrWhiteSpace(e.Title) ? _t("diary.untitled") : e.Title)}", BodySize, true);
                _y += 4f;
                _paragraph(e.Content ?? string.Empty);
            }
        }

        // ── 12-13. Anexos ──────────────────────────────────────────────

        private void _methodology()
        {
            _heading(_t("report.h.method"));
            foreach (string line in new[]
            {
                _t("report.method.exclusions", ("n", _data.ExcludedPlaceholders)),
                _t("report.method.daily"),
                _t("report.method.minimums"),
                _t("report.method.previous"),
                _t("report.method.trend"),
                _t("report.method.mssd"),
                _t("report.method.emodiversity", ("total", EmotionCount)),
                _t("report.method.valid"),
                _t("report.method.references")
            }) _bullet(line, PdfColor.Black);
        }

        private void _glossary()
        {
            _heading(_t("report.h.glossary"));
            foreach (string entry in new[] { "ema", "checkin", "mssd", "inertia", "emodiversity", "who5", "valid" })
            {
                _ensure(24f);
                _text(_t($"report.glossary.{entry}.term"), BodySize, true);
                _y += 3f;
                _paragraph(_t($"report.glossary.{entry}.text"));
            }
        }

        private void _footers()
        {
            int total = _pdf.PageCount;
            for (int i = 0; i < total; i++)
            {
                _pdf.CurrentPage = i;
                float y = PdfDocumentWriter.PageHeight - 30f;
                _pdf.Line(Left, y - 12f, Right, y - 12f, 0.5f, PdfColor.LightGray);
                _pdf.Text(Left, y, _t("report.footer", ("date", _options.GeneratedAt)),
                          SmallSize, false, PdfColor.Gray);
                string page = _t("report.page", ("n", i + 1), ("total", total));
                _pdf.Text(Right - PdfDocumentWriter.TextWidth(page, SmallSize), y, page, SmallSize, false, PdfColor.Gray);
            }
            _pdf.CurrentPage = -1;
        }

        // ══════════════════════════════════════════════════════════════
        // Maquetación
        // ══════════════════════════════════════════════════════════════

        private void _newPage()
        {
            _pdf.NewPage();
            _pdf.CurrentPage = -1;
            _y = Top;
        }

        private void _ensure(float height)
        {
            if (_y + height > Bottom) _newPage();
        }

        private void _text(string text, float size, bool bold, PdfColor? color = null)
        {
            _ensure(size + 4f);
            _y += size;
            _pdf.Text(Left, _y, text, size, bold, color);
        }

        private void _heading(string text, string level = null)
        {
            _ensure(120f);   // título + algo de contenido: que no quede solo al final de la página
            _y += 18f;
            _y += 13f;
            _pdf.Text(Left, _y, text, 13f, true, PdfColor.Accent);
            if (level != null)
            {
                string badge = _t("report.level", ("level", level));
                _pdf.Text(Right - PdfDocumentWriter.TextWidth(badge, SmallSize, true), _y, badge, SmallSize, true, PdfColor.Gray);
            }
            _y += 5f;
            _pdf.Line(Left, _y, Right, _y, 0.8f, PdfColor.AccentSoft);
            _y += 8f;
        }

        private void _subheading(string text)
        {
            _ensure(30f);
            _y += 6f;
            _text(text, 10.5f, true);
            _y += 4f;
        }

        private void _paragraph(string text, float size = BodySize, PdfColor? color = null, float indent = 0f)
        {
            foreach (string line in PdfDocumentWriter.Wrap(text, size, Width - indent))
            {
                _ensure(size + 3f);
                _y += size + 2.5f;
                _pdf.Text(Left + indent, _y, line, size, false, color);
            }
            _y += 4f;
        }

        private void _note(string text) => _paragraph(text, SmallSize, PdfColor.Gray);

        private void _bullet(string text, PdfColor color)
        {
            _ensure(BodySize + 4f);
            _pdf.FillRect(Left + 2f, _y + 6.5f, 3f, 3f, color);
            _paragraph(text, BodySize, null, 12f);
            _y -= 2f;
        }

        private void _box(string text)
        {
            var lines = PdfDocumentWriter.Wrap(text, BodySize, Width - 20f);
            float height = lines.Count * (BodySize + 2.5f) + 14f;
            _ensure(height);
            _pdf.FillRect(Left, _y, Width, height, new PdfColor(0.95f, 0.96f, 0.99f));
            _pdf.FillRect(Left, _y, 3f, height, PdfColor.Accent);
            float y = _y + 7f;
            foreach (string line in lines)
            {
                y += BodySize + 2.5f;
                _pdf.Text(Left + 12f, y, line, BodySize);
            }
            _y += height + 8f;
        }

        private void _keyValues(List<(string key, string value)> rows)
        {
            const float keyWidth = 170f;
            foreach (var (key, value) in rows)
            {
                var lines = PdfDocumentWriter.Wrap(value ?? "—", BodySize, Width - keyWidth);
                _ensure(lines.Count * (BodySize + 3f) + 4f);
                _y += BodySize + 3f;
                _pdf.Text(Left, _y, key, BodySize, true, PdfColor.Gray);
                for (int i = 0; i < lines.Count; i++)
                {
                    if (i > 0) _y += BodySize + 3f;
                    _pdf.Text(Left + keyWidth, _y, lines[i], BodySize);
                }
                _y += 3f;
            }
            _y += 4f;
        }

        /// <summary>Tabla con cabecera sombreada; las celdas que no caben se recortan con "…".</summary>
        private void _table(string[] headers, float[] fractions, List<string[]> rows)
        {
            const float rowHeight = 15f;
            float[] widths = fractions.Select(f => f * Width).ToArray();

            void header()
            {
                _pdf.FillRect(Left, _y, Width, rowHeight, PdfColor.LightGray);
                float x = Left;
                for (int c = 0; c < headers.Length; c++)
                {
                    _pdf.Text(x + 4f, _y + 10.5f, _fit(headers[c], SmallSize, widths[c] - 8f, true), SmallSize, true);
                    x += widths[c];
                }
                _y += rowHeight;
            }

            _ensure(rowHeight * 2f);
            header();
            foreach (var row in rows)
            {
                if (_y + rowHeight > Bottom) { _newPage(); header(); }
                float x = Left;
                for (int c = 0; c < headers.Length && c < row.Length; c++)
                {
                    _pdf.Text(x + 4f, _y + 10.5f, _fit(row[c] ?? "", SmallSize, widths[c] - 8f), SmallSize);
                    x += widths[c];
                }
                _y += rowHeight;
                _pdf.Line(Left, _y, Right, _y, 0.4f, PdfColor.LightGray);
            }
            _y += 8f;
        }

        /// <param name="maxGap">Distancia máxima en X para unir dos puntos (en el ánimo diario, los huecos cortan la línea).</param>
        private void _chart(List<(float x, float y)> points, List<(float x, float y)> secondary, float xMax,
                            float yMin, float yMax, float[] grid, string fromLabel, string toLabel, string caption,
                            float maxGap = 1.5f)
        {
            const float height = 150f, labelWidth = 24f;
            _ensure(height + 40f);
            float top = _y + 6f, left = Left + labelWidth, width = Width - labelWidth;

            (float, float) map(float x, float y) =>
                (left + 6f + x / xMax * (width - 12f), top + height - 6f - (y - yMin) / (yMax - yMin) * (height - 12f));

            _pdf.StrokeRect(left, top, width, height, 0.6f, PdfColor.LightGray);
            foreach (float g in grid)
            {
                var (_, gy) = map(0, g);
                _pdf.Line(left, gy, left + width, gy, 0.4f, PdfColor.LightGray);
                string label = g.ToString("0", _l.Culture);
                _pdf.Text(left - 4f - PdfDocumentWriter.TextWidth(label, SmallSize), gy + 3f, label, SmallSize, false, PdfColor.Gray);
            }

            // Media móvil cortada en los huecos mayores que su ventana (no unir periodos sin datos)
            if (secondary != null && secondary.Count > 1)
            {
                var soft = new List<(float, float)>();
                for (int i = 0; i < secondary.Count; i++)
                {
                    if (i > 0 && secondary[i].x - secondary[i - 1].x > ReportCalculator.MovingAverageWindowDays)
                    {
                        if (soft.Count > 1) _pdf.Polyline(soft, 2f, PdfColor.AccentSoft);
                        soft.Clear();
                    }
                    soft.Add(map(secondary[i].x, secondary[i].y));
                }
                if (soft.Count > 1) _pdf.Polyline(soft, 2f, PdfColor.AccentSoft);
            }

            // Línea principal cortada en los huecos (más de 1 unidad entre puntos)
            var segment = new List<(float, float)>();
            for (int i = 0; i < points.Count; i++)
            {
                if (i > 0 && points[i].x - points[i - 1].x > maxGap)
                {
                    _pdf.Polyline(segment, 1.2f, PdfColor.Accent);
                    segment.Clear();
                }
                segment.Add(map(points[i].x, points[i].y));
            }
            _pdf.Polyline(segment, 1.2f, PdfColor.Accent);
            foreach (var p in points)
            {
                var (px, py) = map(p.x, p.y);
                _pdf.FillRect(px - 2f, py - 2f, 4f, 4f, PdfColor.Accent);
            }

            _y = top + height + 10f;
            _pdf.Text(left, _y, fromLabel, SmallSize, false, PdfColor.Gray);
            _pdf.Text(left + width - PdfDocumentWriter.TextWidth(toLabel, SmallSize), _y, toLabel, SmallSize, false, PdfColor.Gray);
            _y += 4f;
            _note(caption);
        }

        // ── Formato ────────────────────────────────────────────────────

        private string _t(string key, params (string name, object value)[] args) => _l.T(key, args);

        private string _name(EmotionType emotion) => _t(emotion.LocKey());
        private string _name(MinigameType game)   => _t(game.LocKey());
        private string _days(int n)               => _l.Plural("units.days", n);

        /// <summary>"12 %" en español, "12%" en inglés.</summary>
        private string _pct(string number) => _t("report.pct", ("v", number));

        private static string _fit(string text, float size, float maxWidth, bool bold = false)
        {
            if (PdfDocumentWriter.TextWidth(text, size, bold) <= maxWidth) return text;
            while (text.Length > 1 && PdfDocumentWriter.TextWidth(text + "…", size, bold) > maxWidth)
                text = text.Substring(0, text.Length - 1);
            return text + "…";
        }

        private string _age()
        {
            if (!_options.DateOfBirth.HasValue || _options.DateOfBirth.Value.Year < 1900) return "—";
            DateTime dob = _options.DateOfBirth.Value.Date, today = _options.GeneratedAt.Date;
            int age = today.Year - dob.Year;
            if (dob > today.AddYears(-age)) age--;
            return _l.Plural("units.years", age);
        }

        private string _triggerText(string trigger)
            => trigger == "who5_bajo" ? "WHO-5 ≤ 28" : trigger == "animo_bajo_3_dias" ? _t("report.trigger.low_mood") : trigger;

        private string _date(DateTime d) => d.ToString("dd/MM/yyyy", _l.Culture);
        private string _n0(float v) => v.ToString("0", _l.Culture);
        private string _n1(float v) => v.ToString("0.0", _l.Culture);
        private string _n2(float v) => v.ToString("0.00", _l.Culture);
        private string _opt2(float? v) => v.HasValue ? _n2(v.Value) : "—";
        private string _optPct(float? v) => v.HasValue ? _pct(_n1(v.Value)) : "—";
        private string _signed(float v) => (v > 0 ? "+" : "") + _n2(v);
        private static string _signedInt(int v) => (v > 0 ? "+" : "") + v;
    }
}
