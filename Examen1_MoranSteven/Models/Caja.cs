using SQLite;

namespace Examen1_MoranSteven.Models;

[Table("Caja")]
public class Caja
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, MaxLength(120)]
    public string Cliente { get; set; } = string.Empty;

    [NotNull, MaxLength(2)]
    public string TipoCaja { get; set; } = "QB";

    [NotNull, Indexed(Unique = true), MaxLength(60)]
    public string CodigoEtiqueta { get; set; } = string.Empty;

    [NotNull, MaxLength(12)]
    public string Estado { get; set; } = "Armando";

    public DateTime? FechaCierre { get; set; }

    [MaxLength(250)]
    public string? MotivoReapertura { get; set; }
}
