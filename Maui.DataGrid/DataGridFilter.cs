namespace Maui.DataGrid;

using System.Globalization;

/// <summary>Qué control ofrece la ventana de filtro de una columna.</summary>
public enum DataGridFilterType
{
    /// <summary>Según el tipo del dato.</summary>
    Auto,

    /// <summary>Texto: contiene, empieza o igual.</summary>
    Text,

    /// <summary>Número: desde y hasta.</summary>
    Number,

    /// <summary>Fecha: desde y hasta.</summary>
    Date,

    /// <summary>Sí o no.</summary>
    Boolean,

    /// <summary>Lista de los valores que hay en la columna.</summary>
    List,
}

/// <summary>Cómo se compara un filtro de texto.</summary>
public enum DataGridTextMatch
{
    /// <summary>El valor contiene el texto.</summary>
    Contains,

    /// <summary>El valor empieza con el texto.</summary>
    StartsWith,

    /// <summary>El valor es igual al texto.</summary>
    Equals,
}

/// <summary>Cómo se muestran los filtros por columna.</summary>
public enum DataGridFilterMode
{
    /// <summary>Una caja de texto en cada encabezado, como siempre.</summary>
    Box,

    /// <summary>Un botón en el encabezado que abre la ventana de filtro.</summary>
    Icon,
}

/// <summary>Qué hace el buscador.</summary>
public enum DataGridSearchMode
{
    /// <summary>Filtra las filas cargadas.</summary>
    Filter,

    /// <summary>No filtra; ejecuta <see cref="DataGrid.SearchCommand"/>.</summary>
    Command,

    /// <summary>Filtra y además ejecuta el comando.</summary>
    Both,
}

/// <summary>
/// Filtro de una columna. Solo se usan las partes que se llenen. Para cambiarlo se asigna otro objeto
/// a <see cref="DataGridColumn.Filter"/>.
/// </summary>
public sealed class DataGridFilter
{
    /// <summary>Gets el texto buscado.</summary>
    public string? Text { get; init; }

    /// <summary>Gets cómo se compara <see cref="Text"/>.</summary>
    public DataGridTextMatch Match { get; init; }

    /// <summary>Gets el menor valor admitido (número o fecha).</summary>
    public IComparable? From { get; init; }

    /// <summary>Gets el mayor valor admitido (número o fecha, con todo ese día).</summary>
    public IComparable? To { get; init; }

    /// <summary>Gets el valor de sí o no.</summary>
    public bool? Value { get; init; }

    /// <summary>Gets los valores admitidos.</summary>
    public IReadOnlyList<string>? Values { get; init; }

    internal bool IsEmpty
        => string.IsNullOrEmpty(Text) && From == null && To == null && Value == null && Values == null;

    internal bool Matches(object? value)
    {
        if (!string.IsNullOrEmpty(Text) && !MatchesText(value?.ToString()))
        {
            return false;
        }

        if (Value is { } expected && !(value is bool b && b == expected))
        {
            return false;
        }

        if (Values != null && !Values.Contains(value?.ToString() ?? string.Empty))
        {
            return false;
        }

        if (From == null && To == null)
        {
            return true;
        }

        if (value == null)
        {
            return false;
        }

        return (From == null || Compare(value, From, false) >= 0) && (To == null || Compare(value, To, true) <= 0);
    }

    internal string Describe(DataGrid grid)
    {
        static string Show(object o) => o is DateTime d ? d.ToShortDateString() : Convert.ToString(o, CultureInfo.CurrentCulture) ?? string.Empty;

        if (!string.IsNullOrEmpty(Text))
        {
            return Match switch
            {
                DataGridTextMatch.StartsWith => $"{grid.FilterStartsText} {Text}",
                DataGridTextMatch.Equals => $"{grid.FilterEqualsText} {Text}",
                _ => Text,
            };
        }

        if (Value is { } value)
        {
            return value ? grid.FilterYesText : grid.FilterNoText;
        }

        if (Values != null)
        {
            return Values.Count <= 3 ? string.Join(", ", Values) : $"{string.Join(", ", Values.Take(3))}…";
        }

        if (From != null && To != null)
        {
            return $"{Show(From)} – {Show(To)}";
        }

        return From != null ? $"{grid.FilterFromText} {Show(From)}" : $"{grid.FilterToText} {Show(To!)}";
    }

    // Compara el valor de la fila con un límite: números como decimal y fechas por día en el límite superior.
    private static int Compare(object value, IComparable limit, bool upper)
    {
        if (limit is DateTime date)
        {
            var moment = value switch
            {
                DateTime d => d,
                DateTimeOffset o => o.DateTime,
                DateOnly o => o.ToDateTime(TimeOnly.MinValue),
                _ => (DateTime?)null,
            };

            if (moment == null)
            {
                return upper ? 1 : -1;
            }

            return upper ? moment.Value.Date.CompareTo(date.Date) : moment.Value.CompareTo(date);
        }

        try
        {
            return Convert.ToDecimal(value, CultureInfo.CurrentCulture).CompareTo(Convert.ToDecimal(limit, CultureInfo.CurrentCulture));
        }
        catch (Exception ex)
            when (ex is FormatException or InvalidCastException or OverflowException)
        {
            return upper ? 1 : -1;
        }
    }

    private bool MatchesText(string? value)
    {
        if (value == null)
        {
            return false;
        }

        var compare = CultureInfo.CurrentCulture.CompareInfo;
        const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

        return Match switch
        {
            DataGridTextMatch.StartsWith => compare.IsPrefix(value, Text!, Options),
            DataGridTextMatch.Equals => compare.Compare(value, Text, Options) == 0,
            _ => compare.IndexOf(value, Text!, Options) >= 0,
        };
    }
}

/// <summary>Parámetro de <c>FilterChangedCommand</c>: los filtros que están puestos.</summary>
public sealed class DataGridFiltersEventArgs(IReadOnlyList<DataGridColumnFilter> filters) : EventArgs
{
    /// <summary>Gets los filtros puestos, uno por columna filtrada.</summary>
    public IReadOnlyList<DataGridColumnFilter> Filters { get; } = filters;
}

/// <summary>Filtro puesto en una columna.</summary>
/// <param name="PropertyName">Propiedad de la columna.</param>
/// <param name="BoxText">Texto de la caja del encabezado.</param>
/// <param name="Filter">Filtro de la ventana.</param>
public sealed record DataGridColumnFilter(string PropertyName, string? BoxText, DataGridFilter? Filter);

/// <summary>Parámetro de <c>SearchSubmitCommand</c>, al presionar Enter en el buscador.</summary>
/// <param name="text">Texto escrito.</param>
/// <param name="results">Filas que quedaron a la vista.</param>
public sealed class DataGridSearchEventArgs(string text, IReadOnlyList<object> results) : EventArgs
{
    /// <summary>Gets el texto escrito.</summary>
    public string Text { get; } = text;

    /// <summary>Gets las filas que quedaron a la vista.</summary>
    public IReadOnlyList<object> Results { get; } = results;
}
