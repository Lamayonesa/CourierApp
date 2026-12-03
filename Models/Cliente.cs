using SQLite;


namespace MiAppMaui.Models
{
    [Table("Clientes")]
    public class Cliente
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        [NotNull, Unique] public string Telefono { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
    }
}
