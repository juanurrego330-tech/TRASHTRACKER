using SQLite;
using TrashTracker.Models;

namespace TrashTracker.Services
{
    // Parte 2 de ApiService: reportes, estados y evidencia
    public partial class ApiService
    {
        public async Task<bool> CrearReporteAsync(Reporte reporte)
        {
            if (Sesion.Actual == null) return false;

            var db = await BaseDatos.ObtenerAsync();
            try
            {
                int filas = await db.ExecuteAsync(
                    @"INSERT INTO Reportes (Id_usuario, Id_ubicacion, Id_estado_actual, Id_tipo_residuo, Id_urgencia,
                                            descripcion_reporte, nombre_foto, latitud, longitud, fecha_reporte)
                      VALUES (?,
                              (SELECT Id_ubicacion FROM Ubicaciones WHERE bloque_ubicacion = ? AND piso_ubicacion = ?),
                              (SELECT Id_Estado_Reporte FROM Estados_Reportes WHERE nombre_estado_reporte = 'Recibido'),
                              (SELECT Id_tipo_residuo FROM Tipos_residuos WHERE nombre_tipo_residuo = ?),
                              (SELECT Id_urgencia FROM Niveles_Urgencia WHERE nombre_urgencia = ?),
                              ?, ?, ?, ?, ?)",
                    Sesion.Actual.Id, reporte.Bloque, reporte.Piso, reporte.TipoResiduo, reporte.Urgencia,
                    reporte.Descripcion, reporte.NombreFoto, reporte.Latitud, reporte.Longitud, Ahora());
                return filas == 1;
            }
            catch (SQLiteException)
            {
                return false;
            }
        }

        // Una sola consulta con JOIN trae todo lo que muestran las pantallas (RNF-02)
        private const string SelectReportes =
            @"SELECT r.Id_reporte AS Id,
                     t.nombre_tipo_residuo AS TipoResiduo,
                     n.nombre_urgencia AS Urgencia,
                     e.nombre_estado_reporte AS Estado,
                     ub.bloque_ubicacion AS Bloque,
                     ub.piso_ubicacion AS Piso,
                     r.descripcion_reporte AS Descripcion,
                     r.nombre_foto AS NombreFoto,
                     r.foto_evidencia AS NombreFotoEvidencia,
                     r.latitud AS Latitud,
                     r.longitud AS Longitud,
                     strftime('%d/%m/%Y %H:%M', r.fecha_reporte) AS Fecha,
                     u.Nombre_usuario || ' ' || u.Apellido_usuario AS Reportante
              FROM Reportes r
              JOIN Usuarios u ON u.Id_usuario = r.Id_usuario
              JOIN Ubicaciones ub ON ub.Id_ubicacion = r.Id_ubicacion
              JOIN Estados_Reportes e ON e.Id_Estado_Reporte = r.Id_estado_actual
              JOIN Tipos_residuos t ON t.Id_tipo_residuo = r.Id_tipo_residuo
              JOIN Niveles_Urgencia n ON n.Id_urgencia = r.Id_urgencia";

        public async Task<List<Reporte>> ObtenerReportesAsync()
        {
            var db = await BaseDatos.ObtenerAsync();
            return await db.QueryAsync<Reporte>(SelectReportes + " ORDER BY r.fecha_reporte DESC");
        }

        public async Task<Reporte?> ObtenerReportePorIdAsync(int id)
        {
            var db = await BaseDatos.ObtenerAsync();
            var lista = await db.QueryAsync<Reporte>(SelectReportes + " WHERE r.Id_reporte = ?", id);
            return lista.FirstOrDefault();
        }

        // HU7: historial del usuario
        public async Task<List<Reporte>> ObtenerReportesPorUsuarioAsync(int idUsuario)
        {
            var db = await BaseDatos.ObtenerAsync();
            return await db.QueryAsync<Reporte>(
                SelectReportes + " WHERE r.Id_usuario = ? ORDER BY r.fecha_reporte DESC", idUsuario);
        }

        // HU1: reportes sin atender, de su bloque (o de todos si no tiene bloque asignado)
        public async Task<List<Reporte>> ObtenerTareasAsync(string? bloque)
        {
            var db = await BaseDatos.ObtenerAsync();
            string sql = SelectReportes + " WHERE e.nombre_estado_reporte <> 'Atendido'";
            object[] args = Array.Empty<object>();

            if (!string.IsNullOrEmpty(bloque))
            {
                sql += " AND ub.bloque_ubicacion = ?";
                args = new object[] { bloque };
            }

            // Alta primero, y dentro de cada urgencia el más antiguo primero
            return await db.QueryAsync<Reporte>(sql + " ORDER BY n.Id_urgencia DESC, r.fecha_reporte ASC", args);
        }

        // HU3 y HU6: solo avanza al siguiente estado; para cerrar exige foto de evidencia
        public async Task<(bool Ok, string Mensaje)> ActualizarEstadoAsync(int id, string nuevoEstado, string? fotoEvidencia = null)
        {
            // Control de acceso también en la capa de datos (RNF-01)
            if (Sesion.Actual?.Rol != Roles.ServiciosGenerales)
                return (false, "No tiene permisos para cambiar el estado de un reporte.");

            var db = await BaseDatos.ObtenerAsync();
            var actual = await db.ExecuteScalarAsync<string>(
                @"SELECT e.nombre_estado_reporte
                  FROM Reportes r JOIN Estados_Reportes e ON e.Id_Estado_Reporte = r.Id_estado_actual
                  WHERE r.Id_reporte = ?", id);

            if (actual == null) return (false, "El reporte no existe.");

            var siguiente = FlujoReporte.Siguiente(actual);
            if (siguiente == null)
                return (false, "El reporte ya fue atendido y no admite más cambios.");
            if (nuevoEstado != siguiente)
                return (false, "Solo puede avanzar al siguiente estado del flujo");

            bool cierra = nuevoEstado == "Atendido";
            if (cierra && string.IsNullOrEmpty(fotoEvidencia))
                return (false, "Debe adjuntar una fotografía de evidencia para cerrar el reporte");

            int filas = await db.ExecuteAsync(
                @"UPDATE Reportes
                  SET Id_estado_actual = (SELECT Id_Estado_Reporte FROM Estados_Reportes WHERE nombre_estado_reporte = ?),
                      foto_evidencia = COALESCE(?, foto_evidencia)
                  WHERE Id_reporte = ?", nuevoEstado, cierra ? fotoEvidencia : null, id);

            return filas == 1
                ? (true, "Estado actualizado.")
                : (false, "No se pudo actualizar el estado.");
        }
    }
}
