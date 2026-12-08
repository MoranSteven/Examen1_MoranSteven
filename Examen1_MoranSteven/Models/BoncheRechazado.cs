namespace Examen1_MoranSteven.Models;

public class BoncheRechazado
{
    public Bonche Bonche { get; set; } = new();
    public string Variedad { get; set; } = string.Empty;
    public string CajaEtiqueta { get; set; } = string.Empty;
    public string Cliente { get; set; } = string.Empty;
}
