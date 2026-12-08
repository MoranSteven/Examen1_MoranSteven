using Examen1_MoranSteven.Models;
using Examen1_MoranSteven.Services;
using System.Globalization;

namespace Examen1_MoranSteven;

public partial class BoncheFormPage : ContentPage
{
    private readonly DatabaseService _database;
    private readonly int _cajaId;
    private readonly Bonche? _bonche;
    private IReadOnlyList<Variedad> _variedades = Array.Empty<Variedad>();

    public BoncheFormPage(DatabaseService database, int cajaId, Bonche? bonche = null)
    {
        InitializeComponent();
        _database = database;
        _cajaId = cajaId;
        _bonche = bonche;
        if (_bonche is not null)
        {
            Title = "Editar bonche";
            PageHeading.Text = "Editar bonche";
            BloqueEntry.Text = _bonche.Bloque;
            CosechadorEntry.Text = _bonche.Cosechador;
            TallosEntry.Text = _bonche.Tallos.ToString(CultureInfo.CurrentCulture);
            LongitudEntry.Text = _bonche.LongitudCm.ToString(CultureInfo.CurrentCulture);
            RechazadoCheck.IsChecked = _bonche.Rechazado;
            CausaEntry.Text = _bonche.CausaRechazo;
            SetRejectionVisibility(_bonche.Rechazado);
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            _variedades = await _database.ObtenerVariedadesAsync();
            VariedadPicker.ItemsSource = _variedades.ToList();
            if (_bonche is not null)
                VariedadPicker.SelectedItem = _variedades.FirstOrDefault(v => v.Id == _bonche.VariedadId);
            else if (_variedades.Count > 0)
                VariedadPicker.SelectedIndex = 0;
            ActualizarRangoLongitud();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error al cargar", $"No se pudieron cargar las variedades: {ex.Message}", "Aceptar");
        }
    }

    private void OnRejectedChanged(object sender, CheckedChangedEventArgs e) => SetRejectionVisibility(e.Value);

    private void OnVariedadChanged(object sender, EventArgs e) => ActualizarRangoLongitud();

    private void ActualizarRangoLongitud()
    {
        if (VariedadPicker.SelectedItem is Variedad variedad)
            RangoLongitudLabel.Text = $"Longitud permitida: {variedad.LongitudMinCm:0.##}–{variedad.LongitudMaxCm:0.##} cm";
        else
            RangoLongitudLabel.Text = string.Empty;
    }

    private void SetRejectionVisibility(bool visible)
    {
        CausaLabel.IsVisible = visible;
        CausaEntry.IsVisible = visible;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (!int.TryParse(TallosEntry.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var tallos)
            || !decimal.TryParse(LongitudEntry.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var longitud))
        {
            await DisplayAlert("Datos inválidos", "Ingrese una cantidad de tallos y una longitud numéricas.", "Aceptar");
            return;
        }

        var bonche = new Bonche
        {
            Id = _bonche?.Id ?? 0,
            CajaId = _cajaId,
            VariedadId = (VariedadPicker.SelectedItem as Variedad)?.Id ?? 0,
            Bloque = BloqueEntry.Text?.Trim() ?? string.Empty,
            Cosechador = CosechadorEntry.Text?.Trim() ?? string.Empty,
            Tallos = tallos,
            LongitudCm = longitud,
            Rechazado = RechazadoCheck.IsChecked,
            CausaRechazo = CausaEntry.Text?.Trim()
        };

        try
        {
            await _database.GuardarBoncheAsync(bonche);
            await Navigation.PopAsync();
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlert("No se pudo guardar el bonche", ex.Message, "Aceptar");
        }
        catch (SQLite.SQLiteException ex)
        {
            await DisplayAlert("Error de base de datos", ex.Message, "Aceptar");
        }
    }
}
