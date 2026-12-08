namespace Examen1_MoranSteven.Models;

public class CajaResumen
{
    public Caja Caja { get; set; } = new();
    public int TotalBonches { get; set; }
    public int TotalTallos { get; set; }
    public int VariedadesDistintas { get; set; }

    public string Resumen => $"{Caja.TipoCaja} · {Caja.Estado} · {TotalBonches} bonches · {TotalTallos} tallos";
}
