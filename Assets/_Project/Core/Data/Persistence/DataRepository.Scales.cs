using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Data.Models;
using Lutra.Core.Systems;

namespace Lutra.Core.Data.Persistence
{
    /// <summary>DataRepository · escalas validadas (who-5).</summary>
    public partial class DataRepository
    {
        public async Task SaveScaleResponse(ScaleResponse response, bool sync = true)
        {
            try
            {
                if (string.IsNullOrEmpty(response.RemoteId)) response.RemoteId = CloudSync.NewRemoteId();
                await _db.InsertAsync(response);
                if (sync) CloudSync.PushScaleResponse(response);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] SaveScaleResponse: {ex.Message}");
                throw;
            }
        }

        /// <summary>Último envío de la escala; null si nunca se ha respondido.</summary>
        public async Task<ScaleResponse> GetLastScaleResponse(ScaleType scale)
        {
            try
            {
                return await _db.Table<ScaleResponse>()
                    .Where(r => r.Scale == scale)
                    .OrderByDescending(r => r.CompletedAt)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetLastScaleResponse: {ex.Message}");
                return null;
            }
        }

        /// <summary>Envíos de la escala dentro del rango, más antiguos primero (para gráficos e informe).</summary>
        public async Task<List<ScaleResponse>> GetScaleResponsesForPeriod(ScaleType scale, DateTime from, DateTime to)
        {
            try
            {
                return await _db.Table<ScaleResponse>()
                    .Where(r => r.Scale == scale && r.CompletedAt >= from && r.CompletedAt <= to)
                    .OrderBy(r => r.CompletedAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetScaleResponsesForPeriod: {ex.Message}");
                return new List<ScaleResponse>();
            }
        }

        /// <summary>Todos los envíos de todas las escalas (para la sincronización).</summary>
        public async Task<List<ScaleResponse>> GetAllScaleResponses()
        {
            try
            {
                return await _db.Table<ScaleResponse>().ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetAllScaleResponses: {ex.Message}");
                return new List<ScaleResponse>();
            }
        }
    }
}
