namespace Maui.DataGrid;

/// <summary>Cómo se adapta la cuadrícula a su propio ancho.</summary>
public enum DataGridResponsiveMode
{
    /// <summary>No se adapta.</summary>
    None,

    /// <summary>Columnas principales y detalle si es angosta; si no, desplazamiento cuando no caben.</summary>
    Auto,

    /// <summary>Siempre todas las columnas, con desplazamiento cuando no caben.</summary>
    Scroll,

    /// <summary>Siempre columnas principales y detalle.</summary>
    Compact,
}

/// <summary>Lado en el que una columna queda fija al desplazar.</summary>
public enum DataGridFrozen
{
    /// <summary>Se desplaza.</summary>
    None,

    /// <summary>Fija a la izquierda.</summary>
    Left,

    /// <summary>Fija a la derecha.</summary>
    Right,
}
