using Examen1_MoranSteven.Models;
using Examen1_MoranSteven.Services;

namespace Examen1_MoranSteven;

public partial class MainPage : ContentPage
{
    private readonly DatabaseService _database;

    public MainPage(DatabaseService database)
    {
        InitializeComponent();
        _database = database;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await _database.InitializeAsync();
            var cajas = await _database.ObtenerCajasAsync();
            BoxesList.ItemsSource = cajas;
            BoxCountLabel.Text = cajas.Count == 1 ? "1 caja" : $"{cajas.Count} cajas";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error al cargar", $"No se pudieron cargar las cajas: {ex.Message}", "Aceptar");
        }
    }

    private async void OnNewBoxClicked(object sender, EventArgs e) =>
        await Navigation.PushAsync(new CajaFormPage(_database));

    private async void OnRejectedClicked(object sender, EventArgs e) =>
        await Navigation.PushAsync(new RechazosPage(_database));

    private async void OnLoadDemoClicked(object sender, EventArgs e)
    {
        var confirmar = await DisplayAlert("Cargar datos de prueba",
            "Se agregarán una caja QB abierta y una HB cerrada, claramente identificadas como DEMO, con bonches aceptados y rechazados. No se modificarán ni borrarán cajas existentes.",
            "Cargar", "Cancelar");
        if (!confirmar)
            return;

        try
        {
            var cargados = await _database.CargarDatosDemostracionAsync();
            if (!cargados)
            {
                await DisplayAlert("Datos demo existentes", "Ya hay registros DEMO en la base de datos; no se duplicaron.", "Aceptar");
                return;
            }

            var cajas = await _database.ObtenerCajasAsync();
            BoxesList.ItemsSource = cajas;
            BoxCountLabel.Text = cajas.Count == 1 ? "1 caja" : $"{cajas.Count} cajas";
            await DisplayAlert("Listo", "Se cargaron los ejemplos DEMO-QB-001 y DEMO-HB-001. Puede abrirlos desde la lista.", "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlert("No se pudieron cargar los datos", ex.Message, "Aceptar");
        }
    }

    private async void OnBoxSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is CajaResumen resumen)
        {
            BoxesList.SelectedItem = null;
            await Navigation.PushAsync(new DetalleCajaPage(_database, resumen.Caja.Id));
        }
    }
}
