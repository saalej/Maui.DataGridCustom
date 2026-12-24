namespace Maui.DataGrid;

using System.Collections;
using System.Collections.Specialized;

/// <summary>
/// Cambios en la lista de datos y en la selección.
/// </summary>
public partial class DataGrid
{
    private const int MaxRebuildRetries = 50;

    private CollectionListener? _itemsListener;
    private int _rebuildPending;
    private int _rebuildRetries;
    private bool _selectionFromCode;
    private bool _replacingRows;

    private void ListenTo(IEnumerable? items)
    {
        _itemsListener?.Detach();
        _itemsListener = items is INotifyCollectionChanged source ? new(this, source) : null;
    }

    /// <summary>
    /// Reacciona a los cambios de la lista. Puede llegar desde otro hilo. Varios cambios seguidos,
    /// como vaciar y volver a llenar, producen una sola reconstrucción en el siguiente turno de la interfaz.
    /// </summary>
    private void OnItemsSourceCollectionChanged()
    {
        // Se invalidan en el hilo que avisa para que nadie los lea viejos mientras espera la interfaz.
        _internalItemsHashSet = null;
        _originalItemsCache = null;

        if (Interlocked.Exchange(ref _rebuildPending, 1) == 0 && !Dispatcher.Dispatch(RebuildIfPending))
        {
            RebuildIfPending();
        }
    }

    // Para cuando algo necesita las filas al día antes de que llegue el turno de la interfaz.
    private void FlushPendingRebuild()
    {
        if (_rebuildPending != 0 && !Dispatcher.IsDispatchRequired)
        {
            RebuildIfPending();
        }
    }

    private void RebuildIfPending()
    {
        if (_rebuildPending == 0)
        {
            return;
        }

        try
        {
            SortFilterAndPaginate();
            _rebuildRetries = 0;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException && _rebuildRetries < MaxRebuildRetries)
        {
            // Otro hilo cambió la lista mientras se leía: se vuelve a intentar en el siguiente turno.
            _rebuildRetries++;
            _originalItemsCache = null;
            _rebuildPending = 1;
            _ = Dispatcher.Dispatch(RebuildIfPending);
        }
    }

    private void ReplaceRows(IEnumerable<object> rows)
    {
        _replacingRows = true;

        try
        {
            InternalItems.ReplaceRange(rows);
        }
        finally
        {
            _replacingRows = false;
        }
    }

    // Un toque deja una fila marcada. Una selección vacía la provoca una recarga o un cambio de modo,
    // salvo en selección múltiple, donde también se toca para desmarcar la última.
    private bool IsUserSelection(SelectionChangedEventArgs e) =>
        !_selectionFromCode && (e.CurrentSelection.Count > 0 || (SelectionMode == SelectionMode.Multiple && !_replacingRows));

    // La selección viene del código cuando la tabla nativa todavía no tiene el valor nuevo.
    private void OnSelectedItemChanging(object? value) =>
        _selectionFromCode = !ReferenceEquals(_collectionView.SelectedItem, value);

    private void OnSelectedItemsChanging(IList<object>? value)
    {
        var current = _collectionView.SelectedItems;
        _selectionFromCode = value == null || current == null || !current.SequenceEqual(value);
    }

    private bool IsColumnTypeUnknown(SortData? sortData) =>
        sortData != null && sortData.Index < Columns.Count && Columns[sortData.Index].DataType == null;

    // La lista suele vivir más que la pantalla: con una referencia débil no retiene la cuadrícula.
    private sealed class CollectionListener
    {
        private readonly WeakReference<DataGrid> _grid;
        private readonly INotifyCollectionChanged _source;

        public CollectionListener(DataGrid grid, INotifyCollectionChanged source)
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
                grid.OnItemsSourceCollectionChanged();
            }
            else
            {
                Detach();
            }
        }
    }
}
