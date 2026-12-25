using System.Globalization;
using Maui.DataGrid;

namespace Prueba.Pantallas;

public class Cliente
{
    public string Nombre { get; init; } = "";

    public string Telefono { get; init; } = "";

    public string Correo { get; init; } = "";

    public string Direccion { get; init; } = "";

    public decimal Saldo { get; init; }

    public DateTime? UltimaCompra { get; init; }

    public bool Debe => Saldo > 0;
}

public partial class ClientesView : ContentView, IPantalla
{
    private List<Cliente> _todos = [];
    private int _consulta;

    public ClientesView()
    {
        Buscar = new Command<string>(async texto => await Consultar(texto));
        Editar = new Command<Cliente>(c => Registro.Anotar($"Editar a {c.Nombre}"));
        Cobrar = new Command<Cliente>(c => Registro.Anotar($"Cobrar {c.Saldo.ToString("C2", CultureInfo.CurrentCulture)} a {c.Nombre}"));

        InitializeComponent();
    }

    public Command<string> Buscar { get; }

    public Command<Cliente> Editar { get; }

    public Command<Cliente> Cobrar { get; }

    public DataGrid Tabla => Cuadricula;

    public DataGridResponsiveMode ModoPropio => DataGridResponsiveMode.Auto;

    public void Cargar(int filas)
    {
        var azar = new Random(3);
        _todos = Enumerable.Range(1, filas).Select(i => new Cliente
        {
            Nombre = $"{Datos.Clientes[i % Datos.Clientes.Length]} {i}",
            Telefono = $"311 555 {i:0000}",
            Correo = $"cliente{i}@ejemplo.com",
            Direccion = i % 4 == 0
                ? $"Calle de las Flores número {i}, entre Avenida Principal y Callejón del Río, portón café junto a la tienda, colonia Centro"
                : $"Calle {i}, colonia Centro",
            Saldo = i % 3 == 0 ? azar.Next(100, 5000) : 0,
            UltimaCompra = i % 9 == 0 ? null : new DateTime(2026, 6, 1).AddDays(-i),
        }).ToList();
        Cuadricula.ItemsSource = _todos;
    }

    // Imita una consulta lenta: el texto lo resuelve la app, no la cuadrícula.
    private async Task Consultar(string? texto)
    {
        var numero = ++_consulta;
        Cuadricula.IsLoading = true;
        Registro.Anotar($"Consultando \"{texto}\"…");
        await Task.Delay(900);

        if (numero != _consulta)
        {
            return;
        }

        var compara = CultureInfo.CurrentCulture.CompareInfo;
        var hallados = _todos.Where(c => string.IsNullOrWhiteSpace(texto)
            || compara.IndexOf(c.Nombre, texto.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0).ToList();
        Cuadricula.ItemsSource = hallados;
        Cuadricula.IsLoading = false;
        Registro.Anotar($"La consulta devolvió {hallados.Count}");
    }
}
