using TrashTracker.Models;
using TrashTracker.ViewModels;

namespace TrashTracker.Views
{
    public partial class ReportesPage : ContentPage
    {
        public ReportesPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is ReportesViewModel vm)
                await vm.CargarAsync();
        }

        private async void OnReporteSeleccionado(object? sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not Reporte reporte) return;

            ((CollectionView)sender!).SelectedItem = null;
            await Shell.Current.GoToAsync($"{nameof(ReporteDetallePage)}?id={reporte.Id}");
        }
    }
}