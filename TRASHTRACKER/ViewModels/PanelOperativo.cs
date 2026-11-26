using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using TrashTracker.Models;
using TrashTracker.Services;

namespace TrashTracker.ViewModels
{
    public class PanelOperativoViewModel : INotifyPropertyChanged
    {
        private readonly ApiService _apiService = new();
        private bool _isBusy;
        private string _resumen = string.Empty;

        public ObservableCollection<Reporte> Tareas { get; } = new();

        public string Area =>
            string.IsNullOrEmpty(Sesion.Actual?.BloqueAsignado)
                ? "Área: todos los bloques"
                : $"Área: Bloque {Sesion.Actual!.BloqueAsignado}";

        public string Resumen
        {
            get => _resumen;
            set { _resumen = value; OnPropertyChanged(); }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); }
        }

        public ICommand CargarCommand { get; }
        public ICommand CerrarSesionCommand { get; }

        public PanelOperativoViewModel()
        {
            CargarCommand = new Command(async () => await CargarAsync());
            CerrarSesionCommand = new Command(async () =>
            {
                Sesion.Actual = null;
                await Shell.Current.GoToAsync("//LoginPage");
            });
        }

        public async Task CargarAsync()
        {
            IsBusy = true;
            try
            {
                var lista = await _apiService.ObtenerTareasAsync(Sesion.Actual?.BloqueAsignado);
                Tareas.Clear();
                foreach (var t in lista) Tareas.Add(t);

                Resumen = lista.Count == 1 ? "1 reporte pendiente" : $"{lista.Count} reportes pendientes";
                OnPropertyChanged(nameof(Area));
            }
            finally
            {
                IsBusy = false;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}