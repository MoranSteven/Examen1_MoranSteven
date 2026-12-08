using Examen1_MoranSteven.Services;

namespace Examen1_MoranSteven;

public partial class App : Application
{
    private readonly DatabaseService _database;

    public App()
    {
        UserAppTheme = AppTheme.Light;
        InitializeComponent();
        _database = new DatabaseService(Path.Combine(FileSystem.AppDataDirectory, "finca-rosas.db3"));
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new NavigationPage(new MainPage(_database)));
    }
}