namespace Maui.DataGrid;

using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <content>
/// Búsqueda y filtro propios de una columna.
/// </content>
public partial class DataGridColumn
{
    /// <summary>Filtro puesto en la columna desde la ventana o desde el código; null no filtra.</summary>
    public static readonly BindableProperty FilterProperty =
        BindablePropertyExtensions.Create<DataGridColumn, DataGridFilter>(
            defaultBindingMode: BindingMode.TwoWay,
            propertyChanged: (b, _, _) => ((DataGridColumn)b).DataGrid?.OnFiltersChanged(false));

    /// <summary>Control de la ventana de filtro.</summary>
    public static readonly BindableProperty FilterTypeProperty =
        BindablePropertyExtensions.Create<DataGridColumn, DataGridFilterType>(DataGridFilterType.Auto);

    /// <summary>Si el buscador mira esta columna.</summary>
    public static readonly BindableProperty SearchEnabledProperty =
        BindablePropertyExtensions.Create<DataGridColumn, bool>(true, propertyChanged: (b, _, _) => ((DataGridColumn)b).DataGrid?.OnSearchChanged());

    /// <inheritdoc cref="FilterProperty"/>
    public DataGridFilter? Filter
    {
        get => (DataGridFilter?)GetValue(FilterProperty);
        set => SetValue(FilterProperty, value);
    }

    /// <inheritdoc cref="FilterTypeProperty"/>
    public DataGridFilterType FilterType
    {
        get => (DataGridFilterType)GetValue(FilterTypeProperty);
        set => SetValue(FilterTypeProperty, value);
    }

    /// <inheritdoc cref="SearchEnabledProperty"/>
    public bool SearchEnabled
    {
        get => (bool)GetValue(SearchEnabledProperty);
        set => SetValue(SearchEnabledProperty, value);
    }

    internal Button? FilterButton { get; set; }

    internal DataGridFilterType EffectiveFilterType
    {
        get
        {
            if (FilterType != DataGridFilterType.Auto)
            {
                return FilterType;
            }

            var type = DataType == null ? null : Nullable.GetUnderlyingType(DataType) ?? DataType;

            if (type == typeof(bool))
            {
                return DataGridFilterType.Boolean;
            }

            if (type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly))
            {
                return DataGridFilterType.Date;
            }

            return type != null && !type.IsEnum && Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal
                ? DataGridFilterType.Number
                : DataGridFilterType.Text;
        }
    }
}
