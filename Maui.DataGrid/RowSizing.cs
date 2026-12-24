namespace Maui.DataGrid;

/// <summary>
/// Cómo se decide el alto de las filas.
/// </summary>
public enum RowSizing
{
    /// <summary>Todas las filas miden <see cref="DataGrid.RowHeight"/>.</summary>
    Fixed,

    /// <summary>Cada fila crece según su contenido, entre <see cref="DataGrid.MinRowHeight"/> y <see cref="DataGrid.MaxRowHeight"/>.</summary>
    Adaptive,
}
