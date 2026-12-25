namespace Maui.DataGrid;

using Maui.DataGrid.Extensions;

/// <content>
/// Comportamiento de la columna según el ancho de la cuadrícula.
/// </content>
public partial class DataGridColumn
{
    /// <summary>Lado en el que la columna queda fija al desplazar.</summary>
    public static readonly BindableProperty FrozenProperty =
        BindablePropertyExtensions.Create<DataGridColumn, DataGridFrozen>(
            DataGridFrozen.None,
            propertyChanged: (b, _, _) => (b as DataGridColumn)?.DataGrid?.ScheduleLayout());

    /// <summary>Se ve también cuando la cuadrícula es angosta; las demás van al detalle.</summary>
    public static readonly BindableProperty IsPrimaryProperty =
        BindablePropertyExtensions.Create<DataGridColumn, bool>(
            false,
            propertyChanged: (b, _, _) => (b as DataGridColumn)?.DataGrid?.ScheduleLayout());

    /// <inheritdoc cref="FrozenProperty"/>
    public DataGridFrozen Frozen
    {
        get => (DataGridFrozen)GetValue(FrozenProperty);
        set => SetValue(FrozenProperty, value);
    }

    /// <inheritdoc cref="IsPrimaryProperty"/>
    public bool IsPrimary
    {
        get => (bool)GetValue(IsPrimaryProperty);
        set => SetValue(IsPrimaryProperty, value);
    }

    // IsVisible es de quien usa la DLL; el ancho oculta aparte.
    internal bool IsHiddenByWidth { get; set; }

    internal bool IsShown => IsVisible && !IsHiddenByWidth;

    // Mínimo que pone la adaptación a las columnas que no traen MinWidth.
    internal double FloorWidth { get; set; }

    internal void RaiseLayoutChanged() => OnVisibilityChanged();
}
