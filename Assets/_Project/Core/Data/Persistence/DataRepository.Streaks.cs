using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Data.Models;

namespace Lutra.Core.Data.Persistence
{
    /// <summary>DataRepository · rachas.</summary>
    public partial class DataRepository
    {
        /// <summary>
        /// Calcula la racha actual usando solo fechas distintas (sin cargar objetos completos).
        /// La racha se mantiene si el último registro es de hoy o de ayer.
        /// </summary>
        public async Task<int> GetCurrentStreak()
        {
            try
            {
                var dates = await _getDistinctDates(descending: true);

                if (dates.Count == 0) return 0;

                var today     = DateTime.Today;
                var yesterday = today.AddDays(-1);

                if (dates[0] != today && dates[0] != yesterday) return 0;

                int streak = 1;
                for (int i = 1; i < dates.Count; i++)
                {
                    if ((dates[i - 1] - dates[i]).Days == 1)
                        streak++;
                    else
                        break;
                }
                return streak;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetCurrentStreak: {ex.Message}");
                return 0;
            }
        }

        /// <summary>Calcula la racha más larga registrada históricamente.</summary>
        public async Task<int> GetLongestStreak()
        {
            try
            {
                var dates = await _getDistinctDates(descending: false);

                if (dates.Count == 0) return 0;

                int longest = 1;
                int current = 1;

                for (int i = 1; i < dates.Count; i++)
                {
                    if ((dates[i] - dates[i - 1]).Days == 1)
                    {
                        current++;
                        if (current > longest) longest = current;
                    }
                    else
                    {
                        current = 1;
                    }
                }
                return longest;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetLongestStreak: {ex.Message}");
                return 0;
            }
        }

        public async Task<string> GetEmotionDatesDebug()
        {
            var records = await _db.Table<EmotionRecord>().ToListAsync();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Total registros: {records.Count}");
            foreach (var r in records.OrderByDescending(r => r.Timestamp))
            {
                sb.AppendLine($"ID:{r.Id} | " +
                              $"Timestamp: {r.Timestamp:yyyy-MM-dd HH:mm:ss} | " +
                              $"Source: {r.Source} | " +
                              $"Notes: {r.Notes}");
            }
            return sb.ToString();
        }

        // ── Helpers privados ───────────────────────────────────────────

        /// <summary>
        /// Devuelve fechas distintas de todos los registros emocionales.
        /// sqlite-net-pcl almacena DateTime como ticks, incompatibles con date() de SQLite,
        /// por lo que la deduplicación se hace en memoria con LINQ.
        /// </summary>
        private async Task<List<DateTime>> _getDistinctDates(bool descending)
        {
            var records = await _db.Table<EmotionRecord>().ToListAsync();
            var query = records.Select(r => r.Timestamp.Date).Distinct();
            return (descending
                ? query.OrderByDescending(d => d)
                : query.OrderBy(d => d)).ToList();
        }
    }
}
