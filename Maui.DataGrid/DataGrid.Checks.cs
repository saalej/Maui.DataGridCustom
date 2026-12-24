namespace Maui.DataGrid;

using System.Collections.Specialized;
using System.Windows.Input;
using Maui.DataGrid.Collections;
using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <content>
/// Casillas y filas marcadas.
/// </content>
public partial class DataGrid
{
    /// <summary>
    /// Filas marcadas con una <see cref="DataGridSelectionColumn"/>, de todas las páginas.
    /// Se compara por el mismo objeto: si se recargan los datos con objetos nuevos, se desmarcan.
    /// </summary>
    public static readonly BindableProperty CheckedItemsProperty =
        BindablePropertyExtensions.Create<DataGrid, IList<object>>(
            defaultBindingMode: BindingMode.TwoWay,
            propertyChanged: (b, _, n) => ((DataGrid)b).OnCheckedItemsReplaced((IList<object>?)n),
            coerceValue: (_, v) => v ?? new ObservableRangeCollection<object>(),
            defaultValueCreator: b =>
            {
                var items = new ObservableRangeCollection<object>();
                (b as DataGrid)?.ListenToChecked(items);
                return items;
            });

    /// <summary>Se ejecuta cuando cambian las filas marcadas. Recibe un <see cref="DataGridCheckedEventArgs"/>.</summary>
    public static readonly BindableProperty CheckedChangedCommandProperty =
        BindablePropertyExtensions.Create<DataGrid, ICommand>();

    /// <summary>Color de las casillas. Conviene un tono medio: Windows dibuja la palomita blanca o negra según el sistema.</summary>
    public static readonly BindableProperty CheckBoxColorProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(
            defaultValue: Color.FromArgb("#3B7DD8"),
            propertyChanged: (b, _, _) => ((DataGrid)b).RefreshChecks());

    /// <summary>Muestra bajo las filas cuántas hay marcadas y cómo quitar la selección.</summary>
    public static readonly BindableProperty CheckedBarVisibleProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(true, propertyChanged: (b, _, _) => ((DataGrid)b).UpdateCheckedBar());

    /// <summary>Texto del aviso; {0} es el número de filas marcadas.</summary>
    public static readonly BindableProperty CheckedTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(
            "Seleccionadas: {0}",
            propertyChanged: (b, _, _) => ((DataGrid)b).UpdateCheckedBar());

    /// <summary>Texto que se agrega cuando el filtro oculta filas marcadas; {0} es cuántas.</summary>
    public static readonly BindableProperty CheckedHiddenTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(
            "(ocultas por el filtro: {0})",
            propertyChanged: (b, _, _) => ((DataGrid)b).UpdateCheckedBar());

    /// <summary>Texto del botón que quita la selección.</summary>
    public static readonly BindableProperty ClearCheckedTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(
            "Quitar selección",
            propertyChanged: (b, _, _) => ((DataGrid)b).UpdateCheckedBar());

    private readonly WeakEventManager _checkStateEventManager = new();

    // Las que ya estuvieron en los datos: si desaparecen, se desmarcan.
    private readonly HashSet<object> _seenChecked = new(ReferenceEqualityComparer.Instance);

    private CheckedListener? _checkedListener;
    private HashSet<object>? _checkedSet;
    private IList<object> _sourceItems = [];
    private bool _updatingChecks;

    internal event EventHandler CheckStateChanged
    {
        add => _checkStateEventManager.AddEventHandler(value);
        remove => _checkStateEventManager.RemoveEventHandler(value);
    }

    /// <inheritdoc cref="CheckedItemsProperty"/>
    public IList<object> CheckedItems
    {
        get => (IList<object>)GetValue(CheckedItemsProperty);
        set => SetValue(CheckedItemsProperty, value);
    }

    /// <inheritdoc cref="CheckedChangedCommandProperty"/>
    public ICommand? CheckedChangedCommand
    {
        get => (ICommand?)GetValue(CheckedChangedCommandProperty);
        set => SetValue(CheckedChangedCommandProperty, value);
    }

