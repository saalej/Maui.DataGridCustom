namespace Maui.DataGrid;

using Microsoft.Maui.Controls.Shapes;

/// <summary>
/// Iconos incluidos en la cuadrícula. Son solo dibujos: la acción la define quien usa la DLL.
/// </summary>
public enum DataGridIcon
{
    /// <summary>Sin icono incluido.</summary>
    None,

    /// <summary>Ojo: ver.</summary>
    View,

    /// <summary>Lápiz: editar.</summary>
    Edit,

    /// <summary>Impresora.</summary>
    Print,

    /// <summary>Bote de basura.</summary>
    Delete,

    /// <summary>Círculo cruzado: cancelar.</summary>
    Cancel,

    /// <summary>Billete: cobrar.</summary>
    Charge,

    /// <summary>Copiar.</summary>
    Copy,

    /// <summary>Lupa.</summary>
    Search,

    /// <summary>Tres puntos: más.</summary>
    More,

    /// <summary>Mesa.</summary>
    Table,

    /// <summary>Documento.</summary>
    Document,
}

/// <summary>
/// Trazos de los iconos, dibujados en un cuadro de 24 x 24.
/// </summary>
internal static class DataGridIcons
{
    private static readonly PathGeometryConverter Converter = new();

    internal static Geometry? Create(DataGridIcon icon)
    {
        var data = icon switch
        {
            DataGridIcon.View => "M2,12 C4,7 8,5 12,5 C16,5 20,7 22,12 C20,17 16,19 12,19 C8,19 4,17 2,12 Z M12,9 A3,3 0 1 0 12,15 A3,3 0 1 0 12,9 Z",
            DataGridIcon.Edit => "M4,20 L8,20 L19,9 L15,5 L4,16 Z",
            DataGridIcon.Print => "M7,8 L7,3 L17,3 L17,8 M7,17 L4,17 L4,10 L20,10 L20,17 L17,17 M7,14 L17,14 L17,21 L7,21 Z",
            DataGridIcon.Delete => "M4,7 L20,7 M9,7 L9,4 L15,4 L15,7 M6,7 L7,21 L17,21 L18,7",
            DataGridIcon.Cancel => "M12,3 A9,9 0 1 0 12,21 A9,9 0 1 0 12,3 Z M6,6 L18,18",
            DataGridIcon.Charge => "M3,6 L21,6 L21,18 L3,18 Z M12,9 A3,3 0 1 0 12,15 A3,3 0 1 0 12,9 Z",
            DataGridIcon.Copy => "M9,9 L20,9 L20,21 L9,21 Z M15,9 L15,3 L4,3 L4,15 L9,15",
            DataGridIcon.Search => "M10,4 A6,6 0 1 0 10,16 A6,6 0 1 0 10,4 Z M15,15 L21,21",
            DataGridIcon.More => "M5,12 L5.1,12 M12,12 L12.1,12 M19,12 L19.1,12",
            DataGridIcon.Table => "M3,7 L21,7 L21,10 L3,10 Z M6,10 L5,20 M18,10 L19,20",
            DataGridIcon.Document => "M6,3 L14,3 L19,8 L19,21 L6,21 Z M14,3 L14,8 L19,8 M9,13 L16,13 M9,17 L16,17",
            _ => null,
        };

        return data == null ? null : (Geometry?)Converter.ConvertFromInvariantString(data);
    }
}
