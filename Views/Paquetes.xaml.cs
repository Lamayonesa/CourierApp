using MiAppMaui.ViewModels;

namespace MiAppMaui;

public partial class Paquetes : ContentPage
{
    public Paquetes()
    {
        InitializeComponent();
        BindingContext = new PaqueteViewModel();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ((PaqueteViewModel)BindingContext).CargarAsync();
    }

    private async void OnRegistroSeleccionado(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not MiAppMaui.Models.Paquetes registro)
            return;

        ((PaqueteViewModel)BindingContext).EditarCommand.Execute(registro);
        await Contenido.ScrollToAsync(Formulario, ScrollToPosition.Start, animated: true);
    }
}
