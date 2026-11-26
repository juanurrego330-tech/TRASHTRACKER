using Plugin.LocalNotification;
using TrashTracker.Models;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;

namespace TrashTracker.Services
{
    public static class NotificacionService
    {
        // Código de recuperación fijo por ahora; cuando exista backend se generará uno distinto por solicitud
        public const string CodigoRecuperacion = "646808";

        // Pide el permiso la primera vez; si ya fue decidido no vuelve a preguntar
        public static async Task SolicitarPermisoAsync()
        {
            try
            {
                if (!await LocalNotificationCenter.Current.AreNotificationsEnabled())
                    await LocalNotificationCenter.Current.RequestNotificationPermission();
            }
            catch { }
        }

        // Sin permiso no se genera nada y la app sigue normal (escenario 0.2 de la HU4)
        public static async Task NotificarCambioEstadoAsync(Reporte reporte, string nuevoEstado)
        {
            try
            {
                if (!await LocalNotificationCenter.Current.AreNotificationsEnabled()) return;

                var solicitud = new NotificationRequest
                {
                    NotificationId = reporte.Id * 10 + FlujoReporte.Indice(nuevoEstado),
                    Title = "Tu reporte cambió de estado",
                    Description = $"{reporte.TipoResiduo} ({reporte.Ubicacion}): {nuevoEstado}"
                };
                await LocalNotificationCenter.Current.Show(solicitud);
            }
            catch { }
        }

        // Muestra el código de recuperación como notificación. Devuelve false si no se pudo mostrar.
        public static async Task<bool> EnviarCodigoRecuperacionAsync()
        {
            try
            {
                if (!await LocalNotificationCenter.Current.AreNotificationsEnabled()) return false;

                string visible = $"{CodigoRecuperacion[..3]} {CodigoRecuperacion[3..]}";
                var solicitud = new NotificationRequest
                {
                    NotificationId = 900000001,
                    Title = "TrashTracker",
                    Description = $"Código de recuperación = {visible}"
                };
                await LocalNotificationCenter.Current.Show(solicitud);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
