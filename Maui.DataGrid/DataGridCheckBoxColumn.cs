namespace Maui.DataGrid;

using System.Globalization;
using System.Windows.Input;
using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <summary>
/// Base de las columnas de casillas. Tocar una casilla no dispara la acción de la fila.
/// </summary>
public abstract class DataGridCheckBoxColumn : DataGridColumn
{
    /// <summary>Muestra en el encabezado la casilla que marca todo lo filtrado, incluidas las otras páginas.</summary>
    public static readonly BindableProperty ShowSelectAllProperty = BindableProperty.Create(
        nameof(ShowSelectAll),
        typeof(bool),
        typeof(DataGridCheckBoxColumn),
        false,
        propertyChanged: (b, _, _) => ((DataGridCheckBoxColumn)b).Refresh());

    /// <summary>Propiedad de la fila que dice si su casilla se puede cambiar.</summary>
    public static readonly BindableProperty EnabledPropertyNameProperty = BindableProperty.Create(
        nameof(EnabledPropertyName),
        typeof(string),
        typeof(DataGridCheckBoxColumn),
        propertyChanged: (b, _, _) => ((DataGridCheckBoxColumn)b).Refresh());

    /// <summary>Convierte el valor de <see cref="EnabledPropertyName"/> a verdadero o falso.</summary>
    public static readonly BindableProperty EnabledConverterProperty = BindableProperty.Create(
        nameof(EnabledConverter),
        typeof(IValueConverter),
        typeof(DataGridCheckBoxColumn),
        propertyChanged: (b, _, _) => ((DataGridCheckBoxColumn)b).Refresh());

    /// <summary>Se ejecuta cuando quien usa la app marca o desmarca. Recibe un <see cref="DataGridCheckedEventArgs"/>.</summary>
    public static readonly BindableProperty CheckedChangedCommandProperty = BindableProperty.Create(
        nameof(CheckedChangedCommand),
        typeof(ICommand),
        typeof(DataGridCheckBoxColumn));

    private protected DataGridCheckBoxColumn()
    {
        Width = GridLength.Auto;
        FilteringEnabled = false;
    }

    /// <inheritdoc cref="ShowSelectAllProperty"/>
    public bool ShowSelectAll
    {
        get => (bool)GetValue(ShowSelectAllProperty);
        set => SetValue(ShowSelectAllProperty, value);
    }

    /// <inheritdoc cref="EnabledPropertyNameProperty"/>
    public string? EnabledPropertyName
    {
        get => (string?)GetValue(EnabledPropertyNameProperty);
        set => SetValue(EnabledPropertyNameProperty, value);
    }

    /// <inheritdoc cref="EnabledConverterProperty"/>
    public IValueConverter? EnabledConverter
    {
        get => (IValueConverter?)GetValue(EnabledConverterProperty);
        set => SetValue(EnabledConverterProperty, value);
    }

    /// <inheritdoc cref="CheckedChangedCommandProperty"/>
    public ICommand? CheckedChangedCommand
    {
        get => (ICommand?)GetValue(CheckedChangedCommandProperty);
        set => SetValue(CheckedChangedCommandProperty, value);
    }

    internal virtual bool IsReadOnlyColumn => false;

    internal bool CanCheck(object item)
    {
        if (IsReadOnlyColumn)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(EnabledPropertyName) || !item.TryGetValueByPath(EnabledPropertyName, out var value))
        {
            return true;
        }

        if (EnabledConverter != null)
        {
            value = EnabledConverter.Convert(value, typeof(bool), null, CultureInfo.CurrentCulture);
        }

        return value is not bool enabled || enabled;
    }

    internal abstract bool GetChecked(DataGrid dataGrid, object item);

    private void Refresh() => DataGrid?.RefreshChecks();
}

/// <summary>
/// Casillas para elegir filas. Lo marcado queda en <see cref="Maui.DataGrid.DataGrid.CheckedItems"/> y se conserva
/// al cambiar de página, ordenar o filtrar. No depende de la selección de la cuadrícula.
/// </summary>
public sealed class DataGridSelectionColumn : DataGridCheckBoxColumn
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataGridSelectionColumn"/> class.
    /// </summary>
    public DataGridSelectionColumn()
    {
        ShowSelectAll = true;
        SortingEnabled = false;
    }

    internal override bool GetChecked(DataGrid dataGrid, object item) => dataGrid.IsItemChecked(item);
}

/// <summary>
/// Casillas ligadas a una propiedad verdadero/falso de la fila, indicada en <see cref="DataGridColumn.PropertyName"/>.
/// </summary>
public sealed class DataGridCheckColumn : DataGridCheckBoxColumn
{
    /// <summary>Las casillas solo informan; no se pueden cambiar.</summary>
    public static readonly BindableProperty IsReadOnlyProperty = BindableProperty.Create(
        nameof(IsReadOnly),
        typeof(bool),
        typeof(DataGridCheckColumn),
        false,
        propertyChanged: (b, _, _) => ((DataGridCheckColumn)b).DataGrid?.RefreshChecks());

    /// <inheritdoc cref="IsReadOnlyProperty"/>
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    internal override bool IsReadOnlyColumn => IsReadOnly;

    internal override bool GetChecked(DataGrid dataGrid, object item)
        => !string.IsNullOrWhiteSpace(PropertyName)
            && item.TryGetValueByPath(PropertyName, out var value)
            && value is true;
}
