namespace Maui.DataGrid;

/// <summary>
/// Filas que entran en la fila de totales.
/// </summary>
public enum SummaryScope
{
    /// <summary>Todas las filas que pasan los filtros, de todas las páginas.</summary>
    Filtered,

    /// <summary>Solo las filas de la página visible.</summary>
    Page,
}
