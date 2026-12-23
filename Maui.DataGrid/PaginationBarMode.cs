namespace Maui.DataGrid;

/// <summary>
/// Cómo se acomoda la barra de paginado.
/// </summary>
public enum PaginationBarMode
{
    /// <summary>Elige la distribución más completa que quepa en el ancho de la cuadrícula.</summary>
    Auto,

    /// <summary>Textos y todos los botones.</summary>
    Full,

    /// <summary>Todos los botones, sin textos.</summary>
    Compact,

    /// <summary>Anterior, página actual y siguiente.</summary>
    Minimal,
}
