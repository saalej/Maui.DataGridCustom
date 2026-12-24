namespace Maui.DataGrid.Converters;

using System.Globalization;
using Microsoft.Maui.Controls;

/// <summary>
/// Escribe y lee un número con la misma cultura al editarlo. Sin esto el texto se escribía con la de la interfaz
/// y se leía con la regional, y abrir la edición bastaba para cambiar el valor si no coincidían.
/// </summary>
internal sealed class EditNumberConverter(Type type) : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => System.Convert.ToString(value, CultureInfo.CurrentCulture);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return Binding.DoNothing;
        }

        try
        {
            return System.Convert.ChangeType(text, type, CultureInfo.CurrentCulture);
        }
        catch (Exception ex) when (ex is FormatException or OverflowException)
        {
            // Un número a medio escribir (por ejemplo "-") no toca el dato.
            return Binding.DoNothing;
        }
    }
}
