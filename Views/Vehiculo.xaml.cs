using MiAppMaui.ViewModels;

namespace MiAppMaui.Views;

public partial class Vehiculo : ContentPage
{
    public Vehiculo()
    {
        InitializeComponent();
        BindingContext = new VehiculoFormViewModel();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ((VehiculoFormViewModel)BindingContext).CargarAsync();
    }

    private async void OnRegistroSeleccionado(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not MiAppMaui.Models.Vehiculos registro)
            return;

        ((VehiculoFormViewModel)BindingContext).EditarCommand.Execute(registro);
        await Contenido.ScrollToAsync(Formulario, ScrollToPosition.Start, animated: true);
    }
}
