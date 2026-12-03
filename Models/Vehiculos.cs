using SQLite;

namespace MiAppMaui.Models;

[Table("Vehiculos")]
public class Vehiculos
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    [NotNull, Unique] public string Placa { get; set; } = string.Empty;
    public string Chasis { get; set; } = string.Empty;
}
