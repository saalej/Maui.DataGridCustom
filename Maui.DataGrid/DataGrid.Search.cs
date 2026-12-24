namespace Maui.DataGrid;

using System.Globalization;
using System.Windows.Input;
using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <content>
/// Buscador, filtros activos y avisos de carga y vacío.
/// </content>
public partial class DataGrid
{
    /// <summary>Muestra el buscador encima de la tabla.</summary>
    public static readonly BindableProperty SearchBarVisibleProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(false, propertyChanged: (b, _, _) => ((DataGrid)b).UpdateFilterViews());

    /// <summary>Texto buscado. Cambiarlo desde el código filtra sin ejecutar comandos.</summary>
    public static readonly BindableProperty SearchTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(
            string.Empty,
            defaultBindingMode: BindingMode.TwoWay,
            propertyChanged: (b, _, _) => ((DataGrid)b).OnSearchChanged());

    /// <summary>Filtrar, ejecutar un comando o ambas cosas.</summary>
    public static readonly BindableProperty SearchModeProperty =
        BindablePropertyExtensions.Create<DataGrid, DataGridSearchMode>(
            DataGridSearchMode.Filter, propertyChanged: (b, _, _) => ((DataGrid)b).OnSearchChanged());

    /// <summary>Busca mientras se escribe, tras <see cref="SearchDelay"/>; si no, solo con Enter o el botón.</summary>
    public static readonly BindableProperty SearchOnTypingProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(true, propertyChanged: (b, _, _) => ((DataGrid)b).UpdateFilterViews());

    /// <summary>Pausa, en milisegundos, antes de buscar lo que se está escribiendo.</summary>
    public static readonly BindableProperty SearchDelayProperty =
        BindablePropertyExtensions.Create<DataGrid, int>(300);

    /// <summary>Texto de ayuda del buscador.</summary>
    public static readonly BindableProperty SearchPlaceholderProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Buscar…", propertyChanged: (b, _, _) => ((DataGrid)b).UpdateFilterViews());

    /// <summary>Texto del botón de buscar, visible cuando no se busca al escribir.</summary>
    public static readonly BindableProperty SearchButtonTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Buscar", propertyChanged: (b, _, _) => ((DataGrid)b).UpdateFilterViews());

    /// <summary>Se ejecuta con el texto buscado cuando <see cref="SearchMode"/> lo pide.</summary>
    public static readonly BindableProperty SearchCommandProperty =
        BindablePropertyExtensions.Create<DataGrid, ICommand>();

    /// <summary>Se ejecuta al presionar Enter. Recibe un <see cref="DataGridSearchEventArgs"/>.</summary>
    public static readonly BindableProperty SearchSubmitCommandProperty =
        BindablePropertyExtensions.Create<DataGrid, ICommand>();

    /// <summary>Cajas en el encabezado, o un botón que abre la ventana de filtro.</summary>
    public static readonly BindableProperty FilterModeProperty =
        BindablePropertyExtensions.Create<DataGrid, DataGridFilterMode>(
            DataGridFilterMode.Box,
            propertyChanged: (b, _, _) =>
            {
                var self = (DataGrid)b;
                self._headerRow.InitializeHeaderRow(true);
                self.UpdateRowHeights();
            });

    /// <summary>Si los filtros de columna se aplican aquí; en falso solo se avisa a la app.</summary>
    public static readonly BindableProperty FiltersApplyLocallyProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(true, propertyChanged: (b, _, _) => ((DataGrid)b).Refilter());

    /// <summary>Se ejecuta cuando cambian los filtros de columna. Recibe un <see cref="DataGridFiltersEventArgs"/>.</summary>
    public static readonly BindableProperty FilterChangedCommandProperty =
        BindablePropertyExtensions.Create<DataGrid, ICommand>();

    /// <summary>Muestra arriba los filtros de ventana puestos, para quitarlos.</summary>
    public static readonly BindableProperty ActiveFiltersVisibleProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(true, propertyChanged: (b, _, _) => ((DataGrid)b).UpdateFilterViews());

    /// <summary>Texto del botón que quita todos los filtros.</summary>
    public static readonly BindableProperty ClearFiltersTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Borrar todo");

    /// <summary>Cuántas filas quedan; {0} es las que se ven y {1} el total.</summary>
    public static readonly BindableProperty ResultCountTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("{0} de {1} filas");

