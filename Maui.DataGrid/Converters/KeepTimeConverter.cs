namespace Maui.DataGrid.Converters;

using System.Globalization;
using Microsoft.Maui.Controls;

/// <summary>
/// Enlaza un <see cref="DatePicker"/>, que solo maneja días, con un <see cref="DateTime"/> sin perder su hora.
/// Cada selector necesita su propia instancia, porque recuerda el valor original.
/// </summary>
internal sealed class KeepTimeConverter(DatePicker picker) : IValueConverter
{
    private DateTime _original;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DateTime date)
        {
            return value;
        }

        _original = date;
        return date.Date;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DateTime picked)
        {
            return value;
        }

        // El mismo día que se mostró (quizá recortado a los límites del selector) no es un cambio.
        var shown = _original.Date;
        shown = shown < picker.MinimumDate ? picker.MinimumDate : shown > picker.MaximumDate ? picker.MaximumDate : shown;

        return picked.Date == shown.Date
            ? _original
            : DateTime.SpecifyKind(picked.Date + _original.TimeOfDay, _original.Kind);
    }
}
