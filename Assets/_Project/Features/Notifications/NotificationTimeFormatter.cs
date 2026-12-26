using System;
using Lutra.Core.Localization;

namespace Lutra.Features.Notifications
{
    /// <summary>
    /// Textos de fecha del centro de notificaciones: cabeceras de grupo y hora de cada tarjeta.
    /// Clase estática pura (sin Unity) para poder probarla.
    /// </summary>
    public static class NotificationTimeFormatter
    {
        /// <summary>"Hoy", "Ayer", "Esta semana" (últimos 7 días) o la fecha ("3 de octubre").</summary>
        public static string GroupLabel(DateTime createdAt, DateTime today)
        {
            int daysAgo = (today.Date - createdAt.Date).Days;

            if (daysAgo <= 0) return Loc.T("notifications.group.today");
            if (daysAgo == 1) return Loc.T("notifications.group.yesterday");
            if (daysAgo < 7)  return Loc.T("notifications.group.week");

            return Loc.T(createdAt.Year == today.Year ? "notifications.group.date" : "notifications.group.date_year",
                         ("date", createdAt));
        }

        /// <summary>Hora de la tarjeta; en "Esta semana" con el día delante ("lunes, 18:42").</summary>
        public static string TimeText(DateTime createdAt, DateTime today)
        {
            int daysAgo = (today.Date - createdAt.Date).Days;
            return daysAgo >= 2 && daysAgo < 7
                ? createdAt.ToString("dddd, HH:mm", Loc.Culture)
                : createdAt.ToString("HH:mm", Loc.Culture);
        }
    }
}