    /// <inheritdoc cref="CheckBoxColorProperty"/>
    public Color CheckBoxColor
    {
        get => (Color)GetValue(CheckBoxColorProperty);
        set => SetValue(CheckBoxColorProperty, value);
    }

    /// <inheritdoc cref="CheckedBarVisibleProperty"/>
    public bool CheckedBarVisible
    {
        get => (bool)GetValue(CheckedBarVisibleProperty);
        set => SetValue(CheckedBarVisibleProperty, value);
    }

    /// <inheritdoc cref="CheckedTextProperty"/>
    public string CheckedText
    {
        get => (string)GetValue(CheckedTextProperty);
        set => SetValue(CheckedTextProperty, value);
    }

    /// <inheritdoc cref="CheckedHiddenTextProperty"/>
    public string CheckedHiddenText
    {
        get => (string)GetValue(CheckedHiddenTextProperty);
        set => SetValue(CheckedHiddenTextProperty, value);
    }

    /// <inheritdoc cref="ClearCheckedTextProperty"/>
    public string ClearCheckedText
    {
        get => (string)GetValue(ClearCheckedTextProperty);
        set => SetValue(ClearCheckedTextProperty, value);
    }

    /// <summary>
    /// Gets cuántas filas marcadas no se ven por el filtro.
    /// </summary>
    public int HiddenCheckedCount
    {
        get
        {
            if (CheckedItems.Count == 0)
            {
                return 0;
            }

            var shown = new HashSet<object>(_filteredItems, ReferenceEqualityComparer.Instance);
            return CheckedItems.Count(item => !shown.Contains(item));
        }
    }

    /// <summary>
    /// Desmarca todas las filas, también las que no se ven.
    /// </summary>
    public void ClearCheckedItems() => SetChecked([.. CheckedItems], false);

    /// <summary>
    /// Vuelve a leer las casillas. Hace falta cuando la clase de la fila no avisa de sus cambios.
    /// </summary>
    public void RefreshChecks()
    {
        _checkStateEventManager.HandleEvent(this, EventArgs.Empty, nameof(CheckStateChanged));
        UpdateCheckedBar();
    }

    internal bool IsItemChecked(object item)
        => (_checkedSet ??= new HashSet<object>(CheckedItems, ReferenceEqualityComparer.Instance)).Contains(item);

    /// <summary>
    /// Estado de la casilla del encabezado: si hay algo que marcar y si ya está todo marcado.
    /// </summary>
    /// <param name="column">Columna de la casilla.</param>
    /// <returns>Si hay filas que se puedan marcar y si todas lo están.</returns>
    internal (bool Any, bool All) GetSelectAllState(DataGridCheckBoxColumn column)
    {
        var any = false;

        foreach (var item in _filteredItems)
        {
            if (!column.CanCheck(item))
            {
                continue;
            }

            any = true;

            if (!column.GetChecked(this, item))
            {
                return (true, false);
            }
        }

        return (any, any);
    }

    // Cambio hecho por quien usa la app, desde una casilla o desde la del encabezado.
    internal void ApplyCheck(DataGridCheckBoxColumn column, IEnumerable<object> items, bool isChecked)
    {
        var changed = items.Where(item => column.CanCheck(item) && column.GetChecked(this, item) != isChecked).ToList();

        if (column is DataGridSelectionColumn)
        {
            SetChecked(changed, isChecked, column.CheckedChangedCommand);
            return;
        }

        changed.RemoveAll(item => !item.TrySetValueByPath(column.PropertyName, isChecked));

        RefreshChecks();

        if (changed.Count > 0)
        {
            // El total puede excluir filas según este mismo valor.
            RefreshSummary();
            column.CheckedChangedCommand?.Execute(new DataGridCheckedEventArgs(changed, isChecked));
        }
    }

    internal void ApplyCheckToAll(DataGridCheckBoxColumn column, bool isChecked)
    {
        FlushPendingRebuild();
        ApplyCheck(column, [.. _filteredItems], isChecked);
    }

