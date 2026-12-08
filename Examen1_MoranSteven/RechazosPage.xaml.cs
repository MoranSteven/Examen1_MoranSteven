using Examen1_MoranSteven.Services;

namespace Examen1_MoranSteven;

public partial class RechazosPage : ContentPage
{
    private readonly DatabaseService _database;

    public RechazosPage(DatabaseService database)
    {
        InitializeComponent();
        _database = database;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var rejects = await _database.ObtenerRechazosAsync();
            RejectsList.ItemsSource = rejects.Select(r => new RechazoItem
            {
                Variedad = r.Variedad,
                CajaInfo = $"Caja {r.CajaEtiqueta} · Cliente: {r.Cliente}",
                BoncheInfo = $"{r.Bonche.Tallos} tallos · {r.Bonche.LongitudCm:0.##} cm · Bloque {r.Bonche.Bloque} · {r.Bonche.Cosechador}",
                Causa = $"Causa: {r.Bonche.CausaRechazo}"
            }).ToList();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error al cargar", $"No se pudieron cargar los rechazos: {ex.Message}", "Aceptar");
        }
    }

    private class RechazoItem
    {
        public string Variedad { get; set; } = string.Empty;
        public string CajaInfo { get; set; } = string.Empty;
        public string BoncheInfo { get; set; } = string.Empty;
        public string Causa { get; set; } = string.Empty;
    }
}
