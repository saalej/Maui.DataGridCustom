namespace Maui.DataGrid;

using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <content>
/// Formato de fechas de la cuadrícula.
/// </content>
public partial class DataGrid
{
    /// <summary>
    /// Formato con el que se muestran las fechas (<see cref="DateTime"/>, <see cref="DateTimeOffset"/> y <see cref="DateOnly"/>)
    /// en las columnas sin <see cref="DataGridColumn.StringFormat"/>. Admite "dd/MM/yyyy HH:mm" o "{0:dd/MM/yyyy HH:mm}".
    /// </summary>
    public static readonly BindableProperty DateFormatProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(propertyChanged: (b, _, _) => (b as DataGrid)?.OnDateFormatChanged());

    private readonly WeakEventManager _cellFormatChangedEventManager = new();

    internal event EventHandler CellFormatChanged
    {
        add => _cellFormatChangedEventManager.AddEventHandler(value);
        remove => _cellFormatChangedEventManager.RemoveEventHandler(value);
    }

    /// <inheritdoc cref="DateFormatProperty"/>
    public string? DateFormat
    {
        get => (string?)GetValue(DateFormatProperty);
        set => SetValue(DateFormatProperty, value);
    }

    private void OnDateFormatChanged()
    {
        _cellFormatChangedEventManager.HandleEvent(this, EventArgs.Empty, nameof(CellFormatChanged));

        // El filtro compara contra el texto que se ve, así que cambia junto con el formato.
        if (FilteringEnabled && ItemsSource != null)
        {
            SortFilterAndPaginate();
        }
    }
}
