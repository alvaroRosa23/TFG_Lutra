using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Data.Models;
using Lutra.Core.Systems;

namespace Lutra.Core.Data.Persistence
{
    /// <summary>DataRepository · inventario.</summary>
    public partial class DataRepository
    {
        public async Task<List<InventoryItem>> GetInventoryItems(int userId)
        {
            try
            {
                return await _db.Table<InventoryItem>()
                    .Where(u => u.UserId == userId)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetInventoryItems: {ex.Message}");
                return new List<InventoryItem>();
            }
        }

        public async Task<List<string>> GetUnlockedItemIds(int userId)
        {
            try
            {
                var rows = await _db.Table<InventoryItem>()
                    .Where(u => u.UserId == userId)
                    .ToListAsync();
                return rows.ConvertAll(u => u.ItemId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetUnlockedItemIds: {ex.Message}");
                return new List<string>();
            }
        }

        public async Task UnlockItem(int userId, string itemId, bool sync = true)
        {
            try
            {
                bool already = await IsItemUnlocked(userId, itemId);
                if (already) return;

                await _db.InsertAsync(new InventoryItem(userId, itemId));
                if (sync) CloudSync.PushInventoryAdd(itemId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] UnlockItem: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> IsItemUnlocked(int userId, string itemId)
        {
            try
            {
                var count = await _db.Table<InventoryItem>()
                    .Where(u => u.UserId == userId && u.ItemId == itemId)
                    .CountAsync();
                return count > 0;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] IsItemUnlocked: {ex.Message}");
                return false;
            }
        }

        public async Task SetItemPlacement(int userId, string itemId, bool isPlaced, int placementIndex, bool sync = true)
        {
            try
            {
                var rows = await _db.Table<InventoryItem>()
                    .Where(u => u.UserId == userId && u.ItemId == itemId)
                    .ToListAsync();

                if (rows.Count == 0) return;

                var row = rows[0];
                row.IsPlaced       = isPlaced;
                row.PlacementIndex = isPlaced ? placementIndex : -1;
                await _db.UpdateAsync(row);
                if (sync) CloudSync.PushPlacement(itemId, row.PlacementIndex);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] SetItemPlacement: {ex.Message}");
                throw;
            }
        }

        public async Task RemoveItem(int userId, string itemId, bool sync = true)
        {
            try
            {
                var rows = await _db.Table<InventoryItem>()
                    .Where(u => u.UserId == userId && u.ItemId == itemId)
                    .ToListAsync();

                foreach (var row in rows)
                    await _db.DeleteAsync(row);

                if (sync && rows.Count > 0) CloudSync.PushInventoryRemove(itemId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] RemoveItem: {ex.Message}");
                throw;
            }
        }
    }
}
