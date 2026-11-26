using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using TrashTracker.Models;
using TrashTracker.Services;

namespace TrashTracker.ViewModels
{
    public class GestionRolesViewModel : INotifyPropertyChanged
    {
        private const string TodosLosBloques = "Todos los bloques";

        private readonly ApiService _apiService = new();
        private Usuario? _usuarioSeleccionado;
        private string? _rolSeleccionado;
        private string? _bloqueSeleccionado;

        public ObservableCollection<Usuario> Usuarios { get; } = new();

        public string[] RolesDisponibles { get; } =
            { Roles.Estudiante, Roles.EstudianteLider, Roles.ServiciosGenerales, Roles.Administrador };

        public List<string> BloquesDisponibles { get; } =
            new[] { TodosLosBloques }
                .Concat(Enumerable.Range(1, BaseDatos.TotalBloques).Select(n => n.ToString()))
                .ToList();

        public Usuario? UsuarioSeleccionado
        {
            get => _usuarioSeleccionado;
            set
            {
                _usuarioSeleccionado = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HayUsuario));
                if (value != null)
                {
                    RolSeleccionado = value.Rol;
                    BloqueSeleccionado = value.BloqueAsignado ?? TodosLosBloques;
                }
            }
        }

        public string? RolSeleccionado
        {
            get => _rolSeleccionado;
            set { _rolSeleccionado = value; OnPropertyChanged(); OnPropertyChanged(nameof(MostrarBloque)); }
        }

        public string? BloqueSeleccionado
        {
            get => _bloqueSeleccionado;
            set { _bloqueSeleccionado = value; OnPropertyChanged(); }
        }

        public bool HayUsuario => UsuarioSeleccionado != null;
        public bool MostrarBloque => RolSeleccionado == Roles.ServiciosGenerales;

        public ICommand GuardarCommand { get; }

        public GestionRolesViewModel()
        {
            GuardarCommand = new Command(async () => await GuardarAsync());
        }

        public async Task CargarAsync()
        {
            // Escenario 0.2: quien no es administrador no puede usar esta pantalla
            if (Sesion.Actual?.Rol != Roles.Administrador)
            {
                await Shell.Current.DisplayAlert("Acceso restringido", "Solo el administrador puede gestionar roles.", "OK");
                await Shell.Current.GoToAsync("..");
                return;
            }

            var lista = await _apiService.ObtenerUsuariosAsync(Sesion.Actual.Id);
            UsuarioSeleccionado = null;
            Usuarios.Clear();
            foreach (var u in lista) Usuarios.Add(u);
        }

        private async Task GuardarAsync()
        {
            if (UsuarioSeleccionado == null || string.IsNullOrEmpty(RolSeleccionado))
            {
                await Shell.Current.DisplayAlert("Roles", "Seleccione un usuario y un rol.", "OK");
                return;
            }

            // El bloque solo aplica al personal de servicios generales
            string? bloque = RolSeleccionado == Roles.ServiciosGenerales && BloqueSeleccionado != TodosLosBloques
                ? BloqueSeleccionado
                : null;

            if (!await _apiService.ActualizarRolAsync(UsuarioSeleccionado.Id, RolSeleccionado, bloque))
            {
                await Shell.Current.DisplayAlert("Error", "No se pudo actualizar el rol.", "OK");
                return;
            }

            await Shell.Current.DisplayAlert("Éxito", "Rol actualizado con éxito", "OK");
            await CargarAsync();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}