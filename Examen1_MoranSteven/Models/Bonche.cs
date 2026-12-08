using SQLite;

namespace Examen1_MoranSteven.Models;

[Table("Bonche")]
public class Bonche
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int CajaId { get; set; }

    [Indexed]
    public int VariedadId { get; set; }

    [NotNull, MaxLength(80)]
    public string Bloque { get; set; } = string.Empty;

    [NotNull, MaxLength(100)]
    public string Cosechador { get; set; } = string.Empty;

    public int Tallos { get; set; }
    public decimal LongitudCm { get; set; }
    public bool Rechazado { get; set; }

    [MaxLength(250)]
    public string? CausaRechazo { get; set; }
}
