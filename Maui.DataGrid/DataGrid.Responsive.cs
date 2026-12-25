namespace Maui.DataGrid;

using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <content>
/// Adaptación al ancho: desplazamiento horizontal, columnas fijas y vista angosta con detalle.
/// </content>
public partial class DataGrid
{
    /// <summary>Cómo se adapta la cuadrícula a su propio ancho.</summary>
    public static readonly BindableProperty ResponsiveModeProperty =
        BindablePropertyExtensions.Create<DataGrid, DataGridResponsiveMode>(
            DataGridResponsiveMode.None,
            propertyChanged: (b, _, _) => (b as DataGrid)?.UpdateResponsiveLayout());

    /// <summary>Con menos de este ancho, en modo Auto se muestran solo las columnas principales.</summary>
    public static readonly BindableProperty CompactWidthProperty =
        BindablePropertyExtensions.Create<DataGrid, double>(600d, propertyChanged: (b, _, _) => (b as DataGrid)?.ScheduleLayout());

    /// <summary>Ancho mínimo de las columnas sin MinWidth al adaptarse.</summary>
    public static readonly BindableProperty ColumnMinWidthProperty =
        BindablePropertyExtensions.Create<DataGrid, double>(100d, propertyChanged: (b, _, _) => (b as DataGrid)?.ScheduleLayout());

    /// <summary>Texto de ayuda del botón que abre el detalle de una fila.</summary>
    public static readonly BindableProperty DetailButtonTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Ver detalle");

    /// <summary>Título de la ventana de detalle.</summary>
    public static readonly BindableProperty DetailTitleTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Detalle");

    private const double DetailWidth = 48;
    private const double ShadowWidth = 8;

    private ScrollView? _scroller;
    private Grid? _scrollContent;
    private BoxView? _leftShadow;
    private BoxView? _rightShadow;
    private bool _layoutPending;
    private bool _frozenPending;
    private bool _wasAdapted;
    private List<DataGridColumn> _frozenLeft = [];
    private List<DataGridColumn> _frozenRight = [];

    /// <inheritdoc cref="ResponsiveModeProperty"/>
    public DataGridResponsiveMode ResponsiveMode
    {
        get => (DataGridResponsiveMode)GetValue(ResponsiveModeProperty);
        set => SetValue(ResponsiveModeProperty, value);
    }

    /// <inheritdoc cref="CompactWidthProperty"/>
    public double CompactWidth
    {
        get => (double)GetValue(CompactWidthProperty);
        set => SetValue(CompactWidthProperty, value);
    }

    /// <inheritdoc cref="ColumnMinWidthProperty"/>
    public double ColumnMinWidth
    {
        get => (double)GetValue(ColumnMinWidthProperty);
        set => SetValue(ColumnMinWidthProperty, value);
    }

    /// <inheritdoc cref="DetailButtonTextProperty"/>
    public string DetailButtonText
    {
        get => (string)GetValue(DetailButtonTextProperty);
        set => SetValue(DetailButtonTextProperty, value);
    }

    /// <inheritdoc cref="DetailTitleTextProperty"/>
    public string DetailTitleText
    {
        get => (string)GetValue(DetailTitleTextProperty);
        set => SetValue(DetailTitleTextProperty, value);
    }

    /// <summary>Gets a value indicating whether se muestran solo las columnas principales.</summary>
    public bool IsCompact { get; private set; }

    // Ancho sobre el que se reparten las columnas: mayor que la cuadrícula cuando hay desplazamiento.
    internal double LayoutWidth { get; private set; } = -1;

    internal bool HasDetailColumn => IsCompact && Columns?.Any(c => c.IsVisible && c.IsHiddenByWidth) == true;

    internal ColumnDefinition DetailColumnDefinition { get; } = new(new GridLength(DetailWidth));

    private double AvailableWidth => LayoutWidth > 0 ? LayoutWidth : Width;

    internal void ScheduleLayout()
    {
        if (_layoutPending || (ResponsiveMode == DataGridResponsiveMode.None && !_wasAdapted))
        {
            return;
        }

        _layoutPending = true;
        _ = Dispatcher.Dispatch(UpdateResponsiveLayout);
    }

