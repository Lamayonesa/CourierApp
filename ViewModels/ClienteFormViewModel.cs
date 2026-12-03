
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiAppMaui.Models;
using MiAppMaui.Services;
using SQLite;

namespace MiAppMaui.ViewModels;

public partial class ClienteFormViewModel : ObservableObject
{
    // Expresiones regulares para validar los datos
    private static readonly Regex SoloLetras =
        new(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s]+$");

    private static readonly Regex DiezDigitos =
        new(@"^[0-9]{10}$");

    /*
     * Creación de propiedades con el atributo ObservableProperty.
     *
     * Nota: Los atributos proporcionan metadatos a clases,
     * métodos, propiedades y campos.
     * En C# se representan mediante corchetes [].
     *
     * ObservableProperty genera propiedades públicas
     * que notifican sus cambios a la interfaz.
     */

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsEdicion))]
    [NotifyPropertyChangedFor(nameof(Titulo))]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    private int id;

    public bool EsEdicion => Id != 0;
    public string Titulo => EsEdicion ? "Editar cliente" : "Nuevo cliente";
    public string TextoGuardar => EsEdicion ? "Guardar cambios" : "Registrar cliente";

    [RelayCommand]
    private void Nuevo() => Limpiar();

    [RelayCommand]
    private void Editar(Cliente? registro)
    {
        if (registro is null) return;
        Limpiar();
        Id = registro.Id;
        Nombre = registro.Nombre;
        Telefono = registro.Telefono;
        Direccion = registro.Direccion;
    }

    [RelayCommand]
    private async Task EliminarAsync(int? registroId)
    {
        if (registroId is not int id || !Clientes.Any(item => item.Id == id))
            return;

        var confirmado = await Shell.Current.DisplayAlertAsync(
            "Eliminar cliente", $"¿Deseas eliminar el cliente #{id}?", "Eliminar", "Cancelar");
        if (!confirmado)
            return;

        OperacionError = "";
        try
        {
            await CourierDatabase.Current.DeleteAsync<Cliente>(id);
            await CargarAsync();
            if (Id == id)
                Limpiar();
        }
        catch (Exception error) when (error is SQLiteException or InvalidOperationException)
        {
            OperacionError = error is InvalidOperationException ? error.Message : "No se pudo eliminar el registro.";
        }
    }

    [ObservableProperty] private string nombre = string.Empty;
    [ObservableProperty] private string telefono = string.Empty;
    [ObservableProperty] private string direccion = string.Empty;

    // Error messages (mensajes de error)
    [ObservableProperty] private string nombreError = string.Empty;
    [ObservableProperty] private string telefonoError = string.Empty;
    [ObservableProperty] private string direccionError = string.Empty;

    /*
     * Esto es una propiedad que contiene un objeto
     * de la clase ObservableCollection<string>.
     *
     * Permite almacenar una colección de textos y
     * notificar cuando agregamos o eliminamos elementos.
     *
     * Dato interesante:
     * get permite obtener la colección.
     *
     * Al no tener set, no podemos reemplazar la colección
     * mediante una asignación después de inicializarla.
     *
     * Sin embargo, sí podemos agregar o eliminar elementos
     * utilizando métodos como Add() y Remove().
     */

    public ObservableCollection<string> EstadosDisponibles { get; }
        = new() { "Activo", "Inactivo" };

    [ObservableProperty] private string operacionError = "";
    public ObservableCollection<Cliente> Clientes { get; } = new();

    public async Task CargarAsync()
    {
        try
        {
            var registros = await CourierDatabase.Current.ListAsync<Cliente>();
            Clientes.Clear();
            foreach (var registro in registros.OrderBy(item => item.Id))
                Clientes.Add(registro);
        }
        catch (SQLiteException)
        {
            OperacionError = "No se pudo leer la base de datos.";
        }
    }

    // Método para guardar los clientes
    [RelayCommand]
    private async Task GuardarAsync()
    {
        // Verificamos si los datos son correctos
        if (!Validar()) return;

        // Creación de un objeto de la clase Cliente
        var editando = EsEdicion;
        var existente = Clientes.FirstOrDefault(item => item.Id == Id);
        if (editando && existente is null)
        {
            await Shell.Current.DisplayAlertAsync("Registro no encontrado",
                "El registro ya no está disponible. Inicia uno nuevo.", "Aceptar");
            return;
        }

        // Copiamos los campos para que cancelar no modifique el registro original.
        var registro = new Cliente
        {
            Id = Id,
            Nombre = Nombre.Trim(),
            Telefono = Telefono.Trim(),
            Direccion = Direccion.Trim(),
        };

        OperacionError = "";
        try
        {
            await CourierDatabase.Current.SaveAsync(registro, Id);
            await CargarAsync();
        }
        catch (SQLiteException error) when (error.Result == SQLite3.Result.Constraint)
        {
            TelefonoError = "Ya existe un cliente con ese teléfono.";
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

    // Método general para validar todos los datos
    private bool Validar()
    {
        ValidarNombre();
        ValidarTelefono();
        ValidarDireccion();

        /*
         * IsNullOrEmpty comprueba si una cadena
         * está vacía o es null.
         *
         * All verifica que todos los mensajes
         * de error estén vacíos.
         *
         * Si todos están vacíos devuelve true.
         * Si alguno tiene un error devuelve false.
         */

        return new[]
        {
            NombreError,
            TelefonoError,
            DireccionError

        }.All(string.IsNullOrEmpty);
    }

    // Método para validar el nombre
    private void ValidarNombre()
    {
        if (string.IsNullOrWhiteSpace(Nombre) ||
            Nombre.Trim().Length is < 2 or > 50)
        {
            NombreError =
                "El nombre es obligatorio y debe tener entre 2 y 50 caracteres.";
        }
        else if (!SoloLetras.IsMatch(Nombre.Trim()))
        {
            NombreError =
                "El nombre solo puede contener letras y espacios.";
        }
        else
        {
            NombreError = string.Empty;
        }
    }

    // Método para validar el teléfono
    private void ValidarTelefono()
    {
        TelefonoError = DiezDigitos.IsMatch(Telefono.Trim())
            ? string.Empty
            : "El teléfono debe tener exactamente 10 dígitos.";
    }

    // Método para validar la dirección
    private void ValidarDireccion()
    {
        DireccionError =
            string.IsNullOrWhiteSpace(Direccion) ||
            Direccion.Trim().Length is < 5 or > 200
            ? "La dirección debe tener entre 5 y 200 caracteres."
            : string.Empty;
    }

    // Método para limpiar el formulario
    private void Limpiar()
    {
        // Limpiamos las propiedades del cliente
        OperacionError = "";
        Id = 0;
        Nombre = string.Empty;
        Telefono = string.Empty;
        Direccion = string.Empty;

        // Limpiamos los mensajes de error
        NombreError = string.Empty;
        TelefonoError = string.Empty;
        DireccionError = string.Empty;
    }
}
