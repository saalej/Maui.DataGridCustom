namespace Maui.DataGrid;

using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;

/// <summary>
/// Columna de botones por fila. No se ordena ni se filtra, y tocar un botón no dispara la acción de la fila.
/// </summary>
[ContentProperty(nameof(Actions))]
public sealed class DataGridActionsColumn : DataGridColumn
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataGridActionsColumn"/> class.
    /// </summary>
    public DataGridActionsColumn()
    {
        Width = GridLength.Auto;
        SortingEnabled = false;
        FilteringEnabled = false;

        Actions.CollectionChanged += (_, _) =>
        {
            foreach (var action in Actions)
            {
                action.Column = this;
                SetInheritedBindingContext(action, BindingContext);
            }

            RefreshRows();
        };
    }

    /// <summary>
    /// Gets los botones, en el orden en que se muestran.
    /// </summary>
    public ObservableCollection<DataGridAction> Actions { get; } = [];

    internal void RefreshRows() => DataGrid?.RefreshActions();

    /// <inheritdoc/>
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        foreach (var action in Actions)
        {
            SetInheritedBindingContext(action, BindingContext);
        }
    }
}