    /// <summary>Muestra el aviso de carga sobre las filas.</summary>
    public static readonly BindableProperty IsLoadingProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(false, propertyChanged: (b, _, _) => ((DataGrid)b).UpdateStateView());

    /// <summary>Muestra avisos cuando no hay datos o nada coincide.</summary>
    public static readonly BindableProperty ShowStateMessagesProperty =
        BindablePropertyExtensions.Create<DataGrid, bool>(false, propertyChanged: (b, _, _) => ((DataGrid)b).UpdateStateView());

    /// <summary>Texto mientras carga.</summary>
    public static readonly BindableProperty LoadingTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Cargando…", propertyChanged: (b, _, _) => ((DataGrid)b).UpdateStateView());

    /// <summary>Texto cuando no hay datos. Si hay <see cref="NoDataView"/>, se usa esa.</summary>
    public static readonly BindableProperty EmptyTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("No hay datos", propertyChanged: (b, _, _) => ((DataGrid)b).UpdateStateView());

    /// <summary>Texto cuando el buscador o los filtros no dejan ninguna fila.</summary>
    public static readonly BindableProperty NoResultsTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>(
            "Ninguna fila coincide con la búsqueda", propertyChanged: (b, _, _) => ((DataGrid)b).UpdateStateView());

    /// <summary>Texto del botón que quita la búsqueda y los filtros.</summary>
    public static readonly BindableProperty ClearSearchTextProperty =
        BindablePropertyExtensions.Create<DataGrid, string>("Borrar búsqueda", propertyChanged: (b, _, _) => ((DataGrid)b).UpdateStateView());

    private Entry? _searchEntry;
    private Button? _searchButton;
    private Grid? _searchRow;
    private FlexLayout? _chips;
    private int _typingNumber;
    private int _filterNoticeNumber;
    private bool _syncingSearch;
    private bool _clearingFilters;

    /// <inheritdoc cref="SearchBarVisibleProperty"/>
    public bool SearchBarVisible
    {
        get => (bool)GetValue(SearchBarVisibleProperty);
        set => SetValue(SearchBarVisibleProperty, value);
    }

    /// <inheritdoc cref="SearchTextProperty"/>
    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    /// <inheritdoc cref="SearchModeProperty"/>
    public DataGridSearchMode SearchMode
    {
        get => (DataGridSearchMode)GetValue(SearchModeProperty);
        set => SetValue(SearchModeProperty, value);
    }

    /// <inheritdoc cref="SearchOnTypingProperty"/>
    public bool SearchOnTyping
    {
        get => (bool)GetValue(SearchOnTypingProperty);
        set => SetValue(SearchOnTypingProperty, value);
    }

    /// <inheritdoc cref="SearchDelayProperty"/>
    public int SearchDelay
    {
        get => (int)GetValue(SearchDelayProperty);
        set => SetValue(SearchDelayProperty, value);
    }

    /// <inheritdoc cref="SearchPlaceholderProperty"/>
    public string SearchPlaceholder
    {
        get => (string)GetValue(SearchPlaceholderProperty);
        set => SetValue(SearchPlaceholderProperty, value);
    }

    /// <inheritdoc cref="SearchButtonTextProperty"/>
    public string SearchButtonText
    {
        get => (string)GetValue(SearchButtonTextProperty);
        set => SetValue(SearchButtonTextProperty, value);
    }

    /// <inheritdoc cref="SearchCommandProperty"/>
    public ICommand? SearchCommand
    {
        get => (ICommand?)GetValue(SearchCommandProperty);
        set => SetValue(SearchCommandProperty, value);
    }

    /// <inheritdoc cref="SearchSubmitCommandProperty"/>
    public ICommand? SearchSubmitCommand
    {
        get => (ICommand?)GetValue(SearchSubmitCommandProperty);
        set => SetValue(SearchSubmitCommandProperty, value);
    }

    /// <inheritdoc cref="FilterModeProperty"/>
    public DataGridFilterMode FilterMode
    {
        get => (DataGridFilterMode)GetValue(FilterModeProperty);
        set => SetValue(FilterModeProperty, value);
    }

    /// <inheritdoc cref="FiltersApplyLocallyProperty"/>
    public bool FiltersApplyLocally
    {
        get => (bool)GetValue(FiltersApplyLocallyProperty);
        set => SetValue(FiltersApplyLocallyProperty, value);
    }

