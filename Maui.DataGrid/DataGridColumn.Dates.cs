namespace Maui.DataGrid;

using System.Globalization;

/// <content>
/// Formato de las columnas de fecha y hora.
/// </content>
public sealed partial class DataGridColumn
{
    /// <summary>
    /// Formato que se aplica a un valor del tipo indicado: el de la columna o, para fechas, el de la cuadrícula.
    /// </summary>
    internal string? GetDisplayFormat(Type? valueType)
    {
        var type = valueType == null ? null : Nullable.GetUnderlyingType(valueType) ?? valueType;
        var isDate = type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly);
        var format = StringFormat;

        if (string.IsNullOrEmpty(format))
        {
            format = isDate ? DataGrid?.DateFormat : null;
        }

        // En fechas y horas se admite el formato suelto, sin "{0:...}".
        if (!string.IsNullOrEmpty(format)
            && (isDate || type == typeof(TimeOnly) || type == typeof(TimeSpan))
            && !format.Contains('{', StringComparison.Ordinal))
        {
            format = $"{{0:{format}}}";
        }

        return format;
    }

    /// <summary>
    /// El texto con el que se ve una fecha u hora, o <c>null</c> si el valor es de otro tipo.
    /// </summary>
    internal string? GetDisplayedDateText(object? value)
    {
        if (value is not (DateTime or DateTimeOffset or DateOnly or TimeOnly or TimeSpan))
        {
            return null;
        }

        // Las mismas culturas que usa el enlace de la celda: con formato la regional, sin él la de la interfaz.
        var format = GetDisplayFormat(value.GetType());

        return string.IsNullOrEmpty(format)
            ? Convert.ToString(value, CultureInfo.CurrentUICulture)
            : string.Format(CultureInfo.CurrentCulture, format, value);
    }
}
