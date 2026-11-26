using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using TrashTracker.Models;
using TrashTracker.Services;

namespace TrashTracker.ViewModels
{
    [QueryProperty(nameof(ReporteId), "id")]
    public class ReporteDetalleViewModel : INotifyPropertyChanged
    {
        private static readonly Color Verde = Color.FromArgb("#168A2A");
        private static readonly Color Azul = Color.FromArgb("#0D5CA8");
        private static readonly Color Gris = Color.FromArgb("#CFE0D4");
        private static readonly Color Suave = Color.FromArgb("#5B6E62");
        private static readonly Color Tinta = Color.FromArgb("#12301C");
        private string _fotoEvidenciaPath = string.Empty;

        public string FotoEvidenciaPath
        {
            get => _fotoEvidenciaPath;
            set { _fotoEvidenciaPath = value; OnPropertyChanged(); }
        }

        // El bloque de evidencia solo aparece cuando el operario elige "Atendido"
        public bool RequiereEvidencia => EsOperario && EstadoSeleccionado == "Atendido";

        public ICommand TomarEvidenciaCommand { get; }
        private static readonly string[] Descripciones =
        {
            "Tu reporte fue registrado en el sistema",
            "Servicios generales está evaluando el reporte",
            "Un operario está atendiendo el punto",
            "El punto fue atendido"
        };

        private readonly ApiService _apiService = new();
        private Reporte? _detalle;
        private List<PasoEstado> _pasos = new();
        private string _estadoSeleccionado = string.Empty;
        private string _siguienteTexto = string.Empty;

        public string ReporteId { get; set; } = string.Empty;

        public Reporte? Detalle
        {
            get => _detalle;
            set { _detalle = value; OnPropertyChanged(); }
        }

        public List<PasoEstado> Pasos
        {
            get => _pasos;
            set { _pasos = value; OnPropertyChanged(); }
        }

        public string EstadoSeleccionado
        {
            get => _estadoSeleccionado;
            set { _estadoSeleccionado = value; OnPropertyChanged(); OnPropertyChanged(nameof(RequiereEvidencia)); }
        }

        public string SiguienteTexto
        {
            get => _siguienteTexto;
            set { _siguienteTexto = value; OnPropertyChanged(); }
        }

        // Solo el personal de servicios generales ve los controles para cambiar el estado
        public bool EsOperario => Sesion.Actual?.Rol == Roles.ServiciosGenerales;
        public string[] EstadosFlujo => FlujoReporte.Estados;

        public ICommand ConfirmarCambioCommand { get; }

        public ReporteDetalleViewModel()
        {
            ConfirmarCambioCommand = new Command(async () => await ConfirmarCambioAsync());
            TomarEvidenciaCommand = new Command(async () => await TomarEvidenciaAsync());
        }

        public async Task CargarAsync()
        {
            if (!int.TryParse(ReporteId, out int id)) return;

            var reporte = await _apiService.ObtenerReportePorIdAsync(id);
            if (reporte == null) return;

            Detalle = reporte;
            Pasos = ConstruirPasos(reporte.Estado);

            var siguiente = FlujoReporte.Siguiente(reporte.Estado);
            SiguienteTexto = siguiente == null
                ? "Este reporte ya fue atendido."
                : $"Siguiente estado del flujo: {siguiente}";
        }

        private async Task ConfirmarCambioAsync()
        {
            if (Detalle == null) return;

            if (string.IsNullOrEmpty(EstadoSeleccionado))
            {
                await Shell.Current.DisplayAlert("Estado", "Seleccione el nuevo estado del reporte.", "OK");
                return;
            }

            string nuevoEstado = EstadoSeleccionado;
            string? evidencia = string.IsNullOrEmpty(FotoEvidenciaPath) ? null : Path.GetFileName(FotoEvidenciaPath);

            var (ok, mensaje) = await _apiService.ActualizarEstadoAsync(Detalle.Id, nuevoEstado, evidencia);
            if (!ok)
            {
                await Shell.Current.DisplayAlert("Estado", mensaje, "OK");
                return;
            }

            await NotificacionService.NotificarCambioEstadoAsync(Detalle, nuevoEstado);
            await CargarAsync();
            EstadoSeleccionado = string.Empty;
            FotoEvidenciaPath = string.Empty;
            await Shell.Current.DisplayAlert("Éxito", "Estado actualizado correctamente.", "OK");
        }

        private async Task TomarEvidenciaAsync()
        {
            try
            {
                var ruta = await FotoService.CapturarAsync();
                if (ruta != null) FotoEvidenciaPath = ruta;
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"No se pudo capturar la foto: {ex.Message}", "OK");
            }
        }

        private static List<PasoEstado> ConstruirPasos(string estadoActual)
        {
            int actual = FlujoReporte.Indice(estadoActual);
            int ultimo = FlujoReporte.Estados.Length - 1;
            var lista = new List<PasoEstado>();

            for (int i = 0; i <= ultimo; i++)
            {
                bool esActual = i == actual;
                // Las fases anteriores quedan completadas; "Atendido" también cuando ya se alcanzó
                bool completada = i < actual || (esActual && i == ultimo);

                lista.Add(new PasoEstado
                {
                    Numero = i + 1,
                    Nombre = FlujoReporte.Estados[i],
                    Detalle = Descripciones[i],
                    ColorCirculo = completada ? Verde : esActual ? Azul : Gris,
                    ColorNumero = completada || esActual ? Colors.White : Suave,
                    ColorTexto = completada ? Tinta : esActual ? Azul : Suave,
                    ColorLinea = i < actual ? Verde : Gris,
                    Peso = esActual ? FontAttributes.Bold : FontAttributes.None,
                    MostrarLinea = i < ultimo
                });
            }
            return lista;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}