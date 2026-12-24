namespace Maui.DataGrid;

using System.Globalization;
using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

/// <content>
/// Ventana de filtro de una columna.
/// </content>
public partial class DataGrid
{
    /// <summary>Título de la ventana de filtro; {0} es el título de la columna.</summary>
    public static readonly BindableProperty FilterTitleTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("Filtrar: {0}");

    /// <summary>Botón que aplica el filtro.</summary>
    public static readonly BindableProperty FilterApplyTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("Aplicar");

    /// <summary>Botón que quita el filtro de la columna.</summary>
    public static readonly BindableProperty FilterRemoveTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("Quitar");

    /// <summary>Opción "contiene".</summary>
    public static readonly BindableProperty FilterContainsTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("Contiene");

    /// <summary>Opción "empieza con".</summary>
    public static readonly BindableProperty FilterStartsTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("Empieza con");

    /// <summary>Opción "igual a".</summary>
    public static readonly BindableProperty FilterEqualsTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("Igual a");

    /// <summary>Límite inferior.</summary>
    public static readonly BindableProperty FilterFromTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("Desde");

    /// <summary>Límite superior.</summary>
    public static readonly BindableProperty FilterToTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("Hasta");

    /// <summary>Opción verdadera.</summary>
    public static readonly BindableProperty FilterYesTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("Sí");

    /// <summary>Opción falsa.</summary>
    public static readonly BindableProperty FilterNoTextProperty = BindablePropertyExtensions.Create<DataGrid, string>("No");

    /// <inheritdoc cref="FilterTitleTextProperty"/>
    public string FilterTitleText
    {
        get => (string)GetValue(FilterTitleTextProperty);
        set => SetValue(FilterTitleTextProperty, value);
    }

    /// <inheritdoc cref="FilterApplyTextProperty"/>
    public string FilterApplyText
    {
        get => (string)GetValue(FilterApplyTextProperty);
        set => SetValue(FilterApplyTextProperty, value);
    }

    /// <inheritdoc cref="FilterRemoveTextProperty"/>
    public string FilterRemoveText
    {
        get => (string)GetValue(FilterRemoveTextProperty);
        set => SetValue(FilterRemoveTextProperty, value);
    }

    /// <inheritdoc cref="FilterContainsTextProperty"/>
    public string FilterContainsText
    {
        get => (string)GetValue(FilterContainsTextProperty);
        set => SetValue(FilterContainsTextProperty, value);
    }

    /// <inheritdoc cref="FilterStartsTextProperty"/>
    public string FilterStartsText
    {
        get => (string)GetValue(FilterStartsTextProperty);
        set => SetValue(FilterStartsTextProperty, value);
    }

    /// <inheritdoc cref="FilterEqualsTextProperty"/>
    public string FilterEqualsText
    {
        get => (string)GetValue(FilterEqualsTextProperty);
        set => SetValue(FilterEqualsTextProperty, value);
    }

    /// <inheritdoc cref="FilterFromTextProperty"/>
    public string FilterFromText
    {
        get => (string)GetValue(FilterFromTextProperty);
        set => SetValue(FilterFromTextProperty, value);
    }

    /// <inheritdoc cref="FilterToTextProperty"/>
    public string FilterToText
    {
        get => (string)GetValue(FilterToTextProperty);
        set => SetValue(FilterToTextProperty, value);
    }

    /// <inheritdoc cref="FilterYesTextProperty"/>
    public string FilterYesText
    {
        get => (string)GetValue(FilterYesTextProperty);
        set => SetValue(FilterYesTextProperty, value);
    }

    /// <inheritdoc cref="FilterNoTextProperty"/>
    public string FilterNoText
    {
        get => (string)GetValue(FilterNoTextProperty);
        set => SetValue(FilterNoTextProperty, value);
    }

    // El botón del encabezado solo existe en el modo de ventana; relleno cuando hay filtro puesto.
    internal void UpdateFilterButton(DataGridColumn column)
    {
        var visible = FilterMode == DataGridFilterMode.Icon && FilteringEnabled && column.FilteringEnabled
            && !string.IsNullOrEmpty(column.PropertyName) && column is not (DataGridActionsColumn or DataGridCheckBoxColumn);

        if (column.FilterButton == null)
        {
            if (!visible || column.HeaderCell == null)
            {
                return;
            }

            var button = new Button
            {
                Style = new Style(typeof(Button)),
                BackgroundColor = Colors.Transparent,
                BorderWidth = 0,
                Padding = 0,
                MinimumWidthRequest = 32,
                MinimumHeightRequest = 32,
                WidthRequest = 32,
                HeightRequest = 32,
                VerticalOptions = LayoutOptions.Center,
            };
            button.Clicked += (_, _) => ShowFilter(column);

            var icon = new Path
            {
                Data = (Geometry?)new PathGeometryConverter().ConvertFromInvariantString("M3,5 L21,5 L14,13 L14,20 L10,18 L10,13 Z"),
                StrokeThickness = 1.6,
                WidthRequest = 24,
                HeightRequest = 24,
                Scale = 0.75,
                InputTransparent = true,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            };

            var holder = new Grid { Children = { button, icon } };
            column.HeaderLabelContainer.ColumnDefinitions.Add(new(GridLength.Auto));
            column.HeaderLabelContainer.Add(holder, column.HeaderLabelContainer.ColumnDefinitions.Count - 1);
            column.FilterButton = button;
        }

        var parent = (Grid)column.FilterButton.Parent;
        parent.IsVisible = visible;

        var path = parent.Children.OfType<Path>().First();
        var ink = column.HeaderLabel.TextColor ?? Colors.Black;
        path.Stroke = new SolidColorBrush(ink);
        path.Fill = new SolidColorBrush(column.Filter is { IsEmpty: false } ? ink : Colors.Transparent);
        SemanticProperties.SetDescription(column.FilterButton, string.Format(CultureInfo.CurrentCulture, FilterTitleText, column.Title));
    }

