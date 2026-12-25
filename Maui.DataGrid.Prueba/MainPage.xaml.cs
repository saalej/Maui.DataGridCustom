using Maui.DataGrid;
using Prueba.Pantallas;

namespace Prueba;

public partial class MainPage : ContentPage
{
    private static readonly int[] Cantidades = [30, 0, 500, 2000];
    private static readonly double[] Anchos = [-1, 900, 700, 500];

    private readonly Dictionary<Button, Func<View>> _crear;
    private readonly Dictionary<Button, View> _pantallas = [];
    private int _acciones;

    public MainPage()
    {
        InitializeComponent();

        _crear = new()
        {
            [BotonNotas] = () => new NotasView(),
            [BotonInventario] = () => new InventarioView(),
            [BotonClientes] = () => new ClientesView(),
            [BotonOrdenes] = () => new OrdenesView(),
        };

        Registro.Anotado = texto => Estado.Text = $"{++_acciones}. {texto}";

        Modo.ItemsSource = new[] { "Como la pantalla", "Apagado", "Auto", "Desplazar", "Angosto" };
        Ancho.ItemsSource = new[] { "Toda la ventana", "900", "700", "500" };
        Filas.ItemsSource = Cantidades.Select(c => c.ToString()).ToList();
        Tema.ItemsSource = new[] { "El de Windows", "Claro", "Oscuro" };
        Modo.SelectedIndex = Ancho.SelectedIndex = Filas.SelectedIndex = Tema.SelectedIndex = 0;

        Mostrar(BotonNotas);
    }

    private IPantalla? Actual => Zona.Content as IPantalla;

    private void AlElegirPantalla(object? sender, EventArgs e) => Mostrar((Button)sender!);

    private void Mostrar(Button boton)
    {
        if (!_pantallas.TryGetValue(boton, out var vista))
        {
            vista = _crear[boton]();
            _pantallas[boton] = vista;
            ((IPantalla)vista).Cargar(Cantidades[Math.Max(0, Filas.SelectedIndex)]);
        }

        Zona.Content = vista;

        foreach (var otro in _crear.Keys)
        {
            otro.Opacity = otro == boton ? 1 : 0.55;
        }

        AlCambiarModo(null, EventArgs.Empty);
        AlCambiarCargando(null, new ToggledEventArgs(Cargando.IsToggled));
    }

    private void AlCambiarModo(object? sender, EventArgs e)
    {
        if (Actual is not { } pantalla)
        {
            return;
        }

        pantalla.Tabla.ResponsiveMode = Modo.SelectedIndex switch
        {
            1 => DataGridResponsiveMode.None,
            2 => DataGridResponsiveMode.Auto,
            3 => DataGridResponsiveMode.Scroll,
            4 => DataGridResponsiveMode.Compact,
            _ => pantalla.ModoPropio,
        };
    }

    private void AlCambiarAncho(object? sender, EventArgs e)
    {
        var ancho = Anchos[Math.Max(0, Ancho.SelectedIndex)];
        Zona.WidthRequest = ancho;
        Zona.HorizontalOptions = ancho < 0 ? LayoutOptions.Fill : LayoutOptions.Start;
    }

    private void AlCambiarFilas(object? sender, EventArgs e)
    {
        foreach (var vista in _pantallas.Values)
        {
            ((IPantalla)vista).Cargar(Cantidades[Math.Max(0, Filas.SelectedIndex)]);
        }
    }

    private void AlCambiarTema(object? sender, EventArgs e)
        => Application.Current!.UserAppTheme = Tema.SelectedIndex switch
        {
            1 => AppTheme.Light,
            2 => AppTheme.Dark,
            _ => AppTheme.Unspecified,
        };

    private void AlCambiarCargando(object? sender, ToggledEventArgs e)
    {
        if (Actual is { } pantalla)
        {
            pantalla.Tabla.IsLoading = e.Value;
        }
    }
}
