using SQLite;

namespace MiAppMaui.Models;

[Table("Paquetes")]
public class Paquetes
{
    public const string Registrado = "Registrado";
    public const string EnRuta = "En ruta";
    public const string Entregado = "Entregado";
    public const string Incidencia = "Incidencia";

    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    [NotNull, Unique] public string Codigo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Destinatario { get; set; } = "";
    public string Destino { get; set; } = "";
    public string Estado { get; set; } = Registrado;
    [Indexed] public int? VehiculoId { get; set; }

    [Ignore] public string Resumen => $"{Codigo} · {Destinatario} · {Estado}";

    public static IReadOnlyList<string> AllowedStatuses(string current) => current switch
    {
        Registrado => [Registrado, EnRuta, Incidencia],
        EnRuta => [EnRuta, Entregado, Incidencia],
        Incidencia => [Incidencia, EnRuta],
        Entregado => [],
        _ => []
    };

    public static bool AllowsTransition(string current, string next) => AllowedStatuses(current).Contains(next);
}
