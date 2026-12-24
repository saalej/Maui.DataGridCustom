namespace Maui.DataGrid;

using System.ComponentModel;
using Microsoft.Maui.Controls;

/// <summary>
/// Crea las casillas de la cuadrícula, con el cuadro centrado.
/// </summary>
internal static class CheckBoxes
{
    internal static CheckBox Create(LayoutOptions horizontal, LayoutOptions vertical)
    {
        // Estilo propio y vacío: los estilos de la app no deben cambiar cómo se ve la casilla.
        var box = new CheckBox
        {
            Style = new Style(typeof(CheckBox)),
            HorizontalOptions = horizontal,
            VerticalOptions = vertical,
        };

        Fit(box);
        return box;
    }

    /// <summary>
    /// Centra una casilla puesta en una celda por una plantilla, respetando lo que la plantilla haya fijado.
    /// </summary>
    /// <param name="box">La casilla.</param>
    /// <param name="column">La columna de la celda.</param>
    internal static void Align(CheckBox box, DataGridColumn column)
    {
        if (!box.IsSet(View.HorizontalOptionsProperty))
        {
            box.HorizontalOptions = column.HorizontalContentAlignment;
        }

        if (!box.IsSet(View.VerticalOptionsProperty))
        {
            box.VerticalOptions = column.VerticalContentAlignment;
        }

        if (!box.IsSet(VisualElement.MinimumWidthRequestProperty) && !box.IsSet(VisualElement.WidthRequestProperty))
        {
            Fit(box);
        }
    }

    // Windows le da 120 de ancho como mínimo y dibuja el cuadro a la izquierda; sin mínimo queda centrado.
    private static void Fit(CheckBox box) => box.MinimumWidthRequest = 0;
}

/// <summary>
/// La casilla de una fila. Se reutiliza con la fila: al cambiar de objeto solo vuelve a leer su valor.
/// </summary>
internal sealed class CheckCellView : Grid
{
    private readonly DataGrid _dataGrid;
    private readonly DataGridCheckBoxColumn _column;
    private readonly CheckBox _box;
    private readonly Listener _listener;

    private INotifyPropertyChanged? _item;
    private bool _updating;
    private bool _isLoaded;

    public CheckCellView(DataGrid dataGrid, DataGridCheckBoxColumn column)
    {
        _dataGrid = dataGrid;
        _column = column;
        _listener = new Listener(this);

        _box = CheckBoxes.Create(column.HorizontalContentAlignment, column.VerticalContentAlignment);
        _box.CheckedChanged += OnCheckedChanged;
        Padding = column.Padding;
        MinimumWidthRequest = 48;
        Add(_box);

        Loaded += (_, _) =>
        {
            _isLoaded = true;
            _dataGrid.CheckStateChanged += OnCheckStateChanged;
            Listen();
            Update();
        };
        Unloaded += (_, _) =>
        {
            _isLoaded = false;
            _dataGrid.CheckStateChanged -= OnCheckStateChanged;
            StopListening();
        };
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        if (_isLoaded)
        {
            Listen();
        }

        Update();
    }

    private void Update()
    {
        var item = BindingContext;
        var isChecked = item != null && _column.GetChecked(_dataGrid, item);
        var canCheck = item != null && _column.CanCheck(item);

        _box.Color = _dataGrid.CheckBoxColor;

        _updating = true;
        _box.IsChecked = isChecked;
        _updating = false;

        // Solo lectura: se ve normal y el clic pasa a la fila, como en una celda de texto.
        _box.InputTransparent = _column.IsReadOnlyColumn;
        _box.Opacity = canCheck || _column.IsReadOnlyColumn ? 1 : 0.38;
    }

    private void Listen()
    {
        StopListening();

        if (BindingContext is INotifyPropertyChanged item)
        {
            _item = item;
            _item.PropertyChanged += _listener.OnItemChanged;
        }
    }

    private void StopListening()
    {
        if (_item != null)
        {
            _item.PropertyChanged -= _listener.OnItemChanged;
            _item = null;
        }
    }

    private void OnCheckStateChanged(object? sender, EventArgs e) => Update();

    private void OnCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_updating || BindingContext is not { } item)
        {
            return;
        }

        var isChecked = e.Value;

        // Se aplica después del evento: corregir la casilla dentro de él deja a MAUI en un ciclo.
        _ = Dispatcher.Dispatch(() =>
        {
            if (_column.CanCheck(item))
            {
                _dataGrid.ApplyCheck(_column, [item], isChecked);
            }

            // Si no se pudo cambiar, la casilla vuelve a mostrar lo que hay.
            Update();
        });
    }

    private sealed class Listener(CheckCellView view)
    {
        private readonly WeakReference<CheckCellView> _view = new(view);

        public void OnItemChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!_view.TryGetTarget(out var view))
            {
                return;
            }

            if (view.Dispatcher.IsDispatchRequired)
            {
                _ = view.Dispatcher.Dispatch(view.Update);
            }
            else
            {
                view.Update();
            }
        }
    }
}

/// <summary>
/// La casilla del encabezado, que marca o desmarca todo lo filtrado.
/// </summary>
internal sealed class SelectAllView : Grid
{
    private readonly DataGridCheckBoxColumn _column;
    private readonly CheckBox _box;

    private DataGrid? _dataGrid;
    private bool _updating;

    public SelectAllView(DataGridCheckBoxColumn column)
    {
        _column = column;
        _box = CheckBoxes.Create(LayoutOptions.Center, LayoutOptions.Center);
        _box.CheckedChanged += OnCheckedChanged;
        SemanticProperties.SetDescription(_box, "Seleccionar todo");

        // Fondo claro para que la casilla se vea igual sobre cualquier color de encabezado.
        Add(new BoxView
        {
            Color = Colors.White,
            CornerRadius = 6,
            WidthRequest = 26,
            HeightRequest = 26,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
        });
        Add(_box);

        Loaded += (_, _) => Attach();
        Unloaded += (_, _) =>
        {
            if (_dataGrid != null)
            {
                _dataGrid.CheckStateChanged -= OnCheckStateChanged;
            }
        };
    }

    internal void Attach()
    {
        _dataGrid = _column.DataGrid;

        if (_dataGrid != null)
        {
            _dataGrid.CheckStateChanged -= OnCheckStateChanged;
            _dataGrid.CheckStateChanged += OnCheckStateChanged;
        }

        Update();
    }

    private void OnCheckStateChanged(object? sender, EventArgs e) => Update();

    private void Update()
    {
        IsVisible = _column.ShowSelectAll && !_column.IsReadOnlyColumn;

        if (_dataGrid == null || !IsVisible)
        {
            return;
        }

        _box.Color = _dataGrid.CheckBoxColor;

        var (any, all) = _dataGrid.GetSelectAllState(_column);

        _updating = true;
        _box.IsChecked = all;
        _updating = false;
        _box.Opacity = any ? 1 : 0.38;
    }

    private void OnCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (!_updating)
        {
            var isChecked = e.Value;

            _ = Dispatcher.Dispatch(() =>
            {
                _dataGrid?.ApplyCheckToAll(_column, isChecked);
                Update();
            });
        }
    }
}