    internal void ScheduleFrozen()
    {
        if (_frozenPending || _scroller == null)
        {
            return;
        }

        _frozenPending = true;
        _ = Dispatcher.Dispatch(() =>
        {
            _frozenPending = false;
            ApplyFrozen();
        });
    }

    internal void UpdateResponsiveLayout()
    {
        _layoutPending = false;

        var active = ResponsiveMode != DataGridResponsiveMode.None;

        if ((!active && !_wasAdapted) || Columns == null || _headerRow == null)
        {
            return;
        }

        if (active)
        {
            EnsureScroller();
        }

        var width = Width;

        if (width <= 0)
        {
            return;
        }

        _wasAdapted = active;

        var compact = ResponsiveMode == DataGridResponsiveMode.Compact
            || (ResponsiveMode == DataGridResponsiveMode.Auto && width < CompactWidth);

        HideByWidth(compact);
        UpdateFloors(active);

        var required = active ? RequiredWidth() : width;
        var scrolls = required > width + 0.5;
        var layoutWidth = active ? Math.Max(width, required) : width;
        var changed = Math.Abs(layoutWidth - LayoutWidth) >= 0.5;
        LayoutWidth = active ? layoutWidth : -1;

        if (_scroller != null && _scrollContent != null)
        {
            _scrollContent.WidthRequest = layoutWidth;
            _scroller.HorizontalScrollBarVisibility = scrolls ? ScrollBarVisibility.Always : ScrollBarVisibility.Never;

            if (!scrolls && _scroller.ScrollX > 0)
            {
                _ = _scroller.ScrollToAsync(0, 0, false);
            }

            _stateView.WidthRequest = width;
        }

        ChooseFrozen(scrolls, width);

        if (changed || !active)
        {
            ColumnWidths.InvalidateAutoWidths();
        }

        ScheduleFrozen();
    }

    // El encabezado, las filas y los totales pasan a un desplazamiento horizontal la primera vez que se pide.
    private void EnsureScroller()
    {
        if (_scroller != null || Content is not Grid root)
        {
            return;
        }

        _scrollContent = new Grid
        {
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            HorizontalOptions = LayoutOptions.Start,
        };

        foreach (var (view, row) in new (View, int)[] { (_headerRow, 0), (_refreshView, 1), (_stateView, 1), (_summaryRow, 2) })
        {
            _ = root.Remove(view);
            _scrollContent.Add(view, 0, row);
        }

        _stateView.HorizontalOptions = LayoutOptions.Start;

        _scroller = new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = _scrollContent };
        _scroller.Scrolled += (_, _) => ApplyFrozen();
        _collectionView.HandlerChanged += (_, _) => ScheduleFrozen();

        // La rueda se atiende en cada parte que se desplaza; las filas se suman al crearse.
        foreach (var part in new View[] { _headerRow, _collectionView, _summaryRow })
        {
            part.HandlerChanged += (_, _) => AttachWheel(part);
            AttachWheel(part);
        }

        foreach (var row in ColumnWidths.Rows)
        {
            AttachWheel(row);
        }

        _headerRow.SizeChanged += (_, _) => ScheduleFrozen();

        root.Add(_scroller, 0, 1);
        Grid.SetRowSpan((BindableObject)_scroller, 3);

