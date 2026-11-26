using TrashTracker.Models;
using TrashTracker.ViewModels;

namespace TrashTracker.Views
{
    public partial class PanelOperativoPage : ContentPage
    {
        public PanelOperativoPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is PanelOperativoViewModel vm)
                await vm.CargarAsync();
        }

        private async void OnTareaSeleccionada(object? sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not Reporte reporte) return;

            ((CollectionView)sender!).SelectedItem = null;
            await Shell.Current.GoToAsync($"{nameof(ReporteDetallePage)}?id={reporte.Id}");
        }
    }
}