    private void SetChecked(List<object> items, bool isChecked, ICommand? columnCommand = null)
    {
        if (items.Count == 0)
        {
            RefreshChecks();
            return;
        }

        var list = CheckedItems;

        _updatingChecks = true;

        try
        {
            if (isChecked)
            {
                foreach (var item in items)
                {
                    list.Add(item);
                    _ = _seenChecked.Add(item);
                }
            }
            else
            {
                var removed = new HashSet<object>(items, ReferenceEqualityComparer.Instance);

                for (var i = list.Count - 1; i >= 0; i--)
                {
                    if (removed.Contains(list[i]))
                    {
                        list.RemoveAt(i);
                    }
                }

                _seenChecked.ExceptWith(removed);
            }
        }
        finally
        {
            _updatingChecks = false;
            _checkedSet = null;
        }

        RefreshChecks();

        var args = new DataGridCheckedEventArgs(items, isChecked);
        columnCommand?.Execute(args);
        CheckedChangedCommand?.Execute(args);
    }

    // Se llama con cada reconstrucción: lo que ya no está en los datos no puede quedar marcado.
    private void SyncCheckedWithData(IList<object> sourceItems)
    {
        _sourceItems = sourceItems;

        if (CheckedItems.Count == 0)
        {
            _seenChecked.Clear();
            return;
        }

        var present = new HashSet<object>(sourceItems, ReferenceEqualityComparer.Instance);
        var gone = new List<object>();

        foreach (var item in CheckedItems)
        {
            if (present.Contains(item))
            {
                _ = _seenChecked.Add(item);
            }
            else if (_seenChecked.Contains(item))
            {
                gone.Add(item);
            }
        }

        if (gone.Count > 0)
        {
            SetChecked(gone, false);
        }
    }

    private void OnCheckedItemsReplaced(IList<object>? items)
    {
        ListenToChecked(items);
        _seenChecked.Clear();
        OnCheckedCollectionChanged();
    }

    private void ListenToChecked(IList<object>? items)
    {
        _checkedListener?.Detach();
        _checkedListener = items is INotifyCollectionChanged source ? new(this, source) : null;
    }

    // Cambios que hace la app en su propia lista.
    private void OnCheckedCollectionChanged()
    {
        if (_updatingChecks)
        {
            return;
        }

        if (Dispatcher.IsDispatchRequired)
        {
            _ = Dispatcher.Dispatch(OnCheckedCollectionChanged);
            return;
        }

        _checkedSet = null;

        var present = new HashSet<object>(_sourceItems, ReferenceEqualityComparer.Instance);
        _seenChecked.UnionWith(CheckedItems.Where(present.Contains));

        RefreshChecks();
    }

    private void UpdateCheckedBar()
    {
        if (_checkedBar == null)
        {
            return;
        }

        var count = CheckedItems.Count;
        var visible = CheckedBarVisible && count > 0 && Columns?.Any(c => c is DataGridSelectionColumn && c.IsVisible) == true;

        _checkedBar.IsVisible = visible;

        if (!visible)
        {
            return;
        }

        var hidden = HiddenCheckedCount;
        var text = string.Format(System.Globalization.CultureInfo.CurrentCulture, CheckedText, count);

        _checkedLabel.Text = hidden > 0
            ? $"{text} {string.Format(System.Globalization.CultureInfo.CurrentCulture, CheckedHiddenText, hidden)}"
            : text;
        _clearCheckedButton.Text = ClearCheckedText;
        _checkedLabel.FontSize = FontSize;
        _clearCheckedButton.FontSize = FontSize;
    }

    private void OnClearCheckedClicked(object? sender, EventArgs e) => ClearCheckedItems();

    private sealed class CheckedListener
    {
        private readonly WeakReference<DataGrid> _grid;
        private readonly INotifyCollectionChanged _source;

        public CheckedListener(DataGrid grid, INotifyCollectionChanged source)
        {
            _grid = new(grid);
            _source = source;
            _source.CollectionChanged += OnChanged;
        }

        public void Detach() => _source.CollectionChanged -= OnChanged;

        private void OnChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_grid.TryGetTarget(out var grid))
            {
                grid.OnCheckedCollectionChanged();
            }
            else
            {
                Detach();
            }
        }
    }
}
