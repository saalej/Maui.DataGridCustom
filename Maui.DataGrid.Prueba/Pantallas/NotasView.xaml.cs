using System.ComponentModel;
using System.Runtime.CompilerServices;
using Maui.DataGrid;

namespace Prueba.Pantallas;

public class Nota : INotifyPropertyChanged
{
    private bool _cancelada;

    public int Folio { get; init; }

    public DateTime Fecha { get; init; }

    public string Cliente { get; init; } = "";

    public string Tipo { get; init; } = "";

    public decimal Total { get; init; }

    public decimal Efectivo { get; init; }

    public decimal Debito { get; init; }

    public decimal Credito { get; init; }

    public decimal Transferencia { get; init; }

    public decimal Propina { get; init; }

    public bool Cancelada
    {
        get => _cancelada;
        set
        {
            _cancelada = value;
            Avisar();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Avisar([CallerMemberName] string? nombre = null) => PropertyChanged?.Invoke(this, new(nombre));
}

public partial class NotasView : ContentView, IPantalla
{
    public NotasView()
    {
        AlTocarFila = new Command<object>(o => Registro.Anotar($"Tocó la fila del folio {((Nota)o).Folio}"));
        Ver = new Command<Nota>(n => Registro.Anotar($"Ver folio {n.Folio}"));
        Imprimir = new Command<Nota>(n => Registro.Anotar($"Imprimir folio {n.Folio}"));
        Cancelar_ = new Command<Nota>(CancelarNota);

        InitializeComponent();

        // Las canceladas no cuentan en los totales y no se pueden volver a cancelar.
        Cuadricula.SummaryExcludeRule = o => ((Nota)o).Cancelada;
        Cancelar.StateSelector = o => ((Nota)o).Cancelada
            ? new DataGridActionState { Status = DataGridActionStatus.Disabled, Reason = "La nota ya está cancelada" }
            : DataGridActionState.Normal;
    }

    public Command<object> AlTocarFila { get; }

    public Command<Nota> Ver { get; }

    public Command<Nota> Imprimir { get; }

    public Command<Nota> Cancelar_ { get; }

    public DataGrid Tabla => Cuadricula;

    public DataGridResponsiveMode ModoPropio => DataGridResponsiveMode.Auto;

    public void Cargar(int filas)
    {
        var azar = new Random(1);
        Cuadricula.ItemsSource = Enumerable.Range(1, filas).Select(i =>
        {
            var total = azar.Next(5000, 250000) / 100m;
            var forma = azar.Next(4);
            return new Nota
            {
                Folio = 1000 + i,
                Fecha = new DateTime(2026, 1, 1, 9, 0, 0).AddHours(i * 5),
                Cliente = Datos.Clientes[azar.Next(Datos.Clientes.Length)],
                Tipo = new[] { "Mesa", "Llevar", "Domicilio" }[azar.Next(3)],
                Total = total,
                Efectivo = forma == 0 ? total : 0,
                Debito = forma == 1 ? total : 0,
                Credito = forma == 2 ? total : 0,
                Transferencia = forma == 3 ? total : 0,
                Propina = azar.Next(3) == 0 ? azar.Next(10, 80) : 0,
                Cancelada = i % 11 == 0,
            };
        }).ToList();
    }

    private void CancelarNota(Nota nota)
    {
        nota.Cancelada = true;
        Cuadricula.RefreshActions(nota);
        Cuadricula.RefreshSummary();
        Registro.Anotar($"Cancelada la nota {nota.Folio}: debe salir de los totales");
    }
}
