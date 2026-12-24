namespace Maui.DataGrid;

/// <summary>
/// Parámetro de <c>CheckedChangedCommand</c>: las filas que se acaban de marcar o desmarcar.
/// </summary>
/// <param name="items">Filas que cambiaron.</param>
/// <param name="isChecked">True si se marcaron.</param>
public sealed class DataGridCheckedEventArgs(IReadOnlyList<object> items, bool isChecked) : EventArgs
{
    /// <summary>Gets las filas que cambiaron.</summary>
    public IReadOnlyList<object> Items { get; } = items;

    /// <summary>Gets a value indicating whether se marcaron.</summary>
    public bool IsChecked { get; } = isChecked;
}
