namespace Maui.DataGrid;

using System.Globalization;
using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls.Shapes;

/// <summary>
/// Barra de paginado y sus listas desplegables.
/// </summary>
public partial class DataGrid
{
    /// <summary>Muestra u oculta la barra sin desactivar el paginado.</summary>
    public static readonly BindableProperty PaginationBarVisibleProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(true, propertyChanged: (b, _, _) => OnBarChanged(b));

    /// <summary>Oculta lo que no hace falta cuando hay una sola página.</summary>
    public static readonly BindableProperty PaginationAutoHideProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(true, propertyChanged: (b, _, _) => OnBarChanged(b));

    /// <summary>Distribución de la barra.</summary>
    public static readonly BindableProperty PaginationBarModeProperty =
        BindablePropertyExtensions.Create<DataGrid, PaginationBarMode>(PaginationBarMode.Auto, propertyChanged: (b, _, _) => OnBarChanged(b));

    /// <summary>Formato de la página actual: {0} es la página y {1} el total.</summary>
    public static readonly BindableProperty PageNumberFormatProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("{0} / {1}", propertyChanged: (b, _, _) => OnBarChanged(b));

    /// <summary>Alto y ancho mínimo de los botones.</summary>
    public static readonly BindableProperty PaginationButtonSizeProperty =
        BindablePropertyExtensions.Create<DataGrid, double>(
            DeviceInfo.Platform == DevicePlatform.Android || DeviceInfo.Platform == DevicePlatform.iOS ? 44d : 32d,
            propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    /// <summary>Tamaño de letra de la barra.</summary>
    public static readonly BindableProperty PaginationFontSizeProperty =
        BindablePropertyExtensions.Create<DataGrid, double>(14d, propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    /// <summary>Tipo de letra de la barra. Si no se indica, usa <see cref="FontFamily"/>.</summary>
    public static readonly BindableProperty PaginationFontFamilyProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    /// <summary>Fondo de botones, selectores y lista.</summary>
    public static readonly BindableProperty PaginationButtonBackgroundProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(Colors.White, propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    /// <summary>Texto de botones, selectores y lista.</summary>
    public static readonly BindableProperty PaginationButtonTextColorProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(Color.FromArgb("#1F2937"), propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    /// <summary>Borde de botones, selectores y lista.</summary>
    public static readonly BindableProperty PaginationButtonBorderColorProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(Color.FromArgb("#9AA6BD"), propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    /// <summary>Fondo al pasar el cursor o presionar.</summary>
    public static readonly BindableProperty PaginationButtonHoverBackgroundProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(Color.FromArgb("#E2E8F0"), propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    /// <summary>Fondo del valor elegido en la lista.</summary>
    public static readonly BindableProperty PaginationSelectedBackgroundProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(Color.FromArgb("#334155"), propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    /// <summary>Texto del valor elegido en la lista.</summary>
    public static readonly BindableProperty PaginationSelectedTextColorProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(Colors.White, propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    /// <summary>Estilo propio para los botones; manda sobre las propiedades anteriores.</summary>
    public static readonly BindableProperty PaginationButtonStyleProperty =
        BindablePropertyExtensions.Create<DataGrid, Style>(propertyChanged: (b, _, _) => OnBarStyleChanged(b));

    private const double ListWidth = 110;
    private const double ListMaxHeight = 320;
    private int _totalItems;
    private bool _isClampingPage;
    private bool _barReady;
    private Style? _barButtonStyle;
    private Grid? _listOverlay;

    /// <inheritdoc cref="PaginationBarVisibleProperty"/>
    public bool PaginationBarVisible
    {
        get => (bool)GetValue(PaginationBarVisibleProperty);
        set => SetValue(PaginationBarVisibleProperty, value);
    }

    /// <inheritdoc cref="PaginationAutoHideProperty"/>
    public bool PaginationAutoHide
    {
        get => (bool)GetValue(PaginationAutoHideProperty);
        set => SetValue(PaginationAutoHideProperty, value);
    }

    /// <inheritdoc cref="PaginationBarModeProperty"/>
    public PaginationBarMode PaginationBarMode
    {
        get => (PaginationBarMode)GetValue(PaginationBarModeProperty);
        set => SetValue(PaginationBarModeProperty, value);
    }

    /// <inheritdoc cref="PageNumberFormatProperty"/>
    public string PageNumberFormat
    {
        get => (string)GetValue(PageNumberFormatProperty);
        set => SetValue(PageNumberFormatProperty, value);
    }

    /// <inheritdoc cref="PaginationButtonSizeProperty"/>
    public double PaginationButtonSize
    {
        get => (double)GetValue(PaginationButtonSizeProperty);
        set => SetValue(PaginationButtonSizeProperty, value);
    }

    /// <inheritdoc cref="PaginationFontSizeProperty"/>
    [System.ComponentModel.TypeConverter(typeof(FontSizeConverter))]
    public double PaginationFontSize
    {
        get => (double)GetValue(PaginationFontSizeProperty);
        set => SetValue(PaginationFontSizeProperty, value);
    }

    /// <inheritdoc cref="PaginationFontFamilyProperty"/>
    public string PaginationFontFamily
    {
        get => (string)GetValue(PaginationFontFamilyProperty);
        set => SetValue(PaginationFontFamilyProperty, value);
    }

    /// <inheritdoc cref="PaginationButtonBackgroundProperty"/>
    public Color PaginationButtonBackground
    {
        get => (Color)GetValue(PaginationButtonBackgroundProperty);
        set => SetValue(PaginationButtonBackgroundProperty, value);
    }

    /// <inheritdoc cref="PaginationButtonTextColorProperty"/>
    public Color PaginationButtonTextColor
    {
        get => (Color)GetValue(PaginationButtonTextColorProperty);
        set => SetValue(PaginationButtonTextColorProperty, value);
    }

    /// <inheritdoc cref="PaginationButtonBorderColorProperty"/>
    public Color PaginationButtonBorderColor
    {
        get => (Color)GetValue(PaginationButtonBorderColorProperty);
        set => SetValue(PaginationButtonBorderColorProperty, value);
    }

    /// <inheritdoc cref="PaginationButtonHoverBackgroundProperty"/>
    public Color PaginationButtonHoverBackground
    {
        get => (Color)GetValue(PaginationButtonHoverBackgroundProperty);
        set => SetValue(PaginationButtonHoverBackgroundProperty, value);
    }

    /// <inheritdoc cref="PaginationSelectedBackgroundProperty"/>
    public Color PaginationSelectedBackground
    {
        get => (Color)GetValue(PaginationSelectedBackgroundProperty);
        set => SetValue(PaginationSelectedBackgroundProperty, value);
    }

    /// <inheritdoc cref="PaginationSelectedTextColorProperty"/>
    public Color PaginationSelectedTextColor
    {
        get => (Color)GetValue(PaginationSelectedTextColorProperty);
        set => SetValue(PaginationSelectedTextColorProperty, value);
    }

    /// <inheritdoc cref="PaginationButtonStyleProperty"/>
    public Style? PaginationButtonStyle
    {
        get => (Style?)GetValue(PaginationButtonStyleProperty);
        set => SetValue(PaginationButtonStyleProperty, value);
    }

    private static void OnBarChanged(BindableObject b) => (b as DataGrid)?.UpdatePaginationBar();

    private static void OnBarStyleChanged(BindableObject b) => (b as DataGrid)?.ApplyPaginationStyle();

    private void InitializePaginationBar()
    {
        _pageSizeButton.Clicked += (_, _) => ShowList(_pageSizeButton, [.. PageSizeList], PageSize, value => PageSize = value);
        _pageNumberButton.Clicked += (_, _) => ShowList(_pageNumberButton, [.. PageOptions], PageNumber, value => PageNumber = value);
        SizeChanged += (_, _) =>
        {
            CloseList();
            UpdatePaginationBar();
        };
        Loaded += (_, _) => UpdatePaginationBar();

        _barReady = true;
        ApplyPaginationStyle();
    }

    private void ApplyPaginationStyle()
    {
        if (!_barReady)
        {
            return;
        }

        CloseList();
        _barButtonStyle = CreateButtonStyle();

        foreach (var button in new[] { FastPreviousPage, PreviousPage, _pageNumberButton, NextPage, FastNextPage, _pageSizeButton })
        {
            button.Style = PaginationButtonStyle ?? _barButtonStyle;
        }

        foreach (var label in new[] { _perPageLabel, _pageLabel })
        {
            label.FontSize = PaginationFontSize;

            if ((PaginationFontFamily ?? FontFamily) is { } family)
            {
                label.FontFamily = family;
            }
        }

        UpdatePaginationBar();
    }

    // Se fijan todas las propiedades visibles para que los estilos implícitos de la app
    // y el tema claro u oscuro del sistema no cambien la barra.
    private Style CreateButtonStyle()
    {
        var style = new Style(typeof(Button));

        void Set(BindableProperty property, object value) => style.Setters.Add(new Setter { Property = property, Value = value });

        Set(Button.BackgroundColorProperty, PaginationButtonBackground);
        Set(Button.TextColorProperty, PaginationButtonTextColor);
        Set(Button.BorderColorProperty, PaginationButtonBorderColor);
        Set(Button.BorderWidthProperty, 1d);
        Set(Button.CornerRadiusProperty, 6);
        Set(Button.PaddingProperty, new Thickness(8, 0));
        Set(Button.FontSizeProperty, PaginationFontSize);
        Set(MinimumWidthRequestProperty, PaginationButtonSize);
        Set(MinimumHeightRequestProperty, PaginationButtonSize);
        Set(VerticalOptionsProperty, LayoutOptions.Center);

        if ((PaginationFontFamily ?? FontFamily) is { } family)
        {
            Set(Button.FontFamilyProperty, family);
        }

        VisualState State(string name, Color background, double opacity)
        {
            var state = new VisualState { Name = name };
            state.Setters.Add(new Setter { Property = Button.BackgroundColorProperty, Value = background });
            state.Setters.Add(new Setter { Property = Button.TextColorProperty, Value = PaginationButtonTextColor });
            state.Setters.Add(new Setter { Property = OpacityProperty, Value = opacity });
            return state;
        }

        var group = new VisualStateGroup { Name = "CommonStates" };
        group.States.Add(State("Normal", PaginationButtonBackground, 1));
        group.States.Add(State("PointerOver", PaginationButtonHoverBackground, 1));
        group.States.Add(State("Pressed", PaginationButtonHoverBackground, 1));
        group.States.Add(State("Disabled", PaginationButtonBackground, 0.45));
        Set(VisualStateManager.VisualStateGroupsProperty, new VisualStateGroupList { group });

        return style;
    }

    private void UpdatePageOptions()
    {
        var count = ItemsSource is null || _totalItems == 0 ? 0 : PageCount;

        // Se ajusta solo el final de la lista para no vaciarla mientras está en uso.
        while (PageOptions.Count > count)
        {
            PageOptions.RemoveAt(PageOptions.Count - 1);
        }

        while (PageOptions.Count < count)
        {
            PageOptions.Add(PageOptions.Count + 1);
        }
    }

    private void UpdatePaginationBar()
    {
        if (!_barReady)
        {
            return;
        }

        var manyPages = PageCount > 1;
        var showNavigation = manyPages || !PaginationAutoHide;
        var showPageSize = PageSizeVisible &&
            (manyPages || !PaginationAutoHide || (PageSizeList.Count > 0 && _totalItems > PageSizeList.Min()));

        _footerView.IsVisible = PaginationEnabled && PaginationBarVisible && (showNavigation || showPageSize);

        if (IsSet(FooterHeightProperty))
        {
            _footerView.MinimumHeightRequest = FooterHeight;
        }

        if (!_footerView.IsVisible)
        {
            CloseList();
            return;
        }

        _pageSizeGroup.IsVisible = showPageSize;
        _navigationGroup.IsVisible = showNavigation;
        _pageSizeButton.Text = PageSize.ToString(CultureInfo.CurrentCulture) + " ▾";
        _pageNumberButton.Text = string.Format(CultureInfo.CurrentCulture, PageNumberFormat ?? "{0}", PageNumber, PageCount) + " ▾";
        FastPreviousPage.IsEnabled = PreviousPage.IsEnabled = PageNumber > 1;
        FastNextPage.IsEnabled = NextPage.IsEnabled = PageNumber < PageCount;

        if (PaginationBarMode != PaginationBarMode.Auto)
        {
            Arrange(PaginationBarMode);
            return;
        }

        foreach (var mode in new[] { PaginationBarMode.Full, PaginationBarMode.Compact, PaginationBarMode.Minimal })
        {
            Arrange(mode);

            if (Width <= 0 || NeededWidth() <= Width)
            {
                return;
            }
        }
    }

    private void Arrange(PaginationBarMode mode)
    {
        _perPageLabel.IsVisible = _pageLabel.IsVisible = mode == PaginationBarMode.Full;
        FastPreviousPage.IsVisible = FastNextPage.IsVisible = mode != PaginationBarMode.Minimal;
    }

    private double NeededWidth()
    {
        double Measure(View view) => view.IsVisible
            ? ((IView)view).Measure(double.PositiveInfinity, double.PositiveInfinity).Width + view.Margin.HorizontalThickness
            : 0;

        return Measure(_pageSizeGroup) + Measure(_navigationGroup);
    }

    private void ShowList(Button anchor, IReadOnlyList<int> values, int current, Action<int> choose)
    {
        CloseList();

        if (values.Count == 0 || Content is not Grid root)
        {
            return;
        }

        var itemHeight = Math.Max(PaginationButtonSize, PaginationFontSize * 2.5);

        var list = new CollectionView
        {
            ItemsSource = values,
            BackgroundColor = PaginationButtonBackground,
            ItemTemplate = new DataTemplate(() =>
            {
                var item = new Button { Style = PaginationButtonStyle ?? _barButtonStyle };
                item.BindingContextChanged += (_, _) =>
                {
                    if (item.BindingContext is not int value)
                    {
                        return;
                    }

                    item.Text = value.ToString(CultureInfo.CurrentCulture);
                    item.BorderWidth = 0;
                    item.CornerRadius = 0;
                    item.HeightRequest = itemHeight;

                    if (value == current)
                    {
                        VisualStateManager.SetVisualStateGroups(item, []);
                        item.BackgroundColor = PaginationSelectedBackground;
                        item.TextColor = PaginationSelectedTextColor;
                    }
                };
                item.Clicked += (_, _) =>
                {
                    if (item.BindingContext is int value)
                    {
                        CloseList();
                        choose(value);
                    }
                };
                return item;
            }),
        };

        var position = PositionOf(anchor, root);
        var height = Math.Min(Math.Min(ListMaxHeight, values.Count * itemHeight), Math.Max(itemHeight, position.Y - 4));
        var width = Math.Max(ListWidth, anchor.Width);

        var panel = new Border
        {
            Content = list,
            BackgroundColor = PaginationButtonBackground,
            Stroke = PaginationButtonBorderColor,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Padding = 1,
            WidthRequest = width,
            HeightRequest = height + 2,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(Math.Clamp(position.X, 0, Math.Max(0, Width - width)), Math.Max(0, position.Y - height - 4), 0, 0),
        };

        // La lista se abre sobre la cuadrícula; tocar fuera la cierra.
        var overlay = new Grid { BackgroundColor = Colors.Transparent };
        // Con el color fijado aquí, los estilos implícitos de la app no pueden taparla.
        var outside = new Grid { BackgroundColor = Colors.Transparent };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => CloseList();
        outside.GestureRecognizers.Add(tap);
        overlay.Add(outside);
        overlay.Add(panel);

        Grid.SetRowSpan(overlay, Math.Max(1, root.RowDefinitions.Count));
        root.Add(overlay);
        _listOverlay = overlay;

        var index = values.ToList().IndexOf(current);

        if (index > 0)
        {
            _ = Dispatcher.Dispatch(() => list.ScrollTo(index, position: ScrollToPosition.Center, animate: false));
        }
    }

    private void CloseList()
    {
        if (_listOverlay is not null && Content is Grid root)
        {
            _ = root.Remove(_listOverlay);
            _listOverlay = null;
        }
    }

    private static Point PositionOf(VisualElement element, VisualElement ancestor)
    {
        double x = 0, y = 0;

        for (var current = element; current is not null && current != ancestor; current = current.Parent as VisualElement)
        {
            x += current.X;
            y += current.Y;
        }

        return new Point(x, y);
    }
}
