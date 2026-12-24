namespace Maui.DataGrid;

/// <summary>
/// Operación que muestra una columna en la fila de totales.
/// </summary>
public enum SummaryType
{
    /// <summary>Suma de los valores de la columna.</summary>
    Sum,

    /// <summary>Cantidad de filas, sin importar el tipo de la columna.</summary>
    Count,

    /// <summary>Promedio de los valores; las celdas vacías no cuentan.</summary>
    Average,
}
