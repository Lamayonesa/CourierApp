using MiAppMaui.Models;
using SQLite;
using Envio = MiAppMaui.Models.Paquetes;

namespace MiAppMaui.Services;

public sealed class CourierDatabase(string path)
{
    public static CourierDatabase Current { get; } =
        new(Path.Combine(FileSystem.AppDataDirectory, "courier.db3"));

    private readonly Lazy<SQLiteAsyncConnection> connection = new(() => new(path));
    private readonly SemaphoreSlim initialization = new(1);
    private bool ready;

    public async Task InitializeAsync()
    {
        await initialization.WaitAsync();
        try
        {
            if (ready)
                return;

            await connection.Value.ExecuteAsync("PRAGMA foreign_keys = ON");
            await connection.Value.CreateTableAsync<Cliente>();
            await connection.Value.CreateTableAsync<Vehiculos>();
            await connection.Value.CreateTableAsync<Envio>();
            await connection.Value.CreateTableAsync<Tracking>();
            await connection.Value.ExecuteAsync("""
                CREATE TRIGGER IF NOT EXISTS tracking_guard
                BEFORE INSERT ON EventosTracking
                WHEN NOT EXISTS (SELECT 1 FROM Paquetes WHERE Id = NEW.PaqueteId)
                BEGIN SELECT RAISE(ABORT, 'Paquete no disponible'); END
                """);
            ready = true;
        }
        finally
        {
            initialization.Release();
        }
    }

    public async Task<List<T>> ListAsync<T>() where T : new()
    {
        await InitializeAsync();
        return await connection.Value.Table<T>().ToListAsync();
    }

    public async Task SaveAsync<T>(T record, int id) where T : class
    {
        await InitializeAsync();
        await connection.Value.RunInTransactionAsync(db =>
        {
            if (id == 0)
            {
                db.Insert(record);
                if (record is Envio nuevo)
                    db.Insert(new Tracking { PaqueteId = nuevo.Id, Estado = nuevo.Estado, Nota = "Envío registrado" });

                return;
            }

            var changed = record is Envio envio
                ? db.Execute("UPDATE Paquetes SET Codigo = ?, Descripcion = ?, Destinatario = ?, Destino = ? WHERE Id = ?",
                    envio.Codigo, envio.Descripcion, envio.Destinatario, envio.Destino, id)
                : db.Update(record);

            if (changed == 0)
                throw new InvalidOperationException("El registro ya no está disponible.");
        });
    }

    public async Task DeleteAsync<T>(int id) where T : new()
    {
        await InitializeAsync();
        await connection.Value.RunInTransactionAsync(db =>
        {
            if (typeof(T) == typeof(Envio))
                db.Execute("DELETE FROM EventosTracking WHERE PaqueteId = ?", id);

            if (typeof(T) == typeof(Vehiculos) &&
                db.ExecuteScalar<int>("SELECT count(*) FROM Paquetes WHERE VehiculoId = ? AND Estado != ?", id, Envio.Entregado) > 0)
                throw new InvalidOperationException("El vehículo tiene envíos activos. Reasígnalos antes de eliminarlo.");

            if (typeof(T) == typeof(Vehiculos))
                db.Execute("UPDATE Paquetes SET VehiculoId = NULL WHERE VehiculoId = ?", id);

            db.Delete<T>(id);
        });
    }

    public async Task<List<Tracking>> HistoryAsync(int packageId)
    {
        await InitializeAsync();
        return await connection.Value.Table<Tracking>().Where(item => item.PaqueteId == packageId)
            .OrderByDescending(item => item.Id).ToListAsync();
    }

    public async Task UpdateTrackingAsync(int packageId, string expectedStatus, int? expectedVehicleId,
        string status, int? vehicleId, string note)
    {
        await InitializeAsync();
        await connection.Value.RunInTransactionAsync(db =>
        {
            var package = db.Find<Envio>(packageId)
                ?? throw new InvalidOperationException("El envío ya no está disponible.");

            if (package.Estado != expectedStatus || package.VehiculoId != expectedVehicleId)
                throw new InvalidOperationException("El envío cambió. Vuelve a seleccionarlo.");

            if (!Envio.AllowsTransition(package.Estado, status))
                throw new InvalidOperationException("Ese cambio de estado no está permitido.");

            var vehicle = vehicleId.HasValue ? db.Find<Vehiculos>(vehicleId.Value) : null;
            if (vehicleId.HasValue && vehicle is null)
                throw new InvalidOperationException("El vehículo seleccionado ya no está disponible.");

            if ((status == Envio.EnRuta || status == Envio.Entregado) && vehicle is null)
                throw new InvalidOperationException("Asigna un vehículo para continuar.");

            if (status == Envio.Incidencia && string.IsNullOrWhiteSpace(note))
                throw new InvalidOperationException("Describe qué ocurrió con el envío.");

            if (status == package.Estado && vehicleId == package.VehiculoId && string.IsNullOrWhiteSpace(note))
                throw new InvalidOperationException("Cambia el estado o el vehículo, o escribe una nota.");

            package.Estado = status;
            package.VehiculoId = vehicleId;
            db.Update(package);
            db.Insert(new Tracking
            {
                PaqueteId = packageId,
                Estado = status,
                Placa = vehicle?.Placa ?? "",
                Nota = string.IsNullOrWhiteSpace(note) ? "Despacho actualizado" : note.Trim()
            });
        });
    }
}
