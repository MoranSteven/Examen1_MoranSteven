using SQLite;

namespace Examen1_MoranSteven.Models;

[Table("Variedad")]
public class Variedad
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [NotNull, MaxLength(40)]
    public string Color { get; set; } = string.Empty;

    public decimal LongitudMinCm { get; set; }
    public decimal LongitudMaxCm { get; set; }
}
