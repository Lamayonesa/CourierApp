using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiAppMaui.Models;
using MiAppMaui.Services;
using SQLite;
using Envio = MiAppMaui.Models.Paquetes;

namespace MiAppMaui.ViewModels;

public partial class TrackingViewModel : ObservableObject
{
    private const string Todos = "Todos";
    private const string SinVehiculo = "Sin vehículo (activos)";
    private readonly CourierDatabase database = CourierDatabase.Current;
    private List<Envio> allPackages = [];
    private List<Vehiculos> allVehicles = [];

    public string[] Filters { get; } =
        [Todos, Envio.Registrado, Envio.EnRuta, Envio.Entregado, Envio.Incidencia, SinVehiculo];
    public ObservableCollection<Envio> Packages { get; } = [];
    public ObservableCollection<Tracking> History { get; } = [];

    [ObservableProperty] private string query = "";
    [ObservableProperty] private string filter = Todos;
    [ObservableProperty] private string summary = "";
    [ObservableProperty] private string results = "";
    [ObservableProperty] private string error = "";
    [ObservableProperty] private string feedback = "";
    [ObservableProperty] private Envio? selectedPackage;
    [ObservableProperty] private string[] nextStatuses = [];
    [ObservableProperty] private string? nextStatus;
    [ObservableProperty] private List<Vehiculos> vehicles = [];
    [ObservableProperty] private Vehiculos? selectedVehicle;
    [ObservableProperty] private string note = "";
    [ObservableProperty] private bool hasSelection;
    [ObservableProperty] private bool canUpdate;


    partial void OnQueryChanged(string value) => ApplyFilter();
    partial void OnFilterChanged(string value) => ApplyFilter();

    public async Task LoadAsync()
    {
        try
        {
            var selectedId = SelectedPackage?.Id;
            allPackages = await database.ListAsync<Envio>();
            allVehicles = await database.ListAsync<Vehiculos>();
            Vehicles = [new Vehiculos { Placa = "Sin vehículo" }, .. allVehicles.OrderBy(item => item.Placa)];
            Summary = $"{allPackages.Count(item => item.Estado == Envio.EnRuta)} en ruta  ·  " +
                $"{allPackages.Count(item => item.Estado == Envio.Incidencia)} incidencias  ·  " +
                $"{allPackages.Count(NeedsVehicle)} sin vehículo";
            ApplyFilter(selectedId);

        }
        catch (SQLiteException)
        {
            Error = "No se pudo cargar el seguimiento.";
        }
    }

    private static bool NeedsVehicle(Envio item) => !item.VehiculoId.HasValue && item.Estado != Envio.Entregado;

    private void ApplyFilter() => ApplyFilter(SelectedPackage?.Id);

    private void ApplyFilter(int? selectedId)
    {
        var search = Query?.Trim() ?? "";
        var matches = allPackages.Where(item =>
            (Filter is null or Todos || (Filter == SinVehiculo ? NeedsVehicle(item) : item.Estado == Filter)) &&
            (item.Codigo.Contains(search, StringComparison.OrdinalIgnoreCase) ||
             item.Destinatario.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
             item.Destino.Contains(search, StringComparison.CurrentCultureIgnoreCase)))
            .OrderByDescending(item => item.Id).ToList();

        Packages.Clear();
        foreach (var package in matches)
            Packages.Add(package);

        SelectedPackage = matches.FirstOrDefault(item => item.Id == selectedId);
        Results = matches.Count == 1 ? "1 envío coincide" : $"{matches.Count} envíos coinciden";
    }

    partial void OnSelectedPackageChanged(Envio? value)
    {
        HasSelection = value is not null;
        NextStatuses = value is null ? [] : [.. Envio.AllowedStatuses(value.Estado)];
        NextStatus = NextStatuses.FirstOrDefault();
        SelectedVehicle = value is null ? null : Vehicles.FirstOrDefault(item => item.Id == (value.VehiculoId ?? 0));
        CanUpdate = NextStatuses.Length > 0;
        Note = "";
        Error = "";
        History.Clear();
        _ = LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        if (SelectedPackage is not { } package)
            return;

        try
        {
            var history = await database.HistoryAsync(package.Id);
            if (!ReferenceEquals(SelectedPackage, package))
                return;

            History.Clear();
            foreach (var record in history)
                History.Add(record);
        }
        catch (SQLiteException)
        {
            Error = "No se pudo cargar el historial.";
        }
    }

    [RelayCommand]
    private async Task UpdateAsync()
    {
        if (SelectedPackage is not { } package || string.IsNullOrWhiteSpace(NextStatus))
            return;

        Error = "";
        Feedback = "";

        try
        {
            await database.UpdateTrackingAsync(package.Id, package.Estado, package.VehiculoId, NextStatus,
                SelectedVehicle is { Id: > 0 } vehicle ? vehicle.Id : null, Note);
            await LoadAsync();
            Feedback = $"Seguimiento actualizado para {package.Codigo}.";
        }
        catch (InvalidOperationException error)
        {
            Error = error.Message;
        }
        catch (SQLiteException)
        {
            Error = "No se pudo guardar el seguimiento.";
        }

    }

    [RelayCommand]
    private async Task CopyManifestAsync()
    {
        var count = Packages.Count;
        if (count == 0)
        {
            Feedback = "No hay envíos en esta vista para copiar.";
            return;
        }

        var report = new StringBuilder("Código,Destinatario,Destino,Estado,Vehículo");
        foreach (var package in Packages)
        {
            var plate = allVehicles.FirstOrDefault(item => item.Id == package.VehiculoId)?.Placa ?? "";
            report.AppendLine().AppendJoin(',', Csv(package.Codigo), Csv(package.Destinatario),
                Csv(package.Destino), Csv(package.Estado), Csv(plate));
        }

        try
        {
            await Clipboard.Default.SetTextAsync(report.ToString());
            Feedback = count == 1 ? "Manifiesto copiado (1 envío)." : $"Manifiesto copiado ({count} envíos).";
        }
        catch (Exception)
        {
            Feedback = "No se pudo copiar el manifiesto al portapapeles.";
        }
    }

    private static string Csv(string value)
    {
        var text = value.TrimStart();
        if (text.Length > 0 && "=+-@".Contains(text[0]))
            value = "'" + value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
