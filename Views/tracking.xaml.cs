using MiAppMaui.ViewModels;

namespace MiAppMaui.Views;

public partial class tracking : ContentPage
{
    private readonly TrackingViewModel viewModel = new();

    public tracking()
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }
}
