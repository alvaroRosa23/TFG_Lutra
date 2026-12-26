using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Data.Models;
using Lutra.Core.Systems;

namespace Lutra.Core.Data.Persistence
{
    /// <summary>DataRepository · emociones.</summary>
    public partial class DataRepository
    {
        public async Task SaveEmotion(EmotionRecord record, bool sync = true)
        {
            try
            {
                if (string.IsNullOrEmpty(record.RemoteId)) record.RemoteId = CloudSync.NewRemoteId();
                await _db.InsertAsync(record);
                if (sync) CloudSync.PushEmotion(record);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] SaveEmotion: {ex.Message}");
                throw;
            }
        }

        /// <summary>Devuelve los registros emocionales dentro de un rango de fechas.</summary>
        public async Task<List<EmotionRecord>> GetEmotionsForPeriod(DateTime from, DateTime to)
        {
            try
            {
                return await _db.Table<EmotionRecord>()
                    .Where(r => r.Timestamp >= from && r.Timestamp <= to)
                    .OrderByDescending(r => r.Timestamp)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetEmotionsForPeriod: {ex.Message}");
                return new List<EmotionRecord>();
            }
        }

        /// <summary>
        /// Registros del usuario dentro de un rango de fechas, sin los placeholders restaurados
        /// desde Firestore. Es la consulta que deben usar estadísticas e informes.
        /// </summary>
        public async Task<List<EmotionRecord>> GetUserEmotionsForPeriod(DateTime from, DateTime to)
        {
            try
            {
                return await _db.Table<EmotionRecord>()
                    .Where(r => r.Timestamp >= from && r.Timestamp <= to && r.Source == RecordSource.User)
                    .OrderByDescending(r => r.Timestamp)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetUserEmotionsForPeriod: {ex.Message}");
                return new List<EmotionRecord>();
            }
        }

        /// <summary>
        /// Dato de ánimo (1-5) más reciente anterior a <paramref name="before"/>: el último check-in
        /// del usuario o la última valoración post-partida, el que sea más reciente. null si no hay ninguno.
        /// Se usa como ánimo previo de un minijuego (no se pregunta al empezar).
        /// </summary>
        public async Task<(int mood, DateTime recordedAt)?> GetLatestMood(DateTime before)
        {
            try
            {
                var record = await _db.Table<EmotionRecord>()
                    .Where(r => r.Source == RecordSource.User && r.MoodLevel > 0 && r.Timestamp <= before)
                    .OrderByDescending(r => r.Timestamp)
                    .FirstOrDefaultAsync();

                var session = await _db.Table<MinigameSession>()
                    .Where(s => s.MoodAfter != null && s.StartTime <= before)
                    .OrderByDescending(s => s.StartTime)
                    .FirstOrDefaultAsync();

                // La valoración post-partida se hace al terminar: su momento es inicio + duración
                DateTime? sessionAt = session != null
                    ? session.StartTime.AddSeconds(session.DurationSeconds)
                    : (DateTime?)null;

                if (session != null && (record == null || sessionAt.Value > record.Timestamp))
                    return (session.MoodAfter.Value, sessionAt.Value);

                if (record != null)
                    return (record.MoodLevel, record.Timestamp);

                return null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetLatestMood: {ex.Message}");
                return null;
            }
        }

        /// <summary>Devuelve el registro emocional más reciente del día actual. Puede ser null.</summary>
        public async Task<EmotionRecord> GetTodayEmotion()
        {
            try
            {
                var startOfDay = DateTime.Today;
                var endOfDay   = startOfDay.AddDays(1).AddTicks(-1);

                var results = await _db.Table<EmotionRecord>()
                    .Where(r => r.Timestamp >= startOfDay && r.Timestamp <= endOfDay)
                    .OrderByDescending(r => r.Timestamp)
                    .ToListAsync();

                return results.FirstOrDefault();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetTodayEmotion: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Check-in del día de hoy (IsMorningCheck), el más reciente si hubiera varios; null si no
        /// lo hay. A diferencia de GetTodayEmotion, ignora los registros "del momento": editar el
        /// check-in de hoy o saber si ya se hizo nunca debe tomar uno de esos.
        /// </summary>
        public async Task<EmotionRecord> GetTodayDayCheck()
        {
            try
            {
                var startOfDay = DateTime.Today;
                var endOfDay   = startOfDay.AddDays(1).AddTicks(-1);

                var results = await _db.Table<EmotionRecord>()
                    .Where(r => r.Timestamp >= startOfDay && r.Timestamp <= endOfDay && r.IsMorningCheck)
                    .OrderByDescending(r => r.Timestamp)
                    .ToListAsync();

                return results.FirstOrDefault();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetTodayDayCheck: {ex.Message}");
                return null;
            }
        }

        public async Task<EmotionRecord> GetLastEmotion()
        {
            try
            {
                var results = await _db.Table<EmotionRecord>()
                    .OrderByDescending(r => r.Timestamp)
                    .ToListAsync();

                var todayReal = results.FirstOrDefault(r =>
                    r.Timestamp.Date == DateTime.Today &&
                    r.Source == RecordSource.User);

                if (todayReal != null) return todayReal;

                var anyReal = results.FirstOrDefault(r => r.Source == RecordSource.User);

                if (anyReal != null) return anyReal;

                return results.FirstOrDefault();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetLastEmotion: {ex.Message}");
                return null;
            }
        }

        public async Task UpdateEmotion(EmotionRecord record, bool sync = true)
        {
            try
            {
                if (string.IsNullOrEmpty(record.RemoteId)) record.RemoteId = CloudSync.NewRemoteId();
                await _db.UpdateAsync(record);
                if (sync) CloudSync.PushEmotion(record);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] UpdateEmotion: {ex.Message}");
            }
        }

        public async Task<List<EmotionRecord>> GetAllEmotions()
        {
            try
            {
                return await _db.Table<EmotionRecord>().ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetAllEmotions: {ex.Message}");
                return new List<EmotionRecord>();
            }
        }

        /// <summary>Borra un registro solo en local (lo usa la sincronización para los placeholders).</summary>
        public async Task DeleteEmotion(EmotionRecord record)
        {
            try
            {
                await _db.DeleteAsync(record);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] DeleteEmotion: {ex.Message}");
            }
        }

        public async Task<int> GetTotalCheckIns()
        {
            try
            {
                return await _db.Table<EmotionRecord>().CountAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetTotalCheckIns: {ex.Message}");
                return 0;
            }
        }

        /// <summary>Devuelve todas las fechas (sin hora) con al menos un registro emocional.</summary>
        public async Task<List<DateTime>> GetAllEmotionDates()
        {
            try
            {
                var records = await _db.Table<EmotionRecord>().ToListAsync();
                return records
                    .Select(r => r.Timestamp.Date)
                    .Distinct()
                    .OrderByDescending(d => d)
                    .ToList();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetAllEmotionDates: {ex.Message}");
                return new List<DateTime>();
            }
        }
    }
}
