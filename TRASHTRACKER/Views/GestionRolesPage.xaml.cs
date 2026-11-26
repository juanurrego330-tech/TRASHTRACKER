using TrashTracker.ViewModels;

namespace TrashTracker.Views
{
    public partial class GestionRolesPage : ContentPage
    {
        public GestionRolesPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is GestionRolesViewModel vm)
                await vm.CargarAsync();
        }
    }
}