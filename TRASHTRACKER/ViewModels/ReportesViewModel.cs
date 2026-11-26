using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using TrashTracker.Models;
using TrashTracker.Services;

namespace TrashTracker.ViewModels
{
    [QueryProperty(nameof(SoloMios), "mios")]
    public class ReportesViewModel : INotifyPropertyChanged
    {
        private const string Todas = "Todas";

        private readonly ApiService _apiService = new();
        private List<Reporte> _todos = new();
        private ObservableCollection<Reporte> _reportes = new();
        private bool _isBusy;
        private string _soloMios = string.Empty;
        private string _filtroUrgencia = Todas;

        // Se reemplaza la colección completa de una vez: una sola notificación a la pantalla (RNF-02)
        public ObservableCollection<Reporte> Reportes
        {
            get => _reportes;
            private set { _reportes = value; OnPropertyChanged(); }
        }

        // "true" cuando se abre desde "Mi historial"
        public string SoloMios
        {
            get => _soloMios;
            set
            {
                _soloMios = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Titulo));
                OnPropertyChanged(nameof(MensajeVacio));
            }
        }

        private bool EsHistorial => SoloMios == "true";
        public string Titulo => EsHistorial ? "Mi historial" : "Reportes del campus";

        public string FiltroUrgencia
        {
            get => _filtroUrgencia;
            set
            {
                _filtroUrgencia = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TextoFiltro));
                AplicarFiltro();
            }
        }

        public string TextoFiltro => FiltroUrgencia == Todas
            ? "Filtrar por urgencia"
            : $"Urgencia: {FiltroUrgencia} (cambiar)";

        public string MensajeVacio
        {
            get
            {
                if (_todos.Count > 0 && FiltroUrgencia != Todas)
                    return $"No hay reportes con urgencia {FiltroUrgencia}";

                return EsHistorial
                    ? "Aún no has realizado reportes"
                    : "Aún no hay reportes. Todo limpio por ahora (^_^)";
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); }
        }

        public ICommand CargarCommand { get; }
        public ICommand FiltrarCommand { get; }

        public ReportesViewModel()
        {
            CargarCommand = new Command(async () => await CargarAsync());
            FiltrarCommand = new Command(async () => await FiltrarAsync());
        }

        public async Task CargarAsync()
        {
            IsBusy = true;
            try
            {
                var reloj = Stopwatch.StartNew();

                _todos = EsHistorial && Sesion.Actual != null
                    ? await _apiService.ObtenerReportesPorUsuarioAsync(Sesion.Actual.Id)
                    : await _apiService.ObtenerReportesAsync();

                AplicarFiltro();

                reloj.Stop();
                // RNF-02: ver este tiempo en la ventana Salida de Visual Studio
                Debug.WriteLine($"[RNF-02] {_todos.Count} reportes cargados en {reloj.ElapsedMilliseconds} ms");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task FiltrarAsync()
        {
            string? eleccion = await Shell.Current.DisplayActionSheet(
                "Filtrar por urgencia", "Cancelar", null, Todas, "Baja", "Media", "Alta");

            if (string.IsNullOrEmpty(eleccion) || eleccion == "Cancelar") return;
            FiltroUrgencia = eleccion;
        }

        private void AplicarFiltro()
        {
            var visibles = FiltroUrgencia == Todas
                ? _todos
                : _todos.Where(r => r.Urgencia == FiltroUrgencia).ToList();

            Reportes = new ObservableCollection<Reporte>(visibles);
            OnPropertyChanged(nameof(MensajeVacio));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
