using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiAppMaui.Models;
using MiAppMaui.Services;
using SQLite;

namespace MiAppMaui.ViewModels;

public partial class PaqueteViewModel : ObservableObject
{
    // ObservableProperty genera propiedades que notifican sus cambios a la interfaz.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsEdicion))]
    [NotifyPropertyChangedFor(nameof(Titulo))]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    private int id;

    public bool EsEdicion => Id != 0;
    public string Titulo => EsEdicion ? "Editar paquete" : "Nuevo paquete";
    public string TextoGuardar => EsEdicion ? "Guardar cambios" : "Registrar paquete";

    [RelayCommand]
    private void Nuevo() => Limpiar();

    [RelayCommand]
    private void Editar(MiAppMaui.Models.Paquetes? registro)
    {
        if (registro is null) return;
        Limpiar();
        Id = registro.Id;
        Codigo = registro.Codigo;
        Descripcion = registro.Descripcion;
        Destinatario = registro.Destinatario;
        Destino = registro.Destino;
    }

    [RelayCommand]
    private async Task EliminarAsync(int? registroId)
    {
        if (registroId is not int id || !Paquetes.Any(item => item.Id == id))
            return;

        var confirmado = await Shell.Current.DisplayAlertAsync(
            "Eliminar paquete", $"¿Deseas eliminar el paquete #{id}?", "Eliminar", "Cancelar");
        if (!confirmado)
            return;

        OperacionError = "";
        try
        {
            await CourierDatabase.Current.DeleteAsync<MiAppMaui.Models.Paquetes>(id);
            await CargarAsync();
            if (Id == id)
                Limpiar();
        }
        catch (Exception error) when (error is SQLiteException or InvalidOperationException)
        {
            OperacionError = error is InvalidOperationException ? error.Message : "No se pudo eliminar el registro.";
        }
    }

    [ObservableProperty] private string codigo = "";
    [ObservableProperty] private string codigoError = "";
    [ObservableProperty] private string descripcion = string.Empty;
    [ObservableProperty] private string destinatario = string.Empty;
    [ObservableProperty] private string destino = string.Empty;

    // Mensajes de error para cada campo del formulario.
    [ObservableProperty] private string descripcionError = string.Empty;
    [ObservableProperty] private string destinatarioError = string.Empty;
    [ObservableProperty] private string destinoError = string.Empty;

    [ObservableProperty] private string operacionError = "";
    public ObservableCollection<MiAppMaui.Models.Paquetes> Paquetes { get; } = new();

    public async Task CargarAsync()
    {
        try
        {
            var registros = await CourierDatabase.Current.ListAsync<MiAppMaui.Models.Paquetes>();
            Paquetes.Clear();
            foreach (var registro in registros.OrderBy(item => item.Id))
                Paquetes.Add(registro);
        }
        catch (SQLiteException)
        {
            OperacionError = "No se pudo leer la base de datos.";
        }
    }

    // RelayCommand genera GuardarCommand para el botón del formulario.
    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (!Validar()) return;

        var editando = EsEdicion;
        var existente = Paquetes.FirstOrDefault(item => item.Id == Id);
        if (editando && existente is null)
        {
            await Shell.Current.DisplayAlertAsync("Registro no encontrado",
                "El registro ya no está disponible. Inicia uno nuevo.", "Aceptar");
            return;
        }

        // Copiamos los campos para que cancelar no modifique el registro original.
        var registro = new MiAppMaui.Models.Paquetes
        {
            Id = Id,
            Descripcion = Descripcion.Trim(),
            Destinatario = Destinatario.Trim(),
            Destino = Destino.Trim(),
            Codigo = Codigo.Trim().ToUpperInvariant(),
        };

        OperacionError = "";
        try
        {
            await CourierDatabase.Current.SaveAsync(registro, Id);
            await CargarAsync();
        }
        catch (SQLiteException error) when (error.Result == SQLite3.Result.Constraint)
        {
            CodigoError = "Ya existe un paquete con ese código.";
            return;
        }
        catch (Exception error) when (error is SQLiteException or InvalidOperationException)
        {
            OperacionError = error is InvalidOperationException ? error.Message : "No se pudo guardar el registro.";
            return;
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
        CodigoError = System.Text.RegularExpressions.Regex.IsMatch(Codigo.Trim(), @"^[A-Za-z0-9-]{3,24}$")
            ? "" : "Usa entre 3 y 24 letras, números o guiones.";
        ValidarDescripcion();
        ValidarDestinatario();
        ValidarDestino();

        // All devuelve true cuando todos los mensajes de error están vacíos.
        return new[] { CodigoError, DescripcionError, DestinatarioError, DestinoError }.All(string.IsNullOrEmpty);
    }

    private void ValidarDescripcion()
    {
        DescripcionError = string.IsNullOrWhiteSpace(Descripcion)
            ? "Este campo es obligatorio."
            : string.Empty;
    }

    private void ValidarDestinatario()
    {
        DestinatarioError = string.IsNullOrWhiteSpace(Destinatario)
            ? "Este campo es obligatorio."
            : string.Empty;
    }

    private void ValidarDestino()
    {
        DestinoError = string.IsNullOrWhiteSpace(Destino)
            ? "Este campo es obligatorio."
            : string.Empty;
    }

    // Limpiamos los datos y los errores después de registrar.
    private void Limpiar()
    {
        OperacionError = "";
        Id = 0;
        Codigo = "";
        CodigoError = "";
        Descripcion = string.Empty;
        Destinatario = string.Empty;
        Destino = string.Empty;

        DescripcionError = string.Empty;
        DestinatarioError = string.Empty;
        DestinoError = string.Empty;
    }
}
