using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiAppMaui.Models;
using MiAppMaui.Services;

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

        var registro = Paquetes.FirstOrDefault(item => item.Id == id);
        if (registro is not null && Paquetes.Remove(registro) && Id == id)
            Limpiar();
    }

    [ObservableProperty] private string descripcion = string.Empty;
    [ObservableProperty] private string destinatario = string.Empty;
    [ObservableProperty] private string destino = string.Empty;

    // Mensajes de error para cada campo del formulario.
    [ObservableProperty] private string descripcionError = string.Empty;
    [ObservableProperty] private string destinatarioError = string.Empty;
    [ObservableProperty] private string destinoError = string.Empty;

    // La colección compartida avisa a la lista cuando se registra un paquete.
    public ObservableCollection<MiAppMaui.Models.Paquetes> Paquetes => MemoriaService.Paquetes;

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
            Estado = existente?.Estado ?? "Pendiente",
        };

        if (editando)
        {
            // Reemplazar notifica a la lista y conserva el identificador.
            Paquetes[Paquetes.IndexOf(existente!)] = registro;
        }
        else
        {
            MemoriaService.AgregarPaquetes(registro);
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
        ValidarDescripcion();
        ValidarDestinatario();
        ValidarDestino();

        // All devuelve true cuando todos los mensajes de error están vacíos.
        return new[] { DescripcionError, DestinatarioError, DestinoError }.All(string.IsNullOrEmpty);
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
        Id = 0;
        Descripcion = string.Empty;
        Destinatario = string.Empty;
        Destino = string.Empty;

        DescripcionError = string.Empty;
        DestinatarioError = string.Empty;
        DestinoError = string.Empty;
    }
}
