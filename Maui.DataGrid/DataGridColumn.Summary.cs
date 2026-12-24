namespace Maui.DataGrid;

using System.Diagnostics;
using System.Globalization;
using Maui.DataGrid.Extensions;

/// <summary>
/// Total de la columna.
/// </summary>
public sealed partial class DataGridColumn
{
    private decimal _sumValue;
    private bool _hasSumError;
    private int _summaryRowCount;

    /// <summary>
    /// Operación del total cuando <see cref="ShowSum"/> está activo.
    /// </summary>
    public static readonly BindableProperty SummaryTypeProperty =
        BindableProperty.Create(nameof(SummaryType), typeof(SummaryType), typeof(DataGridColumn), SummaryType.Sum,
            propertyChanged: (b, _, _) => ((DataGridColumn)b).CalculateSum());

    /// <summary>
    /// Decimales del total de esta columna (0 a 10). Sin valor se usan los de la cuadrícula.
    /// </summary>
    public static readonly BindableProperty SummaryDecimalsProperty =
        BindableProperty.Create(nameof(SummaryDecimals), typeof(int?), typeof(DataGridColumn), null,
            validateValue: (_, v) => v is null or (int and >= 0 and <= 10),
            propertyChanged: (b, _, _) => ((DataGridColumn)b).RefreshSummaryLabel());

    /// <summary>
    /// Formato completo del total, por ejemplo "$ {0:N2}"; si se indica, manda sobre <see cref="SummaryDecimals"/>.
    /// Sin formato se usan los decimales configurados, y ninguno al contar.
    /// </summary>
    public static readonly BindableProperty SummaryFormatProperty =
        BindableProperty.Create(nameof(SummaryFormat), typeof(string), typeof(DataGridColumn), null,
            validateValue: (_, v) => IsValidFormat((string?)v, 0m),
            propertyChanged: (b, _, _) => ((DataGridColumn)b).RefreshSummaryLabel());

    /// <summary>
    /// Texto de la fila de totales en una columna sin total. <c>{0}</c> se cambia por la cantidad de filas.
    /// </summary>
    public static readonly BindableProperty SummaryTextProperty =
        BindableProperty.Create(nameof(SummaryText), typeof(string), typeof(DataGridColumn), null,
            validateValue: (_, v) => IsValidFormat((string?)v, 0),
            propertyChanged: (b, _, _) => ((DataGridColumn)b).CalculateSum());

    /// <summary>
    /// Resultado del total: la suma, el conteo o el promedio según <see cref="SummaryType"/>.
    /// Vale cero cuando <see cref="HasSumError"/> es verdadero.
    /// </summary>
    public decimal SumValue
    {
        get => _sumValue;
        set
        {
            if (_sumValue != value)
            {
                _sumValue = value;
                OnPropertyChanged();
                RefreshSummaryLabel();
            }
        }
    }

    /// <summary>
    /// Verdadero cuando el total no se pudo calcular; en pantalla se ve "—" y <see cref="SumValue"/> no es válido.
    /// </summary>
    public bool HasSumError => _hasSumError;

    public SummaryType SummaryType
    {
        get => (SummaryType)GetValue(SummaryTypeProperty);
        set => SetValue(SummaryTypeProperty, value);
    }

    public int? SummaryDecimals
    {
        get => (int?)GetValue(SummaryDecimalsProperty);
        set => SetValue(SummaryDecimalsProperty, value);
    }

    public string? SummaryFormat
    {
        get => (string?)GetValue(SummaryFormatProperty);
        set => SetValue(SummaryFormatProperty, value);
    }

    public string? SummaryText
    {
        get => (string?)GetValue(SummaryTextProperty);
        set => SetValue(SummaryTextProperty, value);
    }

    internal bool UsesSummaryRows => ShowSum || !string.IsNullOrEmpty(SummaryText);

    internal void CalculateSum() =>
        CalculateSummary(UsesSummaryRows ? DataGrid?.GetSummaryRows() : null);

    /// <summary>
    /// Calcula el total con las filas ya elegidas; <c>null</c> significa que no se pudieron elegir.
    /// </summary>
    internal void CalculateSummary(List<object>? rows)
    {
        var failed = false;
        var result = 0m;
        var count = 0;

        if (UsesSummaryRows && DataGrid?.ItemsSource != null)
        {
            if (rows == null)
            {
                failed = true;
            }
            else
            {
                count = rows.Count;

                if (ShowSum)
                {
                    failed = !TryAggregate(rows, out result);
                }
            }
        }

        // El error se fija antes de avisar del valor, para que quien reciba el aviso lo pueda consultar.
        var errorChanged = _hasSumError != failed;
        _hasSumError = failed;
        _summaryRowCount = count;
        SumValue = result;

        if (errorChanged)
        {
            OnPropertyChanged(nameof(HasSumError));
        }

        RefreshSummaryLabel();
    }

    internal void RefreshSummaryLabel()
    {
        if (SummaryLabel == null)
        {
            return;
        }

        var culture = CultureInfo.CurrentCulture;

        if (ShowSum)
        {
            var decimals = SummaryType == SummaryType.Count ? 0 : SummaryDecimals ?? DataGrid?.SummaryDecimals ?? 2;
            var format = SummaryFormat ?? $"{{0:N{decimals}}}";
            SummaryLabel.Text = _hasSumError ? "—" : string.Format(culture, format, SumValue);
        }
        else if (string.IsNullOrEmpty(SummaryText))
        {
            SummaryLabel.Text = string.Empty;
        }
        else
        {
            SummaryLabel.Text = _hasSumError && SummaryText.Contains('{', StringComparison.Ordinal)
                ? "—"
                : string.Format(culture, SummaryText, _summaryRowCount);
        }
    }

    private static bool IsValidFormat(string? format, object sample)
    {
        if (format == null)
        {
            return true;
        }

        try
        {
            _ = string.Format(CultureInfo.CurrentCulture, format, sample);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsNumericType(Type type) => Type.GetTypeCode(type) is
        TypeCode.Byte or TypeCode.SByte or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64 or
        TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or TypeCode.Decimal or TypeCode.Double or TypeCode.Single;

    // Es dinero: si algún valor no se puede leer, no se muestra un resultado parcial.
    private bool TryAggregate(List<object> rows, out decimal result)
    {
        result = 0;

        if (SummaryType == SummaryType.Count)
        {
            result = rows.Count;
            return true;
        }

        InitializeDataType();

        var type = DataType == null ? null : Nullable.GetUnderlyingType(DataType) ?? DataType;

        // Una columna que no es numérica sigue mostrando cero; una propiedad que no existe, no.
        if (type != null && !IsNumericType(type))
        {
            return true;
        }

        try
        {
            var sum = 0m;
            var values = 0;

            foreach (var item in rows)
            {
                if (!item.TryGetValueByPath(PropertyName, out var value))
                {
                    Trace.TraceError("La columna '{0}' no encuentra la propiedad '{1}'.", Title, PropertyName);
                    return false;
                }

                if (value != null)
                {
                    sum += Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                    values++;
                }
            }

            result = SummaryType == SummaryType.Average && values > 0 ? sum / values : sum;
            return true;
        }
#pragma warning disable CA1031 // Un getter de la app puede lanzar cualquier excepción
        catch (Exception ex)
        {
            Trace.TraceError("Error al calcular el total de la columna '{0}': {1}", Title, ex);
            return false;
        }
#pragma warning restore CA1031
    }
}
