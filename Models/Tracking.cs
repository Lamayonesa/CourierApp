using SQLite;

namespace MiAppMaui.Models;

[Table("EventosTracking")]
public class Tracking
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    [Indexed] public int PaqueteId { get; set; }
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
    public string Estado { get; set; } = "";
    public string Placa { get; set; } = "";
    public string Nota { get; set; } = "";

    [Ignore] public string FechaLocal => DateTime.SpecifyKind(FechaUtc, DateTimeKind.Utc)
        .ToLocalTime().ToString("dd/MM/yyyy HH:mm");
}
