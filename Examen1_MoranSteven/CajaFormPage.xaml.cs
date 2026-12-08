using Examen1_MoranSteven.Models;
using Examen1_MoranSteven.Services;

namespace Examen1_MoranSteven;

public partial class CajaFormPage : ContentPage
{
    private readonly DatabaseService _database;
    private readonly Caja? _caja;

    public CajaFormPage(DatabaseService database, Caja? caja = null)
    {
        InitializeComponent();
        _database = database;
        _caja = caja;
        if (_caja is not null)
        {
            Title = "Editar caja";
            PageHeading.Text = "Editar caja";
            ClienteEntry.Text = _caja.Cliente;
            EtiquetaEntry.Text = _caja.CodigoEtiqueta;
            TipoPicker.SelectedItem = _caja.TipoCaja;
        }
        else
        {
            TipoPicker.SelectedIndex = 0;
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        var caja = new Caja
        {
            Id = _caja?.Id ?? 0,
            Cliente = ClienteEntry.Text?.Trim() ?? string.Empty,
            CodigoEtiqueta = EtiquetaEntry.Text?.Trim() ?? string.Empty,
            TipoCaja = TipoPicker.SelectedItem?.ToString() ?? string.Empty
        };

        try
        {
            await _database.GuardarCajaAsync(caja);
            await Navigation.PopAsync();
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlert("Datos inválidos", ex.Message, "Aceptar");
        }
        catch (SQLite.SQLiteException ex)
        {
            await DisplayAlert("No se pudo guardar", ex.Result == SQLite.SQLite3.Result.Constraint
                ? "Ese código de etiqueta ya está registrado. Use uno distinto."
                : $"Ocurrió un error de base de datos: {ex.Message}", "Aceptar");
        }
    }
}
