using Maui.DataGrid;

namespace Prueba.Pantallas;

public class Orden
{
    public int Folio { get; init; }

    public int Mesa { get; init; }

    public string Zona { get; init; } = "";

    public string Observaciones { get; init; } = "";

    public decimal Total { get; init; }
}

public partial class OrdenesView : ContentView, IPantalla
{
    private static readonly string[] Notas =
    [
        "",
        "Sin cebolla.",
        "Salsa aparte y los limones partidos.",
        "Sin cebolla, salsa aparte y entregar en la entrada lateral del local; preguntar por recepción antes de subir.",
        "Alergia al cacahuate: revisar el aderezo. Servir primero las bebidas, después la entrada y esperar a que avisen para el plato fuerte. Cuenta separada en tres partes, una con factura.",
    ];

    public OrdenesView()
    {
        Abrir = new Command<object>(o => Registro.Anotar($"Abrir orden {((Orden)o).Folio}"));
        Cobrar = new Command<Orden>(o => Registro.Anotar($"Cobrar orden {o.Folio}, mesa {o.Mesa}"));

        InitializeComponent();
    }

    public Command<object> Abrir { get; }

    public Command<Orden> Cobrar { get; }

    public DataGrid Tabla => Cuadricula;

    public DataGridResponsiveMode ModoPropio => DataGridResponsiveMode.Auto;

    public void Cargar(int filas)
    {
        var azar = new Random(4);
        Cuadricula.ItemsSource = Enumerable.Range(1, filas).Select(i => new Orden
        {
            Folio = 500 + i,
            Mesa = azar.Next(1, 20),
            Zona = new[] { "Terraza", "Salón", "Barra" }[azar.Next(3)],
            Observaciones = Notas[i % Notas.Length],
            Total = azar.Next(8000, 90000) / 100m,
        }).ToList();
    }
}
