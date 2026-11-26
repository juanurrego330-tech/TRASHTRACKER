using System.Globalization;
using SQLite;

namespace TrashTracker.Services
{
    public static class BaseDatos
    {
        public const int TotalBloques = 27;
        public const int MaxPisos = 7;

        // Ponla en true UNA vez para medir el RNF-02 con 500 reportes. Luego false.
        private const bool SembrarReportesDePrueba = false;

        private static SQLiteAsyncConnection? _db;
        private static readonly SemaphoreSlim _candado = new(1, 1);

        public static async Task<SQLiteAsyncConnection> ObtenerAsync()
        {
            if (_db != null) return _db;

            await _candado.WaitAsync();
            try
            {
                if (_db != null) return _db;

                var db = new SQLiteAsyncConnection(Path.Combine(FileSystem.AppDataDirectory, "trashtracker.db3"));
                await db.ExecuteAsync("PRAGMA foreign_keys = ON");

                foreach (var sql in EsquemaBD.Tablas) await db.ExecuteAsync(sql);

                // Bases de datos creadas antes del Sprint 2: agrega las columnas que faltan
                await AgregarColumnaSiFaltaAsync(db, "Reportes", "foto_evidencia", "TEXT");
                await AgregarColumnaSiFaltaAsync(db, "Usuarios", "bloque_asignado", "TEXT");

                foreach (var sql in EsquemaBD.DatosIniciales) await db.ExecuteAsync(sql);
                await CargarUbicacionesAsync(db);
                await CargarUsuariosDemoAsync(db);
                if (SembrarReportesDePrueba) await SembrarReportesDePruebaAsync(db);

                _db = db;
                return db;
            }
            finally
            {
                _candado.Release();
            }
        }

        private static async Task AgregarColumnaSiFaltaAsync(SQLiteAsyncConnection db, string tabla, string columna, string definicion)
        {
            var columnas = await db.GetTableInfoAsync(tabla);
            if (columnas.Any(c => c.Name == columna)) return;

            await db.ExecuteAsync($"ALTER TABLE {tabla} ADD COLUMN {columna} {definicion}");
        }

        private static async Task CargarUbicacionesAsync(SQLiteAsyncConnection db)
        {
            if (await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Ubicaciones") > 0) return;

            await db.RunInTransactionAsync(conexion =>
            {
                for (int b = 1; b <= TotalBloques; b++)
                    for (int p = 1; p <= MaxPisos; p++)
                        conexion.Execute(
                            "INSERT INTO Ubicaciones (bloque_ubicacion, piso_ubicacion) VALUES (?, ?)",
                            b.ToString(), p.ToString());
            });
        }

        // Cuentas de prueba SOLO para desarrollo: quitar antes de entregar
        private static async Task CargarUsuariosDemoAsync(SQLiteAsyncConnection db)
        {
            await CrearUsuarioDemo(db, "Operario", "Servicios", "servicios@pascualbravo.edu.co", "Servicios123", "Servicios Generales");
            await CrearUsuarioDemo(db, "Admin", "Sistema", "admin@pascualbravo.edu.co", "Admin12345", "Administrador");
        }

        private static async Task CrearUsuarioDemo(SQLiteAsyncConnection db, string nombre, string apellido, string correo, string password, string rol)
        {
            var guardado = await db.ExecuteScalarAsync<string>(
                "SELECT Contrasena_usuario FROM Usuarios WHERE Correo_usuario = ?", correo);

            if (guardado == null)
            {
                await db.ExecuteAsync(
                    @"INSERT INTO Usuarios (Id_rol, Nombre_usuario, Apellido_usuario, Correo_usuario, Contrasena_usuario, fecha_creacion_usuario)
                      VALUES ((SELECT Id_rol FROM Roles WHERE Nombre_Rol = ?), ?, ?, ?, ?, ?)",
                    rol, nombre, apellido, correo, Seguridad.CrearHash(password),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                return;
            }

            // La cuenta ya existía de una versión anterior: se corrigen contraseña y rol
            if (!Seguridad.Verificar(password, guardado))
                await db.ExecuteAsync(
                    "UPDATE Usuarios SET Contrasena_usuario = ? WHERE Correo_usuario = ?",
                    Seguridad.CrearHash(password), correo);

            await db.ExecuteAsync(
                "UPDATE Usuarios SET Id_rol = (SELECT Id_rol FROM Roles WHERE Nombre_Rol = ?) WHERE Correo_usuario = ?",
                rol, correo);
        }

        private static async Task SembrarReportesDePruebaAsync(SQLiteAsyncConnection db)
        {
            if (await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Reportes") > 0) return;

            await db.RunInTransactionAsync(c =>
            {
                for (int i = 1; i <= 500; i++)
                    c.Execute(
                        @"INSERT INTO Reportes (Id_usuario, Id_ubicacion, Id_estado_actual, Id_tipo_residuo, Id_urgencia,
                                                descripcion_reporte, nombre_foto, fecha_reporte)
                          VALUES ((SELECT MIN(Id_usuario) FROM Usuarios), ?, ?, ?, ?, ?, 'prueba.jpg',
                                  datetime('now', 'localtime', ?))",
                        1 + (i * 7) % 189, 1 + i % 4, 1 + i % 4, 1 + i % 3, $"Reporte de prueba {i}", $"-{i} minutes");
            });
        }
    }
}