    /// <inheritdoc cref="FilterChangedCommandProperty"/>
    public ICommand? FilterChangedCommand
    {
        get => (ICommand?)GetValue(FilterChangedCommandProperty);
        set => SetValue(FilterChangedCommandProperty, value);
    }

    /// <inheritdoc cref="ActiveFiltersVisibleProperty"/>
    public bool ActiveFiltersVisible
    {
        get => (bool)GetValue(ActiveFiltersVisibleProperty);
        set => SetValue(ActiveFiltersVisibleProperty, value);
    }

    /// <inheritdoc cref="ClearFiltersTextProperty"/>
    public string ClearFiltersText
    {
        get => (string)GetValue(ClearFiltersTextProperty);
        set => SetValue(ClearFiltersTextProperty, value);
    }

    /// <inheritdoc cref="ResultCountTextProperty"/>
    public string ResultCountText
    {
        get => (string)GetValue(ResultCountTextProperty);
        set => SetValue(ResultCountTextProperty, value);
    }

    /// <inheritdoc cref="IsLoadingProperty"/>
    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <inheritdoc cref="ShowStateMessagesProperty"/>
    public bool ShowStateMessages
    {
        get => (bool)GetValue(ShowStateMessagesProperty);
        set => SetValue(ShowStateMessagesProperty, value);
    }

    /// <inheritdoc cref="LoadingTextProperty"/>
    public string LoadingText
    {
        get => (string)GetValue(LoadingTextProperty);
        set => SetValue(LoadingTextProperty, value);
    }

    /// <inheritdoc cref="EmptyTextProperty"/>
    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    /// <inheritdoc cref="NoResultsTextProperty"/>
    public string NoResultsText
    {
        get => (string)GetValue(NoResultsTextProperty);
        set => SetValue(NoResultsTextProperty, value);
    }

    /// <inheritdoc cref="ClearSearchTextProperty"/>
    public string ClearSearchText
    {
        get => (string)GetValue(ClearSearchTextProperty);
        set => SetValue(ClearSearchTextProperty, value);
    }

    /// <summary>Gets cuántas filas pasan el buscador y los filtros, de todas las páginas.</summary>
    public int FilteredCount => _filteredItems.Count;

    /// <summary>Quita el texto del buscador, las cajas de filtro y los filtros de ventana.</summary>
    public void ClearFilters()
    {
        _clearingFilters = true;

        try
        {
            _typingNumber++;

            foreach (var column in Columns)
            {
                column.FilterText = string.Empty;
                column.Filter = null;
            }

            SearchText = string.Empty;
            SetEntryText(string.Empty);
        }
        finally
        {
            _clearingFilters = false;
        }

        OnFiltersChanged(false);
    }

    internal void OnSearchChanged()
    {
        SetEntryText(SearchText);

        if (!_clearingFilters)
        {
            Refilter();
        }
    }

    // Cambió una caja de filtro (escribiendo) o un filtro de ventana.
    internal void OnFiltersChanged(bool typing)
    {
        if (_clearingFilters)
        {
            return;
        }

        Refilter();
        NotifyFilters(typing);
    }

    private static bool Contains(string? text, string search)
        => text != null
            && CultureInfo.CurrentCulture.CompareInfo.IndexOf(text, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    // Se busca en el valor y en lo que se ve en la celda, sin distinguir mayúsculas ni acentos.
    private static bool MatchesSearch(object item, DataGridColumn column, string search)
    {
        try
        {
            var value = item.GetValueByPath(column.PropertyName);

            if (value == null)
            {
                return false;
            }

            return Contains(value.ToString(), search)
                || Contains(column.GetDisplayedDateText(value), search)
                || (!string.IsNullOrEmpty(column.StringFormat)
                    && Contains(string.Format(CultureInfo.CurrentCulture, column.StringFormat, value), search));
        }
#pragma warning disable CA1031 // Una propiedad o formato que falla no debe tirar la búsqueda.
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Error al buscar en la columna '{0}': {1}", column.PropertyName, ex);
            return false;
        }
#pragma warning restore CA1031
    }

