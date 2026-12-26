using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Data.Models;
using Lutra.Core.Systems;

namespace Lutra.Core.Data.Persistence
{
    /// <summary>DataRepository · notificaciones (centro de notificaciones).</summary>
    public partial class DataRepository
    {
        public async Task SaveNotification(AppNotification notification, bool sync = true)
        {
            try
            {
                if (string.IsNullOrEmpty(notification.RemoteId)) notification.RemoteId = CloudSync.NewRemoteId();
                await _db.InsertAsync(notification);
                if (sync) CloudSync.PushNotification(notification);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] SaveNotification: {ex.Message}");
                throw;
            }
        }

        public async Task UpdateNotification(AppNotification notification, bool sync = true)
        {
            try
            {
                if (string.IsNullOrEmpty(notification.RemoteId)) notification.RemoteId = CloudSync.NewRemoteId();
                await _db.UpdateAsync(notification);
                if (sync) CloudSync.PushNotification(notification);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] UpdateNotification: {ex.Message}");
                throw;
            }
        }

        /// <summary>Notificación por id remoto (para las de id determinista); null si no existe.</summary>
        public async Task<AppNotification> GetNotificationByRemoteId(string remoteId)
        {
            try
            {
                return await _db.Table<AppNotification>()
                    .Where(n => n.RemoteId == remoteId)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetNotificationByRemoteId: {ex.Message}");
                return null;
            }
        }

        /// <summary>Última notificación del tipo indicado; null si no hay ninguna.</summary>
        public async Task<AppNotification> GetLastNotificationOfType(NotificationType type)
        {
            try
            {
                return await _db.Table<AppNotification>()
                    .Where(n => n.Type == type)
                    .OrderByDescending(n => n.CreatedAt)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetLastNotificationOfType: {ex.Message}");
                return null;
            }
        }

        /// <summary>Notificaciones del tipo indicado dentro del rango, más antiguas primero (p. ej. activaciones de apoyo para el informe).</summary>
        public async Task<List<AppNotification>> GetNotificationsOfTypeForPeriod(NotificationType type, DateTime from, DateTime to)
        {
            try
            {
                return await _db.Table<AppNotification>()
                    .Where(n => n.Type == type && n.CreatedAt >= from && n.CreatedAt <= to)
                    .OrderBy(n => n.CreatedAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetNotificationsOfTypeForPeriod: {ex.Message}");
                return new List<AppNotification>();
            }
        }

        /// <summary>Todas las notificaciones, incluidas las resueltas (para la sincronización).</summary>
        public async Task<List<AppNotification>> GetAllNotifications()
        {
            try
            {
                return await _db.Table<AppNotification>().ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetAllNotifications: {ex.Message}");
                return new List<AppNotification>();
            }
        }

        /// <summary>Ancladas pendientes (sección "Importante"), más recientes primero.</summary>
        public async Task<List<AppNotification>> GetPinnedNotifications()
        {
            try
            {
                return await _db.Table<AppNotification>()
                    .Where(n => n.IsPinned && n.ResolvedAt == null)
                    .OrderByDescending(n => n.CreatedAt)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetPinnedNotifications: {ex.Message}");
                return new List<AppNotification>();
            }
        }

        /// <summary>Página de notificaciones no ancladas, más recientes primero.</summary>
        public async Task<List<AppNotification>> GetNotificationsPage(int offset, int count)
        {
            try
            {
                return await _db.Table<AppNotification>()
                    .Where(n => !n.IsPinned && n.ResolvedAt == null && !n.IsDismissed)
                    .OrderByDescending(n => n.CreatedAt)
                    .Skip(offset)
                    .Take(count)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetNotificationsPage: {ex.Message}");
                return new List<AppNotification>();
            }
        }

        /// <summary>true si hay alguna anclada pendiente o alguna no anclada sin leer (la "!" del menú).</summary>
        public async Task<bool> HasNotificationsNeedingAttention()
        {
            try
            {
                int count = await _db.Table<AppNotification>()
                    .Where(n => n.ResolvedAt == null && !n.IsDismissed && (n.IsPinned || !n.IsRead))
                    .CountAsync();
                return count > 0;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] HasNotificationsNeedingAttention: {ex.Message}");
                return false;
            }
        }

        /// <summary>Borra de la bandeja una notificación (borrado suave, se sincroniza). Las que no se pueden borrar se ignoran.</summary>
        public async Task DismissNotification(AppNotification notification)
        {
            if (notification == null || !notification.CanBeDismissed) return;
            notification.IsDismissed = true;
            notification.IsRead      = true;
            await UpdateNotification(notification);
        }

        /// <summary>Marca como leídas todas las no ancladas. Las ancladas siguen pendientes hasta resolverse.</summary>
        public async Task MarkAllNotificationsRead()
        {
            try
            {
                var unread = await _db.Table<AppNotification>()
                    .Where(n => !n.IsPinned && !n.IsRead)
                    .ToListAsync();

                foreach (var notification in unread)
                {
                    notification.IsRead = true;
                    await _db.UpdateAsync(notification);
                    CloudSync.PushNotification(notification);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] MarkAllNotificationsRead: {ex.Message}");
                throw;
            }
        }
    }
}