    internal void ShowFilter(DataGridColumn column)
    {
        column.InitializeDataType();

        var ink = Color.FromArgb("#17202E");
        var current = column.Filter;
        var body = new VerticalStackLayout { Spacing = 8 };
        Func<DataGridFilter?> read = static () => null;

        Entry Box(string? text, string placeholder, Keyboard keyboard)
        {
            var entry = new Entry
            {
                Text = text,
                Placeholder = placeholder,
                Keyboard = keyboard,
                TextColor = ink,
                PlaceholderColor = Color.FromArgb("#5F6B7A"),
                BackgroundColor = Colors.White,
                MinimumWidthRequest = 220,
            };
            entry.Completed += (_, _) => Apply();
            body.Children.Add(entry);
            return entry;
        }

        // Botones de una sola elección; tocar el elegido lo quita cuando se permite quedar sin ninguno.
        Func<int> Choice(int selected, bool optional, params string[] captions)
        {
            var row = new HorizontalStackLayout { Spacing = 4 };
            var buttons = new List<Button>();

            void Paint()
            {
                for (var i = 0; i < buttons.Count; i++)
                {
                    buttons[i].BackgroundColor = Color.FromArgb(i == selected ? "#0B4F8A" : "#E8EEF7");
                    buttons[i].TextColor = i == selected ? Colors.White : Color.FromArgb("#0B4F8A");
                }
            }

            for (var i = 0; i < captions.Length; i++)
            {
                var index = i;
                var button = ToolButton(captions[i], () =>
                {
                    selected = optional && selected == index ? -1 : index;
                    Paint();
                });
                buttons.Add(button);
                row.Children.Add(button);
            }

            Paint();
            body.Children.Add(row);
            return () => selected;
        }

        switch (column.EffectiveFilterType)
        {
            case DataGridFilterType.Number:
            {
                var from = Box(Convert.ToString(current?.From, CultureInfo.CurrentCulture), FilterFromText, Keyboard.Numeric);
                var to = Box(Convert.ToString(current?.To, CultureInfo.CurrentCulture), FilterToText, Keyboard.Numeric);
                static IComparable? Parse(string? text)
                    => decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var number) ? number : null;
                read = () => new() { From = Parse(from.Text), To = Parse(to.Text) };
                break;
            }

            case DataGridFilterType.Date:
            {
                Func<IComparable?> Day(string caption, IComparable? value)
                {
                    var use = new CheckBox { Color = CheckBoxColor, IsChecked = value != null, MinimumWidthRequest = 0 };
                    var picker = new DatePicker { Date = value as DateTime? ?? DateTime.Today, TextColor = ink, BackgroundColor = Colors.White };
                    picker.DateSelected += (_, _) => use.IsChecked = true;
                    body.Children.Add(new HorizontalStackLayout
                    {
                        Spacing = 8,
                        Children = { use, new Label { Text = caption, TextColor = ink, WidthRequest = 60, VerticalOptions = LayoutOptions.Center }, picker },
                    });
                    return () => use.IsChecked ? picker.Date : null;
                }

                var from = Day(FilterFromText, current?.From);
                var to = Day(FilterToText, current?.To);
                read = () => new() { From = from(), To = to() };
                break;
            }

            case DataGridFilterType.Boolean:
            {
                var choice = Choice(current?.Value switch { true => 0, false => 1, _ => -1 }, true, FilterYesText, FilterNoText);
                read = () => new() { Value = choice() switch { 0 => true, 1 => false, _ => null } };
                break;
            }

            case DataGridFilterType.List:
            {
                var values = _sourceItems
                    .Select(item => item.TryGetValueByPath(column.PropertyName, out var value) ? value?.ToString() ?? string.Empty : string.Empty)
                    .Distinct()
                    .Order(StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
                var boxes = new List<(CheckBox Box, string Value)>();

                foreach (var value in values)
                {
                    var box = new CheckBox { Color = CheckBoxColor, IsChecked = current?.Values?.Contains(value) == true, MinimumWidthRequest = 0 };
                    var label = new Label { Text = value.Length == 0 ? "—" : value, TextColor = ink, VerticalOptions = LayoutOptions.Center };
                    var tap = new TapGestureRecognizer();
                    tap.Tapped += (_, _) => box.IsChecked = !box.IsChecked;
                    label.GestureRecognizers.Add(tap);
                    boxes.Add((box, value));
                    body.Children.Add(new HorizontalStackLayout { Spacing = 8, Children = { box, label } });
                }

                read = () =>
                {
                    var chosen = boxes.Where(b => b.Box.IsChecked).Select(b => b.Value).ToList();
                    return new() { Values = chosen.Count == 0 ? null : chosen };
                };
                break;
            }

            default:
            {
                var match = Choice((int)(current?.Match ?? DataGridTextMatch.Contains), false, FilterContainsText, FilterStartsText, FilterEqualsText);
                var text = Box(current?.Text, string.Empty, Keyboard.Text);
                read = () => new() { Text = text.Text, Match = (DataGridTextMatch)match() };
                break;
            }
        }

        void Apply()
        {
            var filter = read();
            CloseFullText();
            column.Filter = filter is { IsEmpty: false } ? filter : null;
        }

        ShowWindow(
            string.Format(CultureInfo.CurrentCulture, FilterTitleText, column.Title),
            body,
            ToolButton(FilterApplyText, Apply),
            ToolButton(FilterRemoveText, () =>
            {
                CloseFullText();
                column.Filter = null;
            }),
            ToolButton(CloseText, CloseFullText));
    }
}
