namespace Maui.DataGrid;

using System.Diagnostics;
using Maui.DataGrid.Extensions;

/// <summary>
/// Totales de la cuadrícula.
/// </summary>
public partial class DataGrid
{
    private IList<object> _filteredItems = [];

    /// <summary>
    /// Filas que suma la fila de totales. Por defecto, todo lo filtrado.
    /// </summary>
    public static readonly BindableProperty SummaryScopeProperty =
        BindablePropertyExtensions.Create<DataGrid, SummaryScope>(
            defaultValue: SummaryScope.Filtered,
            propertyChanged: (b, _, _) => ((DataGrid)b).CalculateColumnSums());

    /// <summary>
    /// Propiedad <c>bool</c> de la fila que, cuando es verdadera, la deja fuera de los totales.
    /// </summary>
    public static readonly BindableProperty SummaryExcludePropertyNameProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(
            propertyChanged: (b, _, _) => ((DataGrid)b).CalculateColumnSums());

    /// <summary>
    /// Regla de la app para dejar filas fuera de los totales: devuelve verdadero para excluirlas.
    /// Se puede combinar con <see cref="SummaryExcludePropertyName"/>; basta con que una de las dos excluya la fila.
    /// </summary>
    public static readonly BindableProperty SummaryExcludeRuleProperty =
        BindablePropertyExtensions.Create<DataGrid, Func<object, bool>>(
            propertyChanged: (b, _, _) => ((DataGrid)b).CalculateColumnSums());

    /// <summary>
    /// Decimales que se muestran en los totales (0 a 10). No redondea el cálculo, solo lo que se ve.
    /// </summary>
    public static readonly BindableProperty SummaryDecimalsProperty =
        BindablePropertyExtensions.Create<DataGrid, int>(
            defaultValue: 2,
            validateValue: (_, v) => v is int n && n is >= 0 and <= 10,
            propertyChanged: (b, _, _) => ((DataGrid)b).OnSummaryDecimalsChanged());

    public int SummaryDecimals
    {
        get => (int)GetValue(SummaryDecimalsProperty);
        set => SetValue(SummaryDecimalsProperty, value);
    }

    public SummaryScope SummaryScope
    {
        get => (SummaryScope)GetValue(SummaryScopeProperty);
        set => SetValue(SummaryScopeProperty, value);
    }

    public Func<object, bool>? SummaryExcludeRule
    {
        get => (Func<object, bool>?)GetValue(SummaryExcludeRuleProperty);
        set => SetValue(SummaryExcludeRuleProperty, value);
    }

    public string SummaryExcludePropertyName
    {
        get => (string)GetValue(SummaryExcludePropertyNameProperty);
        set => SetValue(SummaryExcludePropertyNameProperty, value);
    }

    /// <summary>
    /// Vuelve a calcular los totales. Sirve cuando cambia un dato de una fila, o la regla de exclusión,
    /// sin que cambie la lista. No vuelve a aplicar filtros ni orden.
    /// </summary>
    public void RefreshSummary()
    {
        if (Dispatcher.IsDispatchRequired)
        {
            _ = Dispatcher.Dispatch(RefreshSummaryNow);
        }
        else
        {
            RefreshSummaryNow();
        }
    }

    private void RefreshSummaryNow()
    {
        // Si la lista acaba de cambiar, primero se ponen las filas al día.
        FlushPendingRebuild();
        CalculateColumnSums();
    }

    private IEnumerable<object> SummaryItems => SummaryScope == SummaryScope.Page ? InternalItems : _filteredItems;

    /// <summary>
    /// Filas que entran en los totales, o <c>null</c> si la exclusión no se puede aplicar.
    /// </summary>
    internal List<object>? GetSummaryRows()
    {
        var property = SummaryExcludePropertyName;
        var rule = SummaryExcludeRule;

        try
        {
            var rows = new List<object>();

            foreach (var item in SummaryItems)
            {
                if (item == null)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(property))
                {
                    if (!item.TryGetValueByPath(property, out var flag) || flag is not (null or bool))
                    {
                        Trace.TraceError("SummaryExcludePropertyName '{0}' no es una propiedad bool de {1}.", property, item.GetType().Name);
                        return null;
                    }

                    if (flag is true)
                    {
                        continue;
                    }
                }

                if (rule?.Invoke(item) != true)
                {
                    rows.Add(item);
                }
            }

            return rows;
        }
#pragma warning disable CA1031 // La regla o un getter de la app pueden lanzar cualquier excepción
        catch (Exception ex)
        {
            Trace.TraceError("Error al elegir las filas de los totales: {0}", ex);
            return null;
        }
#pragma warning restore CA1031
    }

    private void OnSummaryDecimalsChanged()
    {
        foreach (var column in Columns ?? [])
        {
            column.RefreshSummaryLabel();
        }

        ColumnWidths.InvalidateAutoWidths();
    }

    private void OnSummaryRowVisibleChanged()
    {
        // Los totales pueden activarse después de cargar las filas.
        if (SummaryRowVisible)
        {
            _summaryRow?.InitializeSummaryRow();
            CalculateColumnSums();
        }
    }

    private void CalculateColumnSums()
    {
        if (!SummaryRowVisible || Columns == null)
        {
            return;
        }

        List<object>? rows = null;
        var read = false;

        foreach (var column in Columns)
        {
            if (column.UsesSummaryRows)
            {
                if (!read)
                {
                    rows = GetSummaryRows();
                    read = true;
                }

                column.DataGrid ??= this;
                column.CalculateSummary(rows);
            }
        }

        // Las columnas Auto pueden tener que ensancharse para la cifra nueva.
        ColumnWidths.InvalidateAutoWidths();
    }
}
