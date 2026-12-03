
using MiAppMaui.ViewModels;

namespace MiAppMaui.Views;

public partial class cliente : ContentPage
{
    public cliente()
    {
        InitializeComponent();

        // Conectamos el XAML con el ViewModel
        BindingContext = new ClienteFormViewModel();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ((ClienteFormViewModel)BindingContext).CargarAsync();
    }

    private async void OnRegistroSeleccionado(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not MiAppMaui.Models.Cliente registro)
            return;

        ((ClienteFormViewModel)BindingContext).EditarCommand.Execute(registro);
        await Contenido.ScrollToAsync(Formulario, ScrollToPosition.Start, animated: true);
    }
}
