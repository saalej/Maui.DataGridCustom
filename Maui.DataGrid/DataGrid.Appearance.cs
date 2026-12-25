namespace Maui.DataGrid;

using System.ComponentModel;
using System.Runtime.CompilerServices;
using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <content>
/// Colores y letra por zona. Todo es opcional: sin configurarlo, cada zona se ve como siempre.
/// Al ser propiedades enlazables se pueden fijar en un estilo común con TargetType="DataGrid".
/// </content>
public partial class DataGrid
{
    /// <summary>Color de los títulos del encabezado. Manda sobre <see cref="HeaderLabelStyle"/>.</summary>
    public static readonly BindableProperty HeaderTextColorProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Tamaño de letra de los títulos; 0 deja el del estilo.</summary>
    public static readonly BindableProperty HeaderFontSizeProperty =
        BindablePropertyExtensions.Create<DataGrid, double>(0d, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Tipo de letra de los títulos.</summary>
    public static readonly BindableProperty HeaderFontFamilyProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Tamaño de letra de la fila de totales; 0 deja el del estilo.</summary>
    public static readonly BindableProperty SummaryFontSizeProperty =
        BindablePropertyExtensions.Create<DataGrid, double>(0d, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Tipo de letra de la fila de totales.</summary>
    public static readonly BindableProperty SummaryFontFamilyProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Color del texto de la fila seleccionada. Si no se indica, blanco o negro según <see cref="ActiveRowColor"/>.</summary>
    public static readonly BindableProperty SelectedRowTextColorProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <inheritdoc cref="HeaderTextColorProperty"/>
    public Color? HeaderTextColor
    {
        get => (Color?)GetValue(HeaderTextColorProperty);
        set => SetValue(HeaderTextColorProperty, value);
    }

    /// <inheritdoc cref="HeaderFontSizeProperty"/>
    [TypeConverter(typeof(FontSizeConverter))]
    public double HeaderFontSize
    {
        get => (double)GetValue(HeaderFontSizeProperty);
        set => SetValue(HeaderFontSizeProperty, value);
    }

    /// <inheritdoc cref="HeaderFontFamilyProperty"/>
    public string? HeaderFontFamily
    {
        get => (string?)GetValue(HeaderFontFamilyProperty);
        set => SetValue(HeaderFontFamilyProperty, value);
    }

    /// <inheritdoc cref="SummaryFontSizeProperty"/>
    [TypeConverter(typeof(FontSizeConverter))]
    public double SummaryFontSize
    {
        get => (double)GetValue(SummaryFontSizeProperty);
        set => SetValue(SummaryFontSizeProperty, value);
    }

    /// <inheritdoc cref="SummaryFontFamilyProperty"/>
    public string? SummaryFontFamily
    {
        get => (string?)GetValue(SummaryFontFamilyProperty);
        set => SetValue(SummaryFontFamilyProperty, value);
    }

    /// <inheritdoc cref="SelectedRowTextColorProperty"/>
    public Color? SelectedRowTextColor
    {
        get => (Color?)GetValue(SelectedRowTextColorProperty);
        set => SetValue(SelectedRowTextColorProperty, value);
    }

    // Las filas conservan su alto y solo crecen cuando la letra ya no cabe.
    internal int EffectiveRowHeight
    {
        get
        {
            var height = FitHeight(RowHeight, LargestFontSize(FontSize, static c => c.FontSize));

            // Con botones la fila no puede ser más baja que ellos.
            return height > 0 && Columns?.Any(c => c is DataGridActionsColumn && c.IsVisible) == true
                ? Math.Max(height, (int)Math.Ceiling(ActionButtonSize + 8))
                : height;
        }
    }

    // Con alto adaptable, el menor alto que puede tener una fila.
    internal double EffectiveMinRowHeight
    {
        get
        {
            var height = MinRowHeight > 0 ? MinRowHeight : EffectiveRowHeight;

            return Columns?.Any(c => c is DataGridActionsColumn && c.IsVisible) == true
                ? Math.Max(height, ActionButtonSize + 8)
                : height;
        }
    }

    internal double EffectiveHeaderHeight
    {
        get
        {
            var height = FitHeight(HeaderHeight, HeaderFontSize);

            if (height <= 0 || !FilteringEnabled || FilterMode != DataGridFilterMode.Box || Columns?.Any(c => c.FilteringEnabled) != true)
            {
                return height;
            }

            // Con filtros, el encabezado necesita sitio para el título y para la caja, o el título queda tapado.
            var filterHeight = DeviceInfo.Platform == DevicePlatform.Android ? 48 : 36;
            return Math.Max(height, NeededHeight(HeaderFontSize > 0 ? HeaderFontSize : 14) + filterHeight);
        }
    }

    internal double EffectiveSummaryHeight
    {
        get
        {
            var size = LargestFontSize(SummaryFontSize, static c => c.FontSize);
            return size > 0 && SummaryRowHeight > 0 ? Math.Max(SummaryRowHeight, NeededHeight(size)) : SummaryRowHeight;
        }
    }

    internal void ApplyHeaderAppearance(DataGridColumn column)
    {
        var label = column.HeaderLabel;

        // El título y el total se sangran igual que las celdas, para que no se desalineen.
        var padding = column.EffectivePadding;
        column.HeaderLabelContainer.Margin = new Thickness(padding.Left, 0, padding.Right, 0);

        label.ClearValue(Label.TextColorProperty);
        label.ClearValue(Label.FontSizeProperty);
        label.ClearValue(Label.FontFamilyProperty);

        if (HeaderTextColor is { } color)
        {
            label.TextColor = color;
        }
        else if (!label.IsSet(Label.TextColorProperty))
        {
            // Sin color propio, el del sistema sería blanco sobre blanco con el modo oscuro.
            label.TextColor = Colors.Black;
        }

        if (HeaderFontSize > 0)
        {
            label.FontSize = HeaderFontSize;
        }

        if (HeaderFontFamily is { } family)
        {
            label.FontFamily = family;
        }

        // El indicador de orden toma el color del título, salvo que se le haya dado un estilo.
        if (SortIconStyle == null)
        {
            column.SortingIcon.Fill = new SolidColorBrush(label.TextColor);
        }
    }

    private static bool SetsTextColor(Style? style)
        => style != null && (style.Setters.Any(s => s.Property == Label.TextColorProperty) || SetsTextColor(style.BasedOn));

    internal void ApplySummaryAppearance(DataGridColumn column)
    {
        if (column.SummaryLabel is not { } label)
        {
            return;
        }

        label.ClearValue(Label.TextColorProperty);
        label.ClearValue(Label.FontSizeProperty);
        label.ClearValue(Label.FontFamilyProperty);

        var padding = column.EffectivePadding;
        column.SummaryLabelContainer.Margin = new Thickness(padding.Left, 0, padding.Right, 0);

        // Sin estilo propio, los totales siguen heredando el del encabezado, como hasta ahora.
        label.Style = column.SummaryLabelStyle ?? SummaryLabelStyle ?? column.HeaderLabelStyle ?? HeaderLabelStyle ?? DefaultSummaryLabelStyle;

        // Sin color pedido ni en un estilo, se elige el que se lea sobre el fondo. No basta con mirar el
        // Label: puede haber heredado el blanco del estilo de la app en modo oscuro.
        if (IsSet(SummaryRowTextColorProperty))
        {
            label.TextColor = SummaryRowTextColor;
        }
        else if (!SetsTextColor(label.Style))
        {
            label.TextColor = SummaryRowBackground.GetLuminosity() < 0.5 ? Colors.White : SummaryRowTextColor;
        }

        var size = column.FontSize > 0 ? column.FontSize : SummaryFontSize;

        if (size > 0)
        {
            label.FontSize = size;
        }

        if ((column.FontFamily ?? SummaryFontFamily) is { } family)
        {
            label.FontFamily = family;
        }
    }

    internal void RefreshAppearance()
    {
        if (Columns == null)
        {
            return;
        }

        foreach (var column in Columns)
        {
            if (column.HeaderCell != null)
            {
                ApplyHeaderAppearance(column);
            }

            if (column.SummaryCell != null)
            {
                ApplySummaryAppearance(column);
            }
        }

        UpdateRowHeights();
        _cellFormatChangedEventManager.HandleEvent(this, EventArgs.Empty, nameof(CellFormatChanged));
        ColumnWidths.InvalidateAutoWidths();
    }

    // Las alturas del encabezado y los totales se asignan aquí; cada fila toma la suya al prepararse.
    internal void UpdateRowHeights()
    {
        if (_headerRow != null)
        {
            _headerRow.HeightRequest = EffectiveHeaderHeight;
        }

        if (_summaryRow != null)
        {
            _summaryRow.HeightRequest = EffectiveSummaryHeight;
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        switch (propertyName)
        {
            case nameof(HeaderHeight):
            case nameof(SummaryRowHeight):
            case nameof(FilteringEnabled):
                UpdateRowHeights();
                break;
            case nameof(RowHeight):
            case nameof(FontSize):
            case nameof(FontFamily):
            case nameof(SummaryRowTextColor):
            case nameof(HeaderLabelStyle):
            case nameof(SummaryLabelStyle):
            case nameof(SortIconStyle):
                RefreshAppearance();
                break;
        }
    }

    private static void OnAppearanceChanged(BindableObject b) => (b as DataGrid)?.RefreshAppearance();

    private static int NeededHeight(double fontSize) => (int)Math.Ceiling((fontSize * 1.4) + 4);

    private static int FitHeight(int height, double fontSize)
        => height > 0 && fontSize > 0 ? Math.Max(height, NeededHeight(fontSize)) : height;

    private double LargestFontSize(double size, Func<DataGridColumn, double> columnSize)
    {
        if (Columns != null)
        {
            foreach (var column in Columns)
            {
                size = Math.Max(size, columnSize(column));
            }
        }

        return size;
    }
}