    private IList<object> GetFilteredItems(IList<object> originalItems)
    {
        var filteredItems = originalItems.AsEnumerable();
        var hasFilter = false;

        if (FilteringEnabled && FiltersApplyLocally)
        {
            foreach (var column in Columns)
            {
                if (!column.FilteringEnabled)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(column.FilterText))
                {
                    hasFilter = true;
                    filteredItems = filteredItems.Where(item => FilterItem(item, column));
                }

                if (column.Filter is { IsEmpty: false } filter && !string.IsNullOrEmpty(column.PropertyName))
                {
                    hasFilter = true;
                    filteredItems = filteredItems.Where(item => item.TryGetValueByPath(column.PropertyName, out var value) && filter.Matches(value));
                }
            }
        }

        var search = SearchText?.Trim();

        if (!string.IsNullOrEmpty(search) && SearchMode != DataGridSearchMode.Command)
        {
            var columns = Columns.Where(c => c.IsVisible && c.SearchEnabled && !string.IsNullOrEmpty(c.PropertyName)
                && c is not DataGridCheckBoxColumn).ToList();

            hasFilter = true;
            filteredItems = filteredItems.Where(item => columns.Any(c => MatchesSearch(item, c, search)));
        }

        return hasFilter ? [.. filteredItems] : originalItems;
    }

    private void Refilter()
    {
        if (_headerRow == null || Columns == null)
        {
            return;
        }

        PageNumber = 1;
        SortFilterAndPaginate();
    }

    // Al escribir en una caja se espera una pausa, para no consultar la base con cada letra.
    private async void NotifyFilters(bool typing)
    {
        var number = ++_filterNoticeNumber;

        if (typing)
        {
            await Task.Delay(Math.Max(0, SearchDelay)).ConfigureAwait(true);
        }

        if (number != _filterNoticeNumber || FilterChangedCommand is not { } command)
        {
            return;
        }

        var filters = Columns
            .Where(c => !string.IsNullOrEmpty(c.FilterText) || c.Filter is { IsEmpty: false })
            .Select(c => new DataGridColumnFilter(c.PropertyName, c.FilterText, c.Filter))
            .ToList();

        command.Execute(new DataGridFiltersEventArgs(filters));
    }

    private void SetEntryText(string? text)
    {
        if (_searchEntry == null || _searchEntry.Text == text || (string.IsNullOrEmpty(_searchEntry.Text) && string.IsNullOrEmpty(text)))
        {
            return;
        }

        // Solo espacios de diferencia: no se le quita a quien escribe el que acaba de poner.
        if (_searchEntry.Text?.Trim() == text?.Trim())
        {
            return;
        }

        _syncingSearch = true;
        _searchEntry.Text = text;
        _syncingSearch = false;
    }

    private async void OnSearchTyped()
    {
        if (_syncingSearch || !SearchOnTyping)
        {
            return;
        }

        var number = ++_typingNumber;
        await Task.Delay(Math.Max(0, SearchDelay)).ConfigureAwait(true);

        if (number == _typingNumber)
        {
            ApplySearch();
        }
    }

    // Búsqueda hecha por quien usa la app: aplica el texto y ejecuta el comando si toca.
    private void ApplySearch()
    {
        _typingNumber++;

        var text = _searchEntry?.Text ?? string.Empty;
        var changed = text != SearchText;

        SearchText = text;

        if (SearchMode != DataGridSearchMode.Filter && (changed || !SearchOnTyping) && SearchCommand?.CanExecute(text) == true)
        {
            SearchCommand.Execute(text);
        }
    }

    // Enter: también lo envían los lectores de código de barras.
    private void SubmitSearch()
    {
        var pending = (_searchEntry?.Text ?? string.Empty) != SearchText;

        ApplySearch();

        var text = SearchText;

        // Si ya se había ejecutado al escribir, Enter lo vuelve a pedir: es un pedido explícito.
        if (!pending && SearchOnTyping && SearchMode != DataGridSearchMode.Filter && SearchCommand?.CanExecute(text) == true)
        {
            SearchCommand.Execute(text);
        }

        var args = new DataGridSearchEventArgs(text, [.. _filteredItems]);

        if (SearchSubmitCommand?.CanExecute(args) == true)
        {
            SearchSubmitCommand.Execute(args);
        }
    }

    private Button ToolButton(string caption, Action onClick)
    {
        var button = new Button
        {
            Style = new Style(typeof(Button)),
            Text = caption,
            TextColor = Color.FromArgb("#0B4F8A"),
            BackgroundColor = Color.FromArgb("#E8EEF7"),
            BorderWidth = 0,
            CornerRadius = 6,
            Padding = new Thickness(12, 6),
            MinimumHeightRequest = 36,
        };
        button.Clicked += (_, _) => onClick();
        return button;
    }

    private void BuildSearchRow()
    {
        _searchEntry = new Entry
        {
            TextColor = Color.FromArgb("#17202E"),
            PlaceholderColor = Color.FromArgb("#5F6B7A"),
            BackgroundColor = Colors.White,
            ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
            Text = SearchText,
        };
        _searchEntry.TextChanged += (_, _) => OnSearchTyped();
        _searchEntry.Completed += (_, _) => SubmitSearch();

        _searchButton = ToolButton(SearchButtonText, ApplySearch);

        _searchRow = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 8 };
        _searchRow.Add(_searchEntry);
        _searchRow.Add(_searchButton, 1);
        _topArea.Children.Insert(0, _searchRow);
    }

    // Se llama con cada reconstrucción: buscador, filtros puestos y avisos.
    private void UpdateFilterViews()
    {
        if (_topArea == null || Columns == null)
        {
            return;
        }

        if (SearchBarVisible)
        {
            if (_searchRow == null)
            {
                BuildSearchRow();
            }

            _searchEntry!.Placeholder = SearchPlaceholder;
            _searchEntry.FontSize = FontSize;
            _searchButton!.Text = SearchButtonText;
            _searchButton.IsVisible = !SearchOnTyping;
        }

        if (_searchRow != null)
        {
            _searchRow.IsVisible = SearchBarVisible;
        }

        var active = ActiveFiltersVisible && FilteringEnabled
            ? Columns.Where(c => c.FilteringEnabled && c.Filter is { IsEmpty: false }).ToList()
            : [];

        if (active.Count > 0 && _chips == null)
        {
            _chips = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center };
            _topArea.Children.Add(_chips);
        }

        if (_chips != null)
        {
            _chips.Children.Clear();
            _chips.IsVisible = active.Count > 0;

            foreach (var column in active)
            {
                var chip = ToolButton($"{column.Title}: {column.Filter!.Describe(this)}  ✕", () => column.Filter = null);
                chip.Margin = new Thickness(0, 0, 8, 0);
                _chips.Children.Add(chip);
            }

            if (active.Count > 0)
            {
                _chips.Children.Add(ToolButton(ClearFiltersText, ClearFilters));

                // Con filtros en la base de datos, el total de filas cargadas no dice nada.
                if (FiltersApplyLocally)
                {
                    _chips.Children.Add(new Label
                    {
                        Text = string.Format(CultureInfo.CurrentCulture, ResultCountText, _filteredItems.Count, _sourceItems.Count),
                        TextColor = Color.FromArgb("#17202E"),
                        Margin = new Thickness(12, 0),
                        VerticalOptions = LayoutOptions.Center,
                    });
                }
            }
        }

        _topArea.IsVisible = SearchBarVisible || active.Count > 0;

        foreach (var column in Columns)
        {
            UpdateFilterButton(column);
        }

        UpdateStateView();
    }

    private void UpdateStateView()
    {
        if (_stateView == null)
        {
            return;
        }

        var ink = Color.FromArgb("#17202E");
        var content = new VerticalStackLayout { Spacing = 12, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center, Padding = 16 };

        void Message(string text) => content.Children.Add(new Label { Text = text, TextColor = ink, HorizontalTextAlignment = TextAlignment.Center });

        if (IsLoading)
        {
            content.Children.Add(new ActivityIndicator { IsRunning = true, Color = RefreshColor });
            Message(LoadingText);
        }
        else if (ShowStateMessages && _sourceItems.Count == 0 && NoDataView == null)
        {
            Message(EmptyText);
        }
        else if (ShowStateMessages && _sourceItems.Count > 0 && _filteredItems.Count == 0)
        {
            Message(NoResultsText);
            var clear = ToolButton(ClearSearchText, ClearFilters);
            clear.HorizontalOptions = LayoutOptions.Center;
            content.Children.Add(clear);
        }

        _stateView.Children.Clear();
        _stateView.IsVisible = content.Children.Count > 0;

        if (_stateView.IsVisible)
        {
            _stateView.Children.Add(content);
        }
    }
}
