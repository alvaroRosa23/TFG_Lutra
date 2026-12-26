using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Data.Models;
using Lutra.Core.Data.Persistence;
using Lutra.Core.Localization;
using Lutra.Core.Systems;

namespace Lutra.Features.Charts
{
    /// <summary>
    /// Reúne desde DataRepository todo lo que necesita ReportCalculator para un periodo y lo calcula.
    /// Punto de entrada único para la pantalla de Estadísticas y el informe profesional.
    /// </summary>
    public static class ReportDataLoader
    {
        private static readonly Dictionary<string, DiaryLexicon> _lexicons = new Dictionary<string, DiaryLexicon>();

        /// <summary>Diccionario del diario en un idioma (Assets/Resources/DiaryLexicon_{idioma}.txt), cargado una sola vez.</summary>
        private static DiaryLexicon _lexicon(string language)
        {
            if (_lexicons.TryGetValue(language, out var lexicon)) return lexicon;

            string resource = $"DiaryLexicon_{language}";
            var    asset    = Resources.Load<TextAsset>(resource);
            if (asset == null)
                Debug.LogWarning($"[ReportDataLoader] No se encontró Resources/{resource}: sin análisis de lenguaje.");
            return _lexicons[language] = DiaryLexicon.Parse(asset != null ? asset.text : string.Empty);
        }

        /// <summary>
        /// Calcula el informe del periodo [from, to]. El periodo anterior para comparar tiene la misma
        /// duración y termina justo antes de <paramref name="from"/>.
        /// </summary>
        public static async Task<ReportData> LoadAsync(DateTime from, DateTime to,
                                                       int minMotiveOccurrences = ReportCalculator.MinMotiveOccurrences)
        {
            var input = await BuildInputAsync(from, to);
            input.MinMotiveOccurrences = minMotiveOccurrences;
            return ReportCalculator.Calculate(input);
        }

        /// <summary>Datos de entrada del periodo (también los usa la exportación para los CSV y las notas).</summary>
        public static async Task<ReportInput> BuildInputAsync(DateTime from, DateTime to)
        {
            var repo    = ServiceLocator.Get<DataRepository>();
            var profile = await repo.GetUserProfile();

            // "Todo": desde el alta del perfil
            if (from.Year < 2000 && profile != null && profile.CreationDate.Year >= 2000)
                from = profile.CreationDate.Date;

            TimeSpan length       = to - from;
            DateTime previousTo   = from.AddTicks(-1);
            DateTime previousFrom = from.Year >= 2000 ? from - length : from;

            var input = new ReportInput
            {
                From                 = from,
                To                   = to,
                Today                = DateTime.Today,
                ProfileCreatedAt     = profile?.CreationDate,
                Records              = await repo.GetEmotionsForPeriod(from, to),
                PreviousRecords      = from.Year >= 2000
                                       ? await repo.GetUserEmotionsForPeriod(previousFrom, previousTo)
                                       : new List<EmotionRecord>(),
                Sessions             = await repo.GetSessionsForPeriod(from, to),
                DiaryEntries         = await repo.GetDiaryEntriesForPeriod(from, to),
                Who5Responses        = await repo.GetScaleResponsesForPeriod(ScaleType.Who5, DateTime.MinValue, to),
                SupportNotifications = await repo.GetNotificationsOfTypeForPeriod(NotificationType.Support, from, to),
                DiaryAnalysisEnabled = ConsentGate.IsDiaryAnalysisEnabled(profile),
                Lexicon              = _lexicon(Languages.Spanish),
                LexiconEn            = _lexicon(Languages.English)
            };

            if (ServiceLocator.TryGet<StreakManager>(out var streaks))
            {
                input.CurrentStreak = await streaks.GetCurrentStreak();
                input.LongestStreak = await streaks.GetLongestStreak();
            }

            return input;
        }
    }
}
