using Microsoft.Maui.Controls;
using System.ComponentModel;
using System.Windows.Input;
using TrashTracker.Models;
using TrashTracker.Services;
using TrashTracker.Views;
using TrashTracker.Models;

namespace TrashTracker.ViewModels
{
    public class MenuViewModel : INotifyPropertyChanged
    {
        public string Bienvenida =>
            $"Bienvenido, {Sesion.Actual?.Nombre} {Sesion.Actual?.Apellido}".TrimEnd();
        public bool EsAdministrador => Sesion.Actual?.Rol == Roles.Administrador;
        public ICommand HistorialCommand { get; }
        public ICommand GestionRolesCommand { get; }
        public ICommand GenerarReporteCommand { get; }
        public ICommand VerReportesCommand { get; }
        public ICommand InformacionUsuarioCommand { get; }
        public ICommand CerrarSesionCommand { get; }
        public MenuViewModel()
        {
            GenerarReporteCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(CreateReportPage)));
            VerReportesCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(ReportesPage)));
            InformacionUsuarioCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(InformacionUsuarioPage)));
            HistorialCommand = new Command(async () => await Shell.Current.GoToAsync($"{nameof(ReportesPage)}?mios=true"));
            GestionRolesCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(GestionRolesPage)));
            CerrarSesionCommand = new Command(async () =>
            {
                if (!await Shell.Current.DisplayAlert("Cerrar sesión", "¿Seguro que quieres salir?", "Sí", "No")) return;
                Sesion.Actual = null;
                await Shell.Current.GoToAsync("//LoginPage");
            });
        }

        // Se llama al volver al menú (por si el usuario cambió su nombre)
        public void Refrescar()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Bienvenida)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EsAdministrador)));
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}