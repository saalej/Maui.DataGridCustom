namespace Prueba;

public partial class App : Application
{
    public App() => InitializeComponent();

    protected override Window CreateWindow(IActivationState? activationState)
        => new(new MainPage()) { Title = "Prueba DataGrid", Width = 1280, Height = 800 };
}
