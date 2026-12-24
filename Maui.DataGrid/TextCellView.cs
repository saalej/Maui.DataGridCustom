namespace Maui.DataGrid;

using System.ComponentModel;
using Microsoft.Maui.Controls;
using Path = Microsoft.Maui.Controls.Shapes.Path;

/// <summary>
/// Celda de texto con "Ver más" o botón de copiar. Las demás celdas de texto son solo una etiqueta.
/// </summary>
internal sealed class TextCellView : Grid
{
    private const double MoreHeight = 20;
    private const double CopySize = 32;

    private readonly DataGrid _dataGrid;
    private readonly DataGridColumn _column;
    private readonly Label _label;
    private readonly Button? _more;
    private readonly Path? _copyIcon;
    private bool _pending;

    public TextCellView(DataGrid dataGrid, DataGridColumn column, Label label, bool showMore)
    {
        _dataGrid = dataGrid;
        _column = column;
        _label = label;

        RowDefinitions = [new(GridLength.Star), new(GridLength.Auto)];
        ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)];
        Add(label);

        if (column.ShowCopyButton)
        {
            var button = new Button
            {
                Style = new Style(typeof(Button)),
                BackgroundColor = Colors.Transparent,
                BorderWidth = 0,
                Padding = 0,
                MinimumWidthRequest = CopySize,
                MinimumHeightRequest = CopySize,
                WidthRequest = CopySize,
                HeightRequest = CopySize,
            };
            SemanticProperties.SetDescription(button, dataGrid.CopyText);
            ToolTipProperties.SetText(button, dataGrid.CopyText);
            button.Clicked += (_, _) =>
            {
                if (!string.IsNullOrEmpty(_label.Text))
                {
                    _dataGrid.CopyToClipboard(_label.Text);
                }
            };

            _copyIcon = new Path
            {
                Data = DataGridIcons.Create(DataGridIcon.Copy),
                Stroke = new SolidColorBrush(dataGrid.ShowMoreColor),
                StrokeThickness = 1.6,
                HeightRequest = 24,
                WidthRequest = 24,
                Scale = 0.75,
                InputTransparent = true,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
            };

            var copy = new Grid { VerticalOptions = LayoutOptions.Center, Children = { button, _copyIcon } };
            this.Add(copy, 1);
            Grid.SetRowSpan((BindableObject)copy, 2);
        }

        if (showMore)
        {
            _more = new Button
            {
                Style = new Style(typeof(Button)),
                Text = dataGrid.ShowMoreText,
                TextColor = dataGrid.ShowMoreColor,
                BackgroundColor = Colors.Transparent,
                BorderWidth = 0,
                Padding = new Thickness(2, 0),
                FontSize = Math.Max(11, label.FontSize - 2),
                MinimumHeightRequest = MoreHeight,
                MinimumWidthRequest = 0,
                HeightRequest = MoreHeight,
                HorizontalOptions = column.HorizontalContentAlignment,
                IsVisible = false,
            };
            _more.Clicked += (_, _) => _dataGrid.ShowFullText(_column.Title, _label.Text ?? string.Empty);
            this.Add(_more, 0, 1);

            SizeChanged += (_, _) => Schedule();
            label.PropertyChanged += OnLabelChanged;
        }
    }

    internal void SetColor(Color textColor, bool isSelected)
    {
        _label.TextColor = textColor;

        var accent = isSelected ? textColor : _dataGrid.ShowMoreColor;

        if (_more != null)
        {
            _more.TextColor = accent;
        }

        if (_copyIcon != null)
        {
            _copyIcon.Stroke = new SolidColorBrush(accent);
        }
    }

    private void OnLabelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == Label.TextProperty.PropertyName)
        {
            Schedule();
        }
    }

    // Se decide después del acomodo: cambiar la celda mientras se mide provoca otro acomodo sin fin.
    private void Schedule()
    {
        if (_pending)
        {
            return;
        }

        _pending = true;
        _ = Dispatcher.Dispatch(Evaluate);
    }

    private void Evaluate()
    {
        _pending = false;

        var width = Width - (_copyIcon != null ? CopySize : 0) - _label.Margin.HorizontalThickness;

        if (_more == null || width <= 0 || Height <= 0)
        {
            return;
        }

        var requested = _column.EffectiveMaxLines;
        var maxLines = requested > 0 ? requested : -1;
        var mode = _column.EffectiveLineBreakMode;
        var wraps = mode is LineBreakMode.WordWrap or LineBreakMode.CharacterWrap;
        var text = _label.Text;
        var truncated = false;

        if (!string.IsNullOrEmpty(text))
        {
            var line = _dataGrid.MeasureText(_label, "Ág", width, false).Height;

            if (line > 0)
            {
                var full = _dataGrid.MeasureText(_label, text, width, wraps);
                var lines = (int)Math.Round(full.Height / line);
                var adaptive = _dataGrid.RowSizing == RowSizing.Adaptive;

                // Lo que cabe: en filas fijas lo dice el alto; en adaptables, el máximo de fila.
                var room = adaptive
                    ? (_dataGrid.MaxRowHeight > 0 ? _dataGrid.MaxRowHeight - _column.EffectivePadding.VerticalThickness : double.PositiveInfinity)
                    : Height;

                var limit = requested > 0 ? requested : int.MaxValue;

                if (!wraps)
                {
                    limit = 1;
                    truncated = full.Width > width + 0.5 || lines > 1;
                }
                else
                {
                    var fit = double.IsInfinity(room) ? int.MaxValue : Math.Max(1, (int)((room / line) + 0.1));
                    truncated = lines > Math.Min(limit, fit);
                }

                if (truncated && wraps && !double.IsInfinity(room))
                {
                    // Se deja sitio para el enlace, sin líneas cortadas por la mitad.
                    var fitWithLink = Math.Max(1, (int)(((room - MoreHeight) / line) + 0.1));
                    maxLines = Math.Min(limit, fitWithLink);
                }
            }
        }

        if (_label.MaxLines != maxLines)
        {
            _label.MaxLines = maxLines;
        }

        _more.IsVisible = truncated;
    }
}
