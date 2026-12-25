namespace Maui.DataGrid;

using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <content>
/// Texto y ancho propios de una columna.
/// </content>
public partial class DataGridColumn
{
    /// <summary>Líneas máximas del texto; 0 usa el de la cuadrícula.</summary>
    public static readonly BindableProperty MaxLinesProperty =
        BindablePropertyExtensions.Create<DataGridColumn, int>(0, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Permite "Ver más" en la columna cuando la cuadrícula lo tiene activado.</summary>
    public static readonly BindableProperty ShowMoreEnabledProperty =
        BindablePropertyExtensions.Create<DataGridColumn, bool>(true, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Muestra en cada celda un botón que copia su texto.</summary>
    public static readonly BindableProperty ShowCopyButtonProperty =
        BindablePropertyExtensions.Create<DataGridColumn, bool>(false, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Ancho mínimo de la columna; 0 no limita.</summary>
    public static readonly BindableProperty MinWidthProperty =
        BindablePropertyExtensions.Create<DataGridColumn, double>(0d, propertyChanged: (b, _, _) => OnWidthLimitsChanged(b));

    /// <summary>Ancho máximo de la columna; 0 no limita.</summary>
    public static readonly BindableProperty MaxWidthProperty =
        BindablePropertyExtensions.Create<DataGridColumn, double>(0d, propertyChanged: (b, _, _) => OnWidthLimitsChanged(b));

    /// <inheritdoc cref="MaxLinesProperty"/>
    public int MaxLines
    {
        get => (int)GetValue(MaxLinesProperty);
        set => SetValue(MaxLinesProperty, value);
    }

    /// <inheritdoc cref="ShowMoreEnabledProperty"/>
    public bool ShowMoreEnabled
    {
        get => (bool)GetValue(ShowMoreEnabledProperty);
        set => SetValue(ShowMoreEnabledProperty, value);
    }

    /// <inheritdoc cref="ShowCopyButtonProperty"/>
    public bool ShowCopyButton
    {
        get => (bool)GetValue(ShowCopyButtonProperty);
        set => SetValue(ShowCopyButtonProperty, value);
    }

    /// <inheritdoc cref="MinWidthProperty"/>
    public double MinWidth
    {
        get => (double)GetValue(MinWidthProperty);
        set => SetValue(MinWidthProperty, value);
    }

    /// <inheritdoc cref="MaxWidthProperty"/>
    public double MaxWidth
    {
        get => (double)GetValue(MaxWidthProperty);
        set => SetValue(MaxWidthProperty, value);
    }

    internal bool HasWidthLimits => MinWidth > 0 || MaxWidth > 0 || FloorWidth > 0;

    // El padding propio manda; sin él se usa el de la cuadrícula.
    internal Thickness EffectivePadding => IsSet(PaddingProperty) || DataGrid == null ? Padding : DataGrid.CellPadding;

    internal LineBreakMode EffectiveLineBreakMode
        => IsSet(LineBreakModeProperty) || DataGrid == null ? LineBreakMode : DataGrid.LineBreakMode;

    internal int EffectiveMaxLines => MaxLines > 0 ? MaxLines : DataGrid?.MaxLines ?? 0;

    // El mínimo gana si los dos se contradicen.
    internal double LimitWidth(double width)
        => Math.Max(Math.Max(MinWidth, FloorWidth), MaxWidth > 0 ? Math.Min(width, MaxWidth) : width);

    private static void OnWidthLimitsChanged(BindableObject b)
    {
        if (b is DataGridColumn column)
        {
            // Se vuelve a lo pedido en Width antes de aplicar los límites nuevos.
            if (column.ColumnDefinition is { } definition)
            {
                definition.Width = column.Width;
            }

            column.DataGrid?.ColumnWidths.InvalidateAutoWidths();
            column.DataGrid?.ScheduleLayout();
        }
    }
}
