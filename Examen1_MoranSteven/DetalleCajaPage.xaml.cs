using Examen1_MoranSteven.Models;
using Examen1_MoranSteven.Services;

namespace Examen1_MoranSteven;

public partial class DetalleCajaPage : ContentPage
{
    private readonly DatabaseService _database;
    private readonly int _cajaId;
    private Caja? _caja;

    public DetalleCajaPage(DatabaseService database, int cajaId)
    {
        InitializeComponent();
        _database = database;
        _cajaId = cajaId;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        try
        {
            _caja = await _database.ObtenerCajaAsync(_cajaId);
            if (_caja is null)
            {
                await DisplayAlert("Caja no encontrada", "La caja ya no existe.", "Aceptar");
                await Navigation.PopAsync();
                return;
            }

            Title = _caja.CodigoEtiqueta;
            EtiquetaLabel.Text = $"Caja {_caja.CodigoEtiqueta} ({_caja.TipoCaja})";
            ClienteLabel.Text = $"Cliente: {_caja.Cliente}";
            EstadoLabel.Text = _caja.Estado == "Cerrada"
                ? $"Cerrada · {_caja.FechaCierre:dd/MM/yyyy HH:mm}"
                : "Estado: Armando";
            var bonches = await _database.ObtenerBonchesAsync(_cajaId);
            var variedades = await _database.ObtenerVariedadesAsync();
            var porId = variedades.ToDictionary(v => v.Id, v => v.Nombre);
            var items = bonches.Select(b => new BoncheItem
            {
                Bonche = b,
                VariedadNombre = porId.TryGetValue(b.VariedadId, out var nombre) ? nombre : "Variedad desconocida",
                EstadoTexto = b.Rechazado ? "RECHAZADO" : "Aceptado",
                EstadoColor = b.Rechazado ? Color.FromArgb("#8C3544") : Color.FromArgb("#214B35"),
                Detalle = $"{b.Tallos} tallos · {b.LongitudCm:0.##} cm · Bloque {b.Bloque} · {b.Cosechador}",
                RechazoTexto = b.Rechazado ? $"Causa: {b.CausaRechazo}" : string.Empty
            }).ToList();
            BonchesList.ItemsSource = items;
            BonchesCountLabel.Text = bonches.Count.ToString();
            TallosCountLabel.Text = bonches.Sum(b => b.Tallos).ToString();
            VariedadesCountLabel.Text = bonches.Select(b => b.VariedadId).Distinct().Count().ToString();
            var cerrada = _caja.Estado == "Cerrada";
            AddBoncheButton.IsVisible = !cerrada;
            CloseButton.IsVisible = !cerrada;
            ReopenButton.IsVisible = cerrada;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error al cargar", $"No se pudo cargar el detalle: {ex.Message}", "Aceptar");
        }
    }

    private async void OnAddBoncheClicked(object sender, EventArgs e) =>
        await Navigation.PushAsync(new BoncheFormPage(_database, _cajaId));

    private async void OnEditBoxClicked(object sender, EventArgs e)
    {
        if (_caja is null)
            return;
        if (_caja.Estado == "Cerrada")
        {
            await DisplayAlert("Caja cerrada", "Reabra la caja indicando el motivo antes de editarla.", "Aceptar");
            return;
        }
        await Navigation.PushAsync(new CajaFormPage(_database, _caja));
    }

    private async void OnBoncheSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is BoncheItem item)
        {
            BonchesList.SelectedItem = null;
            if (_caja?.Estado == "Cerrada")
            {
                await DisplayAlert("Caja cerrada", "Reabra la caja indicando el motivo antes de editar un bonche.", "Aceptar");
                return;
            }
            await Navigation.PushAsync(new BoncheFormPage(_database, _cajaId, item.Bonche));
        }
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        try
        {
            await _database.CerrarCajaAsync(_cajaId);
            await CargarAsync();
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlert("No se puede cerrar", ex.Message, "Aceptar");
        }
    }

    private async void OnReopenClicked(object sender, EventArgs e)
    {
        var motivo = await DisplayPromptAsync("Reabrir caja", "Indique obligatoriamente el motivo de reapertura:", "Reabrir", "Cancelar", maxLength: 250);
        if (motivo is null)
            return;

        try
        {
            await _database.ReabrirCajaAsync(_cajaId, motivo);
            await CargarAsync();
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlert("No se pudo reabrir", ex.Message, "Aceptar");
        }
    }

    private class BoncheItem
    {
        public Bonche Bonche { get; set; } = new();
        public string VariedadNombre { get; set; } = string.Empty;
        public string EstadoTexto { get; set; } = string.Empty;
        public Color EstadoColor { get; set; } = Colors.Black;
        public string Detalle { get; set; } = string.Empty;
        public string RechazoTexto { get; set; } = string.Empty;
    }
}
