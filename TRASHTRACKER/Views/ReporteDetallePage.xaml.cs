using TrashTracker.ViewModels;

namespace TrashTracker.Views
{
    public partial class ReporteDetallePage : ContentPage
    {
        public ReporteDetallePage()
        {
            InitializeComponent();
        }

        // Recarga al abrir y al volver, así la línea refleja el estado más reciente (escenario 0.2 de la HU2)
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is ReporteDetalleViewModel vm)
                await vm.CargarAsync();
        }
    }
}