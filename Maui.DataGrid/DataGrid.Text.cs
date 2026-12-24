namespace Maui.DataGrid;

using Maui.DataGrid.Extensions;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

/// <content>
/// Texto de las celdas, alto de las filas y ventana de "Ver más".
/// </content>
public partial class DataGrid
{
    /// <summary>Líneas máximas del texto de las celdas; 0 no limita.</summary>
    public static readonly BindableProperty MaxLinesProperty =
        BindablePropertyExtensions.Create<DataGrid, int>(0, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Cómo se corta el texto de las columnas que no dicen otra cosa.</summary>
    public static readonly BindableProperty LineBreakModeProperty =
        BindablePropertyExtensions.Create<DataGrid, LineBreakMode>(LineBreakMode.WordWrap, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Espacio interno de las celdas de las columnas sin <see cref="DataGridColumn.Padding"/> propio.</summary>
    public static readonly BindableProperty CellPaddingProperty =
        BindablePropertyExtensions.Create<DataGrid, Thickness>(Thickness.Zero, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Ofrece "Ver más" en las celdas cuyo texto no cabe.</summary>
    public static readonly BindableProperty ShowMoreEnabledProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(false, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Texto del enlace que abre el contenido completo.</summary>
    public static readonly BindableProperty ShowMoreTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Ver más", propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Color del enlace "Ver más" y del botón de copiar; la fila seleccionada usa el de su texto.</summary>
    public static readonly BindableProperty ShowMoreColorProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(
            defaultValue: Color.FromArgb("#0B4F8A"),
            propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Texto del botón que copia.</summary>
    public static readonly BindableProperty CopyTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Copiar");

    /// <summary>Aviso que aparece después de copiar.</summary>
    public static readonly BindableProperty CopiedTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Copiado");

    /// <summary>Texto del botón que cierra la ventana de "Ver más".</summary>
    public static readonly BindableProperty CloseTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Cerrar");

    /// <summary>Alto fijo (como siempre) o según el contenido.</summary>
    public static readonly BindableProperty RowSizingProperty =
        BindablePropertyExtensions.Create<DataGrid, RowSizing>(RowSizing.Fixed, propertyChanged: (b, _, _) => ((DataGrid)b).OnRowSizingChanged());

    /// <summary>Alto mínimo de fila con alto adaptable; 0 usa <see cref="RowHeight"/>.</summary>
    public static readonly BindableProperty MinRowHeightProperty =
        BindablePropertyExtensions.Create<DataGrid, int>(0, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    /// <summary>Alto máximo de fila con alto adaptable; 0 no limita.</summary>
    public static readonly BindableProperty MaxRowHeightProperty =
        BindablePropertyExtensions.Create<DataGrid, int>(0, propertyChanged: (b, _, _) => OnAppearanceChanged(b));

    private Label? _textProbe;
    private Grid? _fullTextView;

    /// <inheritdoc cref="MaxLinesProperty"/>
    public int MaxLines
    {
        get => (int)GetValue(MaxLinesProperty);
        set => SetValue(MaxLinesProperty, value);
    }

    /// <inheritdoc cref="LineBreakModeProperty"/>
    public LineBreakMode LineBreakMode
    {
        get => (LineBreakMode)GetValue(LineBreakModeProperty);
        set => SetValue(LineBreakModeProperty, value);
    }

    /// <inheritdoc cref="CellPaddingProperty"/>
    public Thickness CellPadding
    {
        get => (Thickness)GetValue(CellPaddingProperty);
        set => SetValue(CellPaddingProperty, value);
    }

    /// <inheritdoc cref="ShowMoreEnabledProperty"/>
    public bool ShowMoreEnabled
    {
        get => (bool)GetValue(ShowMoreEnabledProperty);
        set => SetValue(ShowMoreEnabledProperty, value);
    }

    /// <inheritdoc cref="ShowMoreTextProperty"/>
    public string ShowMoreText
    {
        get => (string)GetValue(ShowMoreTextProperty);
        set => SetValue(ShowMoreTextProperty, value);
    }

    /// <inheritdoc cref="ShowMoreColorProperty"/>
    public Color ShowMoreColor
    {
        get => (Color)GetValue(ShowMoreColorProperty);
        set => SetValue(ShowMoreColorProperty, value);
    }

    /// <inheritdoc cref="CopyTextProperty"/>
    public string CopyText
    {
        get => (string)GetValue(CopyTextProperty);
        set => SetValue(CopyTextProperty, value);
    }

    /// <inheritdoc cref="CopiedTextProperty"/>
    public string CopiedText
    {
        get => (string)GetValue(CopiedTextProperty);
        set => SetValue(CopiedTextProperty, value);
    }

    /// <inheritdoc cref="CloseTextProperty"/>
    public string CloseText
    {
        get => (string)GetValue(CloseTextProperty);
        set => SetValue(CloseTextProperty, value);
    }

    /// <inheritdoc cref="RowSizingProperty"/>
    public RowSizing RowSizing
    {
        get => (RowSizing)GetValue(RowSizingProperty);
        set => SetValue(RowSizingProperty, value);
    }

    /// <inheritdoc cref="MinRowHeightProperty"/>
    public int MinRowHeight
    {
        get => (int)GetValue(MinRowHeightProperty);
        set => SetValue(MinRowHeightProperty, value);
    }

    /// <inheritdoc cref="MaxRowHeightProperty"/>
    public int MaxRowHeight
    {
        get => (int)GetValue(MaxRowHeightProperty);
        set => SetValue(MaxRowHeightProperty, value);
    }

    /// <summary>
    /// Mide un texto como se vería con esa letra. MAUI no avisa si una etiqueta cortó su texto,
    /// así que se compara con lo que ocuparía completo en una etiqueta oculta.
    /// </summary>
    /// <param name="source">Etiqueta de la que se toman la letra y el tamaño.</param>
    /// <param name="text">Texto a medir.</param>
    /// <param name="width">Ancho disponible.</param>
    /// <param name="wrap">Si el texto pasa a otra línea.</param>
    /// <returns>El tamaño que necesita.</returns>
    internal Size MeasureText(Label source, string text, double width, bool wrap)
    {
        if (Content is not Grid root)
        {
            return Size.Zero;
        }

        if (_textProbe == null)
        {
            _textProbe = new Label
            {
                Opacity = 0,
                InputTransparent = true,
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Start,
            };
            AutomationProperties.SetIsInAccessibleTree(_textProbe, false);
            Grid.SetRow(_textProbe, 1);
            root.Add(_textProbe);
        }

        _textProbe.FontSize = source.FontSize;
        _textProbe.FontFamily = source.FontFamily;
        _textProbe.FontAttributes = source.FontAttributes;
        _textProbe.LineBreakMode = wrap ? LineBreakMode.WordWrap : LineBreakMode.NoWrap;
        _textProbe.Text = text;

        var size = ((IView)_textProbe).Measure(wrap ? width : double.PositiveInfinity, double.PositiveInfinity);

        _textProbe.Text = string.Empty;

        return size;
    }

    internal async void CopyToClipboard(string text)
    {
        try
        {
            await Clipboard.Default.SetTextAsync(text).ConfigureAwait(true);
            ShowActionMessage(CopiedText);
        }
        catch (Exception ex)
            when (ex is InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.COMException)
        {
            // Otro programa puede tener ocupado el portapapeles; no vale la pena cerrar la app.
            System.Diagnostics.Debug.WriteLine($"No se pudo copiar: {ex.Message}");
        }
    }

    // Ventana propia: un aviso al pasar el puntero no sirve al tacto.
    internal void ShowFullText(string title, string text)
    {
        if (Content is not Grid root)
        {
            return;
        }

        CloseFullText();

        var ink = Color.FromArgb("#17202E");
        var accent = Color.FromArgb("#0B4F8A");

        Button Action(string caption, Action onClick)
        {
            var button = new Button
            {
                Style = new Style(typeof(Button)),
                Text = caption,
                TextColor = accent,
                BackgroundColor = Color.FromArgb("#E8EEF7"),
                BorderWidth = 0,
                CornerRadius = 6,
                Padding = new Thickness(16, 8),
                MinimumHeightRequest = 40,
            };
            button.Clicked += (_, _) => onClick();
            return button;
        }

        var backdrop = new BoxView { Color = Color.FromArgb("#80000000") };
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => CloseFullText();
        backdrop.GestureRecognizers.Add(tap);

        var card = new Border
        {
            BackgroundColor = Colors.White,
            Stroke = new SolidColorBrush(accent),
            StrokeThickness = 2,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Padding = 16,
            Margin = 16,
            MaximumWidthRequest = 480,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Content = new VerticalStackLayout
            {
                Spacing = 12,
                Children =
                {
                    new Label { Text = title, TextColor = ink, FontAttributes = FontAttributes.Bold, IsVisible = title.Length > 0 },
                    new ScrollView
                    {
                        MaximumHeightRequest = Math.Max(60, Height - 180),
                        Content = new Label { Text = text, TextColor = ink, LineBreakMode = LineBreakMode.WordWrap },
                    },
                    new HorizontalStackLayout
                    {
                        Spacing = 8,
                        HorizontalOptions = LayoutOptions.End,
                        Children = { Action(CopyText, () => CopyToClipboard(text)), Action(CloseText, CloseFullText) },
                    },
                },
            },
        };

        _fullTextView = new Grid { Children = { backdrop, card } };
        Grid.SetRowSpan(_fullTextView, root.RowDefinitions.Count);
        root.Add(_fullTextView);
    }

    internal void CloseFullText()
    {
        if (_fullTextView != null && Content is Grid root)
        {
            _ = root.Remove(_fullTextView);
            _fullTextView = null;
        }
    }

    /// <inheritdoc/>
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        // Los límites de ancho se reparten de nuevo cuando cambia el ancho disponible.
        ColumnWidths?.InvalidateAutoWidths();
    }

    private void UpdateItemSizing()
    {
        // Con alto adaptable cada fila se mide: la primera no sirve de muestra.
        _collectionView.ItemSizingStrategy = RowSizing == RowSizing.Adaptive ? ItemSizingStrategy.MeasureAllItems : ItemSizingStrategy;
    }

    private void OnRowSizingChanged()
    {
        UpdateItemSizing();
        RefreshAppearance();
    }
}
