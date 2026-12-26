using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Data.Models;
using Lutra.Core.Systems;

namespace Lutra.Core.Data.Persistence
{
    /// <summary>DataRepository · diario.</summary>
    public partial class DataRepository
    {
        public async Task<List<DiaryEntry>> GetAllDiaryEntries()
        {
            try
            {
                return await _db.Table<DiaryEntry>()
                    .OrderBy(e => e.Date)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetAllDiaryEntries: {ex.Message}");
                return new List<DiaryEntry>();
            }
        }

        public async Task SaveDiaryEntry(DiaryEntry entry, bool sync = true)
        {
            try
            {
                if (string.IsNullOrEmpty(entry.RemoteId)) entry.RemoteId = CloudSync.NewRemoteId();

                if (entry.Id == 0)
                    await _db.InsertAsync(entry);
                else
                    await _db.UpdateAsync(entry);

                if (sync) CloudSync.PushDiaryEntry(entry);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] SaveDiaryEntry: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Borra la entrada en SQLite y (con sync) en Firestore, donde queda un marcador de borrado
        /// para que la reconciliación de otros dispositivos también la elimine.
        /// </summary>
        public async Task DeleteDiaryEntry(DiaryEntry entry, bool sync = true)
        {
            try
            {
                await _db.DeleteAsync<DiaryEntry>(entry.Id);
                if (sync && !string.IsNullOrEmpty(entry.RemoteId)) CloudSync.PushDiaryDelete(entry.RemoteId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] DeleteDiaryEntry: {ex.Message}");
                throw;
            }
        }

        /// <summary>Entradas del diario dentro del rango, más antiguas primero (estadísticas e informe).</summary>
        public async Task<List<DiaryEntry>> GetDiaryEntriesForPeriod(DateTime from, DateTime to)
        {
            try
            {
                return await _db.Table<DiaryEntry>()
                    .Where(e => e.Date >= from && e.Date <= to)
                    .OrderBy(e => e.Date)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetDiaryEntriesForPeriod: {ex.Message}");
                return new List<DiaryEntry>();
            }
        }

        public async Task<List<DiaryEntry>> GetDiaryEntriesForMonth(int year, int month)
        {
            try
            {
                var startOfMonth = new DateTime(year, month, 1);
                var endOfMonth   = startOfMonth.AddMonths(1).AddTicks(-1);

                return await _db.Table<DiaryEntry>()
                    .Where(e => e.Date >= startOfMonth && e.Date <= endOfMonth)
                    .OrderBy(e => e.Date)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetDiaryEntriesForMonth: {ex.Message}");
                return new List<DiaryEntry>();
            }
        }

        public async Task<DiaryEntry> GetDiaryEntryByDate(DateTime date)
        {
            try
            {
                var day     = date.Date;
                var nextDay = day.AddDays(1);

                var results = await _db.Table<DiaryEntry>()
                    .Where(e => e.Date >= day && e.Date < nextDay)
                    .ToListAsync();

                return results.FirstOrDefault();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetDiaryEntryByDate: {ex.Message}");
                return null;
            }
        }

        public async Task<DiaryEntry> GetEntryFromOneYearAgo()
        {
            try
            {
                var targetDate = DateTime.Today.AddYears(-1);
                var from       = targetDate.AddDays(-1);
                var to         = targetDate.AddDays(1);

                var results = await _db.Table<DiaryEntry>()
                    .Where(e => e.Date >= from && e.Date <= to)
                    .OrderBy(e => e.Date)
                    .ToListAsync();

                return results.FirstOrDefault(e => e.Date == targetDate)
                    ?? results.FirstOrDefault();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetEntryFromOneYearAgo: {ex.Message}");
                return null;
            }
        }
    }
}
