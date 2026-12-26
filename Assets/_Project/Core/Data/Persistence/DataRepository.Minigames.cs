using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Data.Models;
using Lutra.Core.Systems;

namespace Lutra.Core.Data.Persistence
{
    /// <summary>DataRepository · minijuegos.</summary>
    public partial class DataRepository
    {
        public async Task SaveMinigameSession(MinigameSession session, bool sync = true)
        {
            try
            {
                if (string.IsNullOrEmpty(session.RemoteId)) session.RemoteId = CloudSync.NewRemoteId();
                await _db.InsertAsync(session);
                if (sync) CloudSync.PushMinigameSession(session);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] SaveMinigameSession: {ex.Message}");
                throw;
            }
        }

        public async Task<List<MinigameSession>> GetAllMinigameSessions()
        {
            try
            {
                return await _db.Table<MinigameSession>().ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetAllMinigameSessions: {ex.Message}");
                return new List<MinigameSession>();
            }
        }

        public async Task<List<MinigameSession>> GetSessionsForMinigame(MinigameType type)
        {
            try
            {
                return await _db.Table<MinigameSession>()
                    .Where(s => s.MinigameId == type)
                    .OrderByDescending(s => s.StartTime)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetSessionsForMinigame: {ex.Message}");
                return new List<MinigameSession>();
            }
        }

        /// <summary>Partidas de todos los minijuegos que empezaron dentro del rango, más recientes primero.</summary>
        public async Task<List<MinigameSession>> GetSessionsForPeriod(DateTime from, DateTime to)
        {
            try
            {
                return await _db.Table<MinigameSession>()
                    .Where(s => s.StartTime >= from && s.StartTime <= to)
                    .OrderByDescending(s => s.StartTime)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetSessionsForPeriod: {ex.Message}");
                return new List<MinigameSession>();
            }
        }

        /// <summary>Actualiza una sesión ya guardada (p.ej. la emoción o el ánimo post-juego).</summary>
        public async Task UpdateMinigameSession(MinigameSession session, bool sync = true)
        {
            try
            {
                if (string.IsNullOrEmpty(session.RemoteId)) session.RemoteId = CloudSync.NewRemoteId();
                await _db.UpdateAsync(session);
                if (sync) CloudSync.PushMinigameSession(session);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] UpdateMinigameSession: {ex.Message}");
                throw;
            }
        }

        /// <summary>Mejor RelaxationScore (0-1) histórico de un minijuego; null si nunca se ha jugado.</summary>
        public async Task<float?> GetBestRelaxationScore(MinigameType type)
        {
            try
            {
                var sessions = await GetSessionsForMinigame(type);
                if (sessions == null || sessions.Count == 0) return null;

                float best = 0f;
                foreach (var session in sessions)
                    if (session.RelaxationScore > best) best = session.RelaxationScore;

                return best;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetBestRelaxationScore: {ex.Message}");
                return null;
            }
        }

        /// <summary>Mejor valor histórico de una métrica (Metrics/MetricsJson) para un minijuego.</summary>
        public async Task<float> GetBestMetric(MinigameType type, string metricKey)
        {
            try
            {
                var sessions = await GetSessionsForMinigame(type);
                float best = 0f;

                foreach (var session in sessions)
                {
                    var metrics = session.Metrics;
                    if (metrics != null && metrics.TryGetValue(metricKey, out float value) && value > best)
                        best = value;
                }

                return best;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetBestMetric: {ex.Message}");
                return 0f;
            }
        }
    }
}
