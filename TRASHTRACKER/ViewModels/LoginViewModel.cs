using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using TrashTracker.Services;
using TrashTracker.Views;
using TrashTracker.Models;

namespace TrashTracker.ViewModels
{
    public class LoginViewModel : BindableObject
    {
        private string _correo = string.Empty;
        private string _password = string.Empty;
        private readonly ApiService _apiService = new();

        public string Correo
        {
            get => _correo;
            set { _correo = value; OnPropertyChanged(); }
        }

        public string Password
        {
            get => _password;
            set { _password = value; OnPropertyChanged(); }
        }

        public ICommand LoginCommand { get; }

        public LoginViewModel()
        {
            LoginCommand = new Command(async () => await OnLoginAsync());
            NavigateToRegisterCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(RegisterPage)));
            ForgotPasswordCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(RecuperarPasswordPage)));
        }

        private async Task OnLoginAsync()
        {
            if (string.IsNullOrWhiteSpace(Correo) || string.IsNullOrWhiteSpace(Password))
            {
                await Shell.Current.DisplayAlert("Error", "Todos los campos son obligatorios.", "OK");
                return;
            }

            if (!Correo.EndsWith("@pascualbravo.edu.co"))
            {
                await Shell.Current.DisplayAlert("Acceso denegado", "Debe utilizar su correo institucional Pascual Bravo.", "OK");
                return;
            }

            bool exito = await _apiService.LoginAsync(Correo, Password);
            if (exito)
            {
                await NotificacionService.SolicitarPermisoAsync();

                string destino = Sesion.Actual?.Rol == Roles.ServiciosGenerales
                    ? nameof(PanelOperativoPage)
                    : nameof(MenuPage);
                await Shell.Current.GoToAsync($"//{destino}");
                Password = string.Empty;
                Correo = string.Empty;
            }
            else
            {
                await Shell.Current.DisplayAlert("Error", "Credenciales inválidas.", "OK");
            }
        }
        public ICommand NavigateToRegisterCommand { get; }
        public ICommand ForgotPasswordCommand { get; }
    }
}