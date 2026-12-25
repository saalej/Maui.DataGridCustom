using Maui.DataGrid;

namespace Prueba.Pantallas;

public class Producto
{
    public string Codigo { get; init; } = "";

    public string Nombre { get; init; } = "";

    public string Categoria { get; init; } = "";

    public decimal Precio { get; init; }

    public decimal Existencia { get; init; }

    public bool Activo { get; set; }
}

public partial class InventarioView : ContentView, IPantalla
{
    public InventarioView()
    {
        AlEnter = new Command<DataGridSearchEventArgs>(a => Registro.Anotar(
            a.Results.Count == 1
                ? $"Lector: agregaría {((Producto)a.Results[0]).Nombre}"
                : $"Enter con \"{a.Text}\": {a.Results.Count} resultados"));
        AlMarcar = new Command(() => Registro.Anotar($"Marcados: {Cuadricula!.CheckedItems.Count}"));
        AlActivar = new Command<DataGridCheckedEventArgs>(a => Registro.Anotar(
            a.Items is [Producto p] ? $"{p.Nombre} quedó {(a.IsChecked ? "activo" : "inactivo")}" : $"{a.Items.Count} productos quedaron {(a.IsChecked ? "activos" : "inactivos")}"));

        InitializeComponent();
    }

    public Command<DataGridSearchEventArgs> AlEnter { get; }

    public Command AlMarcar { get; }

    public Command<DataGridCheckedEventArgs> AlActivar { get; }

    public DataGrid Tabla => Cuadricula;

    public DataGridResponsiveMode ModoPropio => DataGridResponsiveMode.Auto;

    public void Cargar(int filas)
    {
        var azar = new Random(2);
        Cuadricula.CheckedItems.Clear();
        Cuadricula.ItemsSource = Enumerable.Range(1, filas).Select(i => new Producto
        {
            Codigo = "750" + (1000000 + i),
            Nombre = $"{Datos.Productos[i % Datos.Productos.Length]} {i}",
            Categoria = new[] { "Abarrotes", "Bebidas", "Salchichonería" }[azar.Next(3)],
            Precio = azar.Next(500, 30000) / 100m,
            Existencia = azar.Next(0, 120),
            Activo = i % 7 != 0,
        }).ToList();
    }

    private void AlPreguntar(object? sender, EventArgs e)
    {
        var nombres = Cuadricula.CheckedItems.OfType<Producto>().Take(5).Select(p => p.Nombre);
        Registro.Anotar($"{Cuadricula.CheckedItems.Count} marcados: {string.Join(", ", nombres)}");
    }
}
