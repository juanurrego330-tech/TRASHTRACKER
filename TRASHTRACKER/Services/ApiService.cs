using System.Globalization;
using SQLite;
using TrashTracker.Models;

namespace TrashTracker.Services
{
    // Parte 1 de ApiService: usuarios y contraseñas. Los reportes están en ApiService.Reportes.cs
    public partial class ApiService
    {
        public async Task<bool> RegistrarUsuarioAsync(string nombre, string apellido, string correo, string password)
        {
            correo = correo.Trim().ToLowerInvariant();
            if (!correo.EndsWith("@pascualbravo.edu.co")) return false;

            var db = await BaseDatos.ObtenerAsync();
            try
            {
                int filas = await db.ExecuteAsync(
                    @"INSERT INTO Usuarios (Id_rol, Nombre_usuario, Apellido_usuario, Correo_usuario, Contrasena_usuario, fecha_creacion_usuario)
                      VALUES ((SELECT Id_rol FROM Roles WHERE Nombre_Rol = 'Estudiante'), ?, ?, ?, ?, ?)",
                    nombre.Trim(), apellido.Trim(), correo, Seguridad.CrearHash(password), Ahora());
                return filas == 1;
            }
            catch (SQLiteException)
            {
                return false; // correo repetido (UNIQUE) u otro error
            }
        }

        public async Task<bool> LoginAsync(string correo, string password)
        {
            correo = correo.Trim().ToLowerInvariant();
            var db = await BaseDatos.ObtenerAsync();

            var guardado = await db.ExecuteScalarAsync<string>(
                "SELECT Contrasena_usuario FROM Usuarios WHERE Correo_usuario = ?", correo);

            if (guardado == null || !Seguridad.Verificar(password, guardado))
            {
                Sesion.Actual = null;
                return false;
            }

            var usuarios = await db.QueryAsync<Usuario>(
                @"SELECT u.Id_usuario AS Id, u.Nombre_usuario AS Nombre, u.Apellido_usuario AS Apellido,
                         u.Correo_usuario AS Correo, r.Nombre_Rol AS Rol, u.bloque_asignado AS BloqueAsignado
                  FROM Usuarios u
                  JOIN Roles r ON r.Id_rol = u.Id_rol
                  WHERE u.Correo_usuario = ?", correo);

            Sesion.Actual = usuarios.FirstOrDefault();
            return Sesion.Actual != null;
        }

        public async Task<bool> ActualizarUsuarioAsync(string nombre, string apellido)
        {
            if (Sesion.Actual == null) return false;

            var db = await BaseDatos.ObtenerAsync();
            int filas = await db.ExecuteAsync(
                "UPDATE Usuarios SET Nombre_usuario = ?, Apellido_usuario = ? WHERE Id_usuario = ?",
                nombre.Trim(), apellido.Trim(), Sesion.Actual.Id);

            if (filas == 1)
            {
                Sesion.Actual.Nombre = nombre.Trim();
                Sesion.Actual.Apellido = apellido.Trim();
            }
            return filas == 1;
        }

        public async Task<bool> ExisteCorreoAsync(string correo)
        {
            var db = await BaseDatos.ObtenerAsync();
            return await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Usuarios WHERE Correo_usuario = ?",
                correo.Trim().ToLowerInvariant()) > 0;
        }

        public async Task<bool> CambiarPasswordAsync(string correo, string nuevaPassword)
        {
            correo = correo.Trim().ToLowerInvariant();
            var db = await BaseDatos.ObtenerAsync();
            int filas = await db.ExecuteAsync(
                "UPDATE Usuarios SET Contrasena_usuario = ? WHERE Correo_usuario = ?",
                Seguridad.CrearHash(nuevaPassword), correo);
            return filas == 1;
        }

        // HU5: lista de usuarios (sin el administrador que está en sesión)
        public async Task<List<Usuario>> ObtenerUsuariosAsync(int excluirId)
        {
            var db = await BaseDatos.ObtenerAsync();
            return await db.QueryAsync<Usuario>(
                @"SELECT u.Id_usuario AS Id, u.Nombre_usuario AS Nombre, u.Apellido_usuario AS Apellido,
                         u.Correo_usuario AS Correo, r.Nombre_Rol AS Rol, u.bloque_asignado AS BloqueAsignado
                  FROM Usuarios u JOIN Roles r ON r.Id_rol = u.Id_rol
                  WHERE u.Id_usuario <> ?
                  ORDER BY u.Nombre_usuario", excluirId);
        }

        // HU5: solo el administrador puede cambiar roles (RNF-01)
        public async Task<bool> ActualizarRolAsync(int idUsuario, string rol, string? bloqueAsignado)
        {
            if (Sesion.Actual?.Rol != Roles.Administrador) return false;

            var db = await BaseDatos.ObtenerAsync();
            int filas = await db.ExecuteAsync(
                @"UPDATE Usuarios
                  SET Id_rol = (SELECT Id_rol FROM Roles WHERE Nombre_Rol = ?), bloque_asignado = ?
                  WHERE Id_usuario = ?", rol, bloqueAsignado, idUsuario);
            return filas == 1;
        }

        // Compartido con la otra parte de la clase
        private static string Ahora() =>
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }
}
