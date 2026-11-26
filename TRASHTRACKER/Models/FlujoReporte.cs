namespace TrashTracker.Models
{
    public static class FlujoReporte
    {
        public static readonly string[] Estados = { "Recibido", "En revisión", "En atención", "Atendido" };

        public static int Indice(string estado) => Array.IndexOf(Estados, estado);

        public static string? Siguiente(string estado)
        {
            int i = Indice(estado);
            return i >= 0 && i < Estados.Length - 1 ? Estados[i + 1] : null;
        }
    }

    // Un círculo de la línea de progreso
    public class PasoEstado
    {
        public int Numero { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Detalle { get; set; } = string.Empty;
        public Color ColorCirculo { get; set; } = Colors.Gray;
        public Color ColorNumero { get; set; } = Colors.White;
        public Color ColorTexto { get; set; } = Colors.Black;
        public Color ColorLinea { get; set; } = Colors.Gray;
        public FontAttributes Peso { get; set; } = FontAttributes.None;
        public bool MostrarLinea { get; set; }
    }
}