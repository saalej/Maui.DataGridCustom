namespace Maui.DataGrid;

/// <summary>
/// Cómo se muestra un botón en una fila. Van de menos a más restrictivo.
/// </summary>
public enum DataGridActionStatus
{
    /// <summary>Visible y activo.</summary>
    Normal,

    /// <summary>Visible y atenuado; no ejecuta nada.</summary>
    Disabled,

    /// <summary>No se ve, pero conserva su hueco para que los demás no se muevan.</summary>
    Hidden,
}

/// <summary>
/// Respuesta de <see cref="DataGridAction.StateSelector"/> para una fila. Lo que se deje sin valor
/// se toma de la acción.
/// </summary>
public sealed class DataGridActionState
{
    /// <summary>Botón activo.</summary>
    public static DataGridActionState Normal { get; } = new();

    /// <summary>Botón oculto.</summary>
    public static DataGridActionState Hidden { get; } = new() { Status = DataGridActionStatus.Hidden };

    /// <summary>Estado del botón.</summary>
    public DataGridActionStatus Status { get; init; }

    /// <summary>Motivo que se muestra al pasar o tocar un botón deshabilitado.</summary>
    public string? Reason { get; init; }

    /// <summary>Otro icono incluido para esta fila.</summary>
    public DataGridIcon? Icon { get; init; }

    /// <summary>Otra imagen para esta fila.</summary>
    public ImageSource? IconSource { get; init; }

    /// <summary>Otro texto para esta fila.</summary>
    public string? Text { get; init; }

    /// <summary>Otro color para esta fila.</summary>
    public Color? Color { get; init; }

    /// <summary>Botón deshabilitado, con su motivo si se quiere.</summary>
    /// <param name="reason">Motivo que verá quien usa la app.</param>
    /// <returns>El estado.</returns>
    public static DataGridActionState Disabled(string? reason = null) => new() { Status = DataGridActionStatus.Disabled, Reason = reason };
}