        _leftShadow = CreateShadow(0, 1);
        _rightShadow = CreateShadow(1, 0);
        root.Add(_leftShadow, 0, 1);
        root.Add(_rightShadow, 0, 1);
        Grid.SetRowSpan((BindableObject)_leftShadow, 3);
        Grid.SetRowSpan((BindableObject)_rightShadow, 3);
    }

    private static BoxView CreateShadow(double from, double to) => new()
    {
        WidthRequest = ShadowWidth,
        HorizontalOptions = LayoutOptions.Start,
        InputTransparent = true,
        IsVisible = false,
        Background = new LinearGradientBrush(
            [new GradientStop(Color.FromArgb("#40000000"), 0), new GradientStop(Colors.Transparent, 1)],
            new Point(from, 0),
            new Point(to, 0)),
    };

    private void HideByWidth(bool compact)
    {
        var anyPrimary = Columns.Any(c => c.IsVisible && c.IsPrimary);
        var defaults = anyPrimary
            ? []
            : Columns.Where(c => c.IsVisible && c is not (DataGridSelectionColumn or DataGridActionsColumn)).Take(2).ToList();
        var changed = IsCompact != compact;

        IsCompact = compact;

        foreach (var column in Columns)
        {
            var hidden = compact && column is not DataGridSelectionColumn && !column.IsPrimary && !defaults.Contains(column);

            if (column.IsHiddenByWidth != hidden)
            {
                column.IsHiddenByWidth = hidden;
                changed = true;
            }
        }

        if (changed)
        {
            CloseFullText();
            Initialize();

            // Las filas rehacen todas sus celdas con un solo aviso.
            Columns.FirstOrDefault()?.RaiseLayoutChanged();
        }
    }

    private void UpdateFloors(bool active)
    {
        foreach (var column in Columns)
        {
            var floor = active && column.MinWidth <= 0 && column.Width.IsStar ? ColumnMinWidth : 0;

            if (column.FloorWidth != floor)
            {
                column.FloorWidth = floor;

                if (column.ColumnDefinition is { } definition && column.IsShown)
                {
                    definition.Width = column.Width;
                }
            }
        }
    }

    private double RequiredWidth()
    {
        var total = _headerRow.Padding.Left + _headerRow.Padding.Right;
        var count = 0;

        foreach (var column in Columns.Where(c => c.IsShown))
        {
            count++;

            if (column.Width.IsAbsolute)
            {
                total += column.LimitWidth(column.Width.Value);
            }
            else if (column.Width.IsAuto && column.ColumnDefinition?.Width is { IsAbsolute: true } measured)
            {
                total += measured.Value;
            }
            else
            {
                total += column.MinWidth > 0 ? column.MinWidth : ColumnMinWidth;
            }
        }

        if (HasDetailColumn)
        {
            total += DetailWidth;
            count++;
        }

        return total + (_headerRow.ColumnSpacing * Math.Max(0, count - 1));
    }

    private void ChooseFrozen(bool scrolls, double width)
    {
        var left = scrolls ? Columns.Where(c => c.IsShown && c.Frozen == DataGridFrozen.Left).ToList() : [];
        var right = scrolls ? Columns.Where(c => c.IsShown && c.Frozen == DataGridFrozen.Right).Reverse().ToList() : [];

        double Size(DataGridColumn c) => c.HeaderCell?.Width > 0 ? c.HeaderCell.Width : c.LimitWidth(c.Width.IsAbsolute ? c.Width.Value : ColumnMinWidth);

        // Las fijas ocupan como máximo la mitad; se sueltan primero las que están más adentro.
        while (left.Count + right.Count > 0 && left.Sum(Size) + right.Sum(Size) > width / 2)
        {
            var list = left.Count > right.Count ? left : right;
            list.RemoveAt(list.Count - 1);
        }

        _frozenLeft = left;
        _frozenRight = right;
    }

    internal void ApplyFrozen()
    {
        if (_scroller == null || Columns == null || Width <= 0)
        {
            return;
        }

        var offset = _scroller.ScrollX;

        // Con anchos ya medidos puede cambiar cuántas caben.
        if (_wasAdapted)
        {
            ChooseFrozen(LayoutWidth > Width + 0.5, Width);
        }

        var shifts = new Dictionary<DataGridColumn, double>();
        var leftEdge = _headerRow.Padding.Left;

        foreach (var column in _frozenLeft)
        {
            if (column.HeaderCell is { Width: > 0 } cell)
            {
                shifts[column] = Math.Max(0, leftEdge - (cell.X - offset));
                leftEdge += cell.Width + _headerRow.ColumnSpacing;
            }
        }

        var rightEdge = Width - _headerRow.Padding.Left;

        foreach (var column in _frozenRight)
        {
            if (column.HeaderCell is { Width: > 0 } cell)
            {
                rightEdge -= cell.Width;
                shifts[column] = Math.Min(0, rightEdge - (cell.X - offset));
                rightEdge -= _headerRow.ColumnSpacing;
            }
        }

        foreach (var column in Columns)
        {
            var frozen = shifts.TryGetValue(column, out var shift);
            Shift(column.HeaderCell, shift, frozen);
            Shift(column.SummaryCell, shift, frozen);

            foreach (var row in ColumnWidths.Rows)
            {
                Shift(row.GetCellForColumn(column), shift, frozen);
            }
        }

        _stateView.TranslationX = offset;
        MoveVerticalScrollBar(Math.Min(0, offset + Width - AvailableWidth));

        if (NoDataView != null)
        {
            NoDataView.TranslationX = offset;
        }

        if (_leftShadow != null && _rightShadow != null)
        {
            _leftShadow.IsVisible = _frozenLeft.Count > 0 && offset > 0.5;
            _leftShadow.TranslationX = leftEdge - _headerRow.ColumnSpacing;
            _rightShadow.IsVisible = _frozenRight.Count > 0 && offset < AvailableWidth - Width - 0.5;
            _rightShadow.TranslationX = rightEdge + _headerRow.ColumnSpacing - ShadowWidth;
        }
    }

    private static void Shift(View? cell, double shift, bool frozen)
    {
        if (cell != null)
        {
            cell.TranslationX = shift;
            cell.ZIndex = frozen ? 1 : 0;
        }
    }

    // Cada sistema los resuelve con sus controles; donde no hay implementación no hacen nada.
    partial void AttachWheel(View view);

    // La barra vertical se queda a la vista aunque el contenido sea más ancho.
    partial void MoveVerticalScrollBar(double shift);

    internal void AttachRowWheel(View row)
    {
        if (_scroller != null)
        {
            AttachWheel(row);
        }
    }

    // Mismo borde que las celdas, para el botón de detalle y su hueco en encabezado y totales.
    internal ContentView CreateDetailCell(ContentView content)
    {
        var cell = new ContentView { Content = content };

        if (HeaderBordersVisible)
        {
            cell.SetBinding(BackgroundColorProperty, new Binding(nameof(BorderBackingColor), source: this));
            cell.SetBinding(PaddingProperty, new Binding(nameof(BorderThickness), converter: new Converters.BorderThicknessToCellPaddingConverter(), source: this));
        }

        return cell;
    }

    // Todas las columnas de una fila, con sus botones, en una ventana.
    internal void ShowDetail(object item)
    {
        var ink = Color.FromArgb("#17202E");
        var body = new VerticalStackLayout { Spacing = 8 };
        var labelStyle = new Style(typeof(Label)) { ApplyToDerivedTypes = true };
        labelStyle.Setters.Add(new Setter { Property = Label.TextColorProperty, Value = ink });
        body.Resources.Add(labelStyle);

        foreach (var column in Columns.Where(c => c.IsVisible && c is not DataGridSelectionColumn))
        {
            if (column is DataGridActionsColumn actionsColumn)
            {
                var actions = new RowActionsView(this, actionsColumn) { BindingContext = item };
                actions.SetRowColor(ink, false);
                body.Children.Add(actions);
                continue;
            }

            var line = new Grid { ColumnDefinitions = [new(new GridLength(2, GridUnitType.Star)), new(new GridLength(3, GridUnitType.Star))], ColumnSpacing = 8 };
            line.Add(new Label { Text = column.Title, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center });
            line.Add(DetailValue(column, item), 1, 0);
            body.Children.Add(line);
        }

        ShowWindow(DetailTitleText, body, ToolButton(CloseText, CloseFullText));
    }

    private View DetailValue(DataGridColumn column, object item)
    {
        _ = item.TryGetValueByPath(column.PropertyName, out var value);
        var template = column.CellTemplate is DataTemplateSelector selector ? selector.SelectTemplate(item, this) : column.CellTemplate;

        if (template?.CreateContent() is View view)
        {
            // Como en la celda: la plantilla recibe el valor de la columna.
            view.BindingContext = string.IsNullOrEmpty(column.PropertyName) ? item : value;
            view.HorizontalOptions = LayoutOptions.Start;
            return view;
        }

        var text = value is bool flag
            ? (flag ? FilterYesText : FilterNoText)
            : column.GetDisplayedDateText(value!)
                ?? (string.IsNullOrEmpty(column.StringFormat) ? value?.ToString() : string.Format(System.Globalization.CultureInfo.CurrentCulture, column.StringFormat, value));

        return new Label { Text = text ?? string.Empty, LineBreakMode = LineBreakMode.WordWrap };
    }
}
