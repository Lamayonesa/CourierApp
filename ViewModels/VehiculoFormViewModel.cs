using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiAppMaui.Models;
using MiAppMaui.Services;

namespace MiAppMaui.ViewModels;

public partial class VehiculoFormViewModel : ObservableObject
{
    // ObservableProperty genera propiedades que notifican sus cambios a la interfaz.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsEdicion))]
    [NotifyPropertyChangedFor(nameof(Titulo))]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    private int id;

    public bool EsEdicion => Id != 0;
    public string Titulo => EsEdicion ? "Editar vehículo" : "Nuevo vehículo";
    public string TextoGuardar => EsEdicion ? "Guardar cambios" : "Registrar vehículo";

    [RelayCommand]
    private void Nuevo() => Limpiar();

    [RelayCommand]
    private void Editar(Vehiculos? registro)
    {
        if (registro is null) return;
        Limpiar();
        Id = registro.Id;
        Placa = registro.Placa;
        Chasis = registro.Chasis;
    }

    [RelayCommand]
    private async Task EliminarAsync(int? registroId)
    {
        if (registroId is not int id || !Vehiculos.Any(item => item.Id == id))
            return;

        var confirmado = await Shell.Current.DisplayAlertAsync(
            "Eliminar vehículo", $"¿Deseas eliminar el vehículo #{id}?", "Eliminar", "Cancelar");
        if (!confirmado)
            return;

        var registro = Vehiculos.FirstOrDefault(item => item.Id == id);
        if (registro is not null && Vehiculos.Remove(registro) && Id == id)
            Limpiar();
    }

    [ObservableProperty] private string placa = string.Empty;
    [ObservableProperty] private string chasis = string.Empty;

    // Mensajes de error para cada campo del formulario.
    [ObservableProperty] private string placaError = string.Empty;
    [ObservableProperty] private string chasisError = string.Empty;

    // Mostramos la misma colección que utiliza el servicio de memoria.
    public ObservableCollection<Vehiculos> Vehiculos => MemoriaService.Vehiculos;

    // RelayCommand genera GuardarCommand para el botón del formulario.
    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (!Validar()) return;

        var editando = EsEdicion;
        var existente = Vehiculos.FirstOrDefault(item => item.Id == Id);
        if (editando && existente is null)
        {
            await Shell.Current.DisplayAlertAsync("Registro no encontrado",
                "El registro ya no está disponible. Inicia uno nuevo.", "Aceptar");
            return;
        }

        // Copiamos los campos para que cancelar no modifique el registro original.
        var registro = new Vehiculos
        {
            Id = Id,
            Placa = Placa.Trim(),
            Chasis = Chasis.Trim(),
        };

        if (editando)
        {
            // Reemplazar notifica a la lista y conserva el identificador.
            Vehiculos[Vehiculos.IndexOf(existente!)] = registro;
        }
        else
        {
            MemoriaService.AgregarVehiculos(registro);
        }

        await Shell.Current.DisplayAlertAsync(
            editando ? "Cambios guardados" : "Registro creado",
            editando ? "El registro fue actualizado correctamente." : "El registro fue agregado correctamente.",
            "Aceptar");

        Limpiar();
    }

    // Validamos todos los campos antes de guardar.
    private bool Validar()
    {
        ValidarPlaca();
        ValidarChasis();

        // All devuelve true cuando todos los mensajes de error están vacíos.
        return new[] { PlacaError, ChasisError }.All(string.IsNullOrEmpty);
    }

    private void ValidarPlaca()
    {
        PlacaError = string.IsNullOrWhiteSpace(Placa)
            ? "Este campo es obligatorio."
            : string.Empty;
    }

    private void ValidarChasis()
    {
        ChasisError = string.IsNullOrWhiteSpace(Chasis)
            ? "Este campo es obligatorio."
            : string.Empty;
    }

    // Limpiamos los datos y los errores después de registrar.
    private void Limpiar()
    {
        Id = 0;
        Placa = string.Empty;
        Chasis = string.Empty;

        PlacaError = string.Empty;
        ChasisError = string.Empty;
    }
}
