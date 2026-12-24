namespace Maui.DataGrid;

using System.ComponentModel;
using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <content>
/// Color y letra propios de una columna.
/// </content>
public sealed partial class DataGridColumn
{
    /// <summary>Color del texto de las celdas de la columna. La fila seleccionada usa el suyo.</summary>
    public static readonly BindableProperty TextColorProperty =
        BindablePropertyExtensions.Create<DataGridColumn, Color>(propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Tamaño de letra de las celdas y el total de la columna; 0 usa el de la cuadrícula.</summary>
    public static readonly BindableProperty FontSizeProperty =
        BindablePropertyExtensions.Create<DataGridColumn, double>(0d, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Tipo de letra de las celdas y el total de la columna.</summary>
    public static readonly BindableProperty FontFamilyProperty =
        BindablePropertyExtensions.Create<DataGridColumn, string>(propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <inheritdoc cref="TextColorProperty"/>
    public Color? TextColor
    {
        get => (Color?)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    /// <inheritdoc cref="FontSizeProperty"/>
    [TypeConverter(typeof(FontSizeConverter))]
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <inheritdoc cref="FontFamilyProperty"/>
    public string? FontFamily
    {
        get => (string?)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    private static void OnAppearanceChanged(BindableObject b) => (b as DataGridColumn)?.DataGrid?.RefreshAppearance();
}
