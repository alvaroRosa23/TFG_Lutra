using System;
using System.Threading.Tasks;
using SQLite;
using UnityEngine;
using Lutra.Core.Architecture;
using Lutra.Core.Data.Models;

namespace Lutra.Core.Data.Persistence
{
    /// <summary>
    /// Capa de acceso a datos. Usa directamente la API async de SQLiteAsyncConnection
    /// para evitar bloquear el hilo principal de Unity.
    ///
    /// Dependencia: DatabaseManager registrado en ServiceLocator antes de llamar a Initialize().
    ///
    /// Cada escritura se sube sola a Firestore (CloudSync.Push*). sync: false solo lo usa la
    /// propia sincronización al guardar datos que vienen de Firestore.
    /// </summary>
    public partial class DataRepository : IService
    {
        private SQLiteAsyncConnection _db;

        public void Initialize()
        {
            _db = ServiceLocator.Get<DatabaseManager>().GetConnection();
        }

        // ══════════════════════════════════════════════════════════════
        // ADMINISTRACIÓN
        // ══════════════════════════════════════════════════════════════

        public async Task DeleteAllData()
        {
            try
            {
                await _db.DeleteAllAsync<EmotionRecord>();
                await _db.DeleteAllAsync<MinigameSession>();
                await _db.DeleteAllAsync<DiaryEntry>();
                await _db.DeleteAllAsync<UserProfile>();
                await _db.DeleteAllAsync<InventoryItem>();
                await _db.DeleteAllAsync<StarCollectionEntry>();
                await _db.DeleteAllAsync<AppNotification>();
                await _db.DeleteAllAsync<ScaleResponse>();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] DeleteAllData: {ex.Message}");
                throw;
            }
        }
    }
}
