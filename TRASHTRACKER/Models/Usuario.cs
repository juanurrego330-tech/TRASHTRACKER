namespace TrashTracker.Models
{
    public class Usuario
    {
        public int Id { get; set; }
        public string Etiqueta => $"{Nombre} {Apellido} ({Rol})";
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty; // Estudiante, ServiciosGenerales, Administrador
        public string? BloqueAsignado { get; set; }
    }
}