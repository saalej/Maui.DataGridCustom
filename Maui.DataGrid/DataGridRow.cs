namespace Maui.DataGrid;

using System.Diagnostics.CodeAnalysis;
using Maui.DataGrid.Converters;
using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

[SuppressMessage("Microsoft.Performance", "CA1812:AvoidUninstantiatedInternalClasses", Justification = "Instantiated via XAML")]
internal sealed class DataGridRow : Grid
{
    #region Bindable Properties

    public static readonly BindableProperty DataGridProperty =
        BindablePropertyExtensions.Create<DataGridRow, DataGrid>(
            null,
            BindingMode.OneTime,
            propertyChanged: (b, o, _) =>
            {
                if (b is not DataGridRow dataGridRow)
                {
                    return;
                }

                if (o is DataGrid oldDataGrid)
                {
                    foreach (var column in oldDataGrid.Columns)
                    {
                        column.VisibilityChanged -= dataGridRow.OnVisibilityChanged;
                    }
                }

                foreach (var column in dataGridRow.DataGrid.Columns)
                {
                    column.VisibilityChanged -= dataGridRow.OnVisibilityChanged;
                    column.VisibilityChanged += dataGridRow.OnVisibilityChanged;
                }
            });

    public static readonly BindableProperty RowToEditProperty =
        BindablePropertyExtensions.Create<DataGridRow, object>(
            null,
            BindingMode.OneWay,
            propertyChanged: (b, o, n) =>
            {
                if (b is not DataGridRow row)
                {
                    return;
                }

                if (o == row.BindingContext || n == row.BindingContext)
                {
                    row.InitializeRow();
                }
            });

    /// <summary>
    /// Gets or sets the background color of the cells within this DataGridRow.
    /// </summary>
    public static readonly BindableProperty CellBackgroundColorProperty =
        BindablePropertyExtensions.Create<DataGridRow, Color>(
            defaultValue: Colors.White,
            propertyChanged: (b, _, n) =>
            {
                if (b is not DataGridRow self)
                {
                    return;
                }

                foreach (var child in self.Children)
                {
                    if (child is DataGridCell cell)
                    {
                        cell.UpdateCellBackgroundColor(n);
                    }
                }

                if (self._detail != null)
                {
                    ((ContentView)self._detail.Content!).BackgroundColor = n;
                }
            });

    /// <summary>
    /// Gets or sets the text color of the cells within this DataGridRow.
    /// </summary>
    public static readonly BindableProperty CellTextColorProperty =
        BindablePropertyExtensions.Create<DataGridRow, Color>(
            defaultValue: Colors.White,
            propertyChanged: (b, _, n) =>
            {
                if (b is not DataGridRow self)
                {
                    return;
                }

                foreach (var child in self.Children)
                {
                    if (child is DataGridCell cell)
                    {
                        cell.UpdateCellTextColor(self.TextColorFor(cell.Column), self.IsShownSelected);
                    }
                }
            });

    #endregion Bindable Properties

    #region Fields

    private bool _wasSelected;
    private ContentView? _detail;
    private TapGestureRecognizer? _tapGestureRecognizer;

    #endregion Fields

    #region Properties

    public DataGrid DataGrid
    {
        get => (DataGrid)GetValue(DataGridProperty);
        set => SetValue(DataGridProperty, value);
    }

    public object RowToEdit
    {
        get => GetValue(RowToEditProperty);
        set => SetValue(RowToEditProperty, value);
    }

    public Color CellBackgroundColor
    {
        get => (Color)GetValue(CellBackgroundColorProperty);
        set => SetValue(CellBackgroundColorProperty, value);
    }

    public Color CellTextColor
    {
        get => (Color)GetValue(CellTextColorProperty);
        set => SetValue(CellTextColorProperty, value);
    }

    /// <summary>
    /// Gets a value indicating whether this row is the one being edited. A row which the
    /// CollectionView has recycled out of view has no item, and an absent item is never the item
    /// being edited, even when nothing is being edited at all.
    /// </summary>
    private bool IsEditing => BindingContext != null && RowToEdit == BindingContext;

    private bool IsShownSelected => DataGrid.SelectionMode != SelectionMode.None && _wasSelected;

    #endregion Properties

    #region Methods

    /// <summary>
    /// Finds this row's cell for a column, which is not simply the child at the column's index because
    /// invisible columns have no cell.
    /// </summary>
    /// <param name="column">The column to find a cell for.</param>
    /// <returns>The cell, or null when the column has none in this row.</returns>
    internal DataGridCell? GetCellForColumn(DataGridColumn column)
    {
        foreach (var child in Children)
        {
            if (child is DataGridCell cell && cell.Column == column)
            {
                return cell;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        InitializeRow();
    }

    /// <inheritdoc/>
    protected override void InvalidateMeasureOverride()
    {
        base.InvalidateMeasureOverride();

        // Cell content whose size changed may no longer fit the width its Auto column was pinned to.
        DataGrid?.ColumnWidths.InvalidateAutoWidths();
    }

    /// <inheritdoc/>
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        // A row fills the items host, so its width is the width the header has to match. Anything the
        // platform takes out of it for a scrollbar shows up here and nowhere else.
        DataGrid?.ColumnWidths.OnRowWidthChanged(width);
    }

    /// <inheritdoc/>
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        DataGrid?.AttachRowWheel(this);
    }

    /// <inheritdoc/>
    protected override void OnParentSet()
    {
        base.OnParentSet();

        // Always unsubscribe first to prevent duplicate handlers
        DataGrid.ItemSelected -= DataGrid_ItemSelected;
        DataGrid.Columns.CollectionChanged -= OnColumnsChanged;
        DataGrid.RowsBackgroundColorPaletteChanged -= OnRowsBackgroundColorPaletteChanged;
        DataGrid.RowsTextColorPaletteChanged -= OnRowsTextColorPaletteChanged;
        DataGrid.RowTappedCommandModeChanged -= OnRowTappedCommandModeChanged;
        DataGrid.CellFormatChanged -= OnCellFormatChanged;
        DataGrid.InternalItemsChanged -= OnInternalItemsChanged;

        foreach (var column in DataGrid.Columns)
        {
            column.VisibilityChanged -= OnVisibilityChanged;
        }

        if (Parent == null)
        {
            // The CollectionView has let this row go, so it is no longer a row an Auto column has to fit.
            DataGrid.ColumnWidths.RemoveRow(this);
        }
        else
        {
            DataGrid.ColumnWidths.AddRow(this);

            DataGrid.ItemSelected += DataGrid_ItemSelected;
            DataGrid.Columns.CollectionChanged += OnColumnsChanged;
            DataGrid.RowsBackgroundColorPaletteChanged += OnRowsBackgroundColorPaletteChanged;
            DataGrid.RowsTextColorPaletteChanged += OnRowsTextColorPaletteChanged;
            DataGrid.RowTappedCommandModeChanged += OnRowTappedCommandModeChanged;
            DataGrid.CellFormatChanged += OnCellFormatChanged;
            DataGrid.InternalItemsChanged += OnInternalItemsChanged;

            foreach (var column in DataGrid.Columns)
            {
                column.VisibilityChanged += OnVisibilityChanged;
            }

#if NET9_0_OR_GREATER
            SetBinding(BackgroundColorProperty, BindingBase.Create<DataGrid, Color>(static x => x.BorderBackingColor, mode: BindingMode.OneWay, source: DataGrid));
#else
            SetBinding(BackgroundColorProperty, new Binding(nameof(DataGrid.BorderBackingColor), BindingMode.OneWay, source: DataGrid));
#endif
        }

        UpdateRowTapGesture();
    }

    private static Color InverseColor(Color color)
    {
        var brightness = (0.299 * color.Red) + (0.587 * color.Green) + (0.114 * color.Blue);
        return brightness < 0.5 ? Colors.White : Colors.Black;
    }

    /// <summary>
    /// Brings this row in line with the current columns and binding context, reusing the cells it
    /// already has. The CollectionView recycles rows by swapping their binding context, so cells are
    /// only created or replaced when a column, its visibility, or the editing state actually changed.
    /// Cell content follows the row's binding context through its bindings, so reused cells display
    /// the recycled row's item without being rebuilt.
    /// </summary>
    private void InitializeRow()
    {
        ApplyRowHeight();

        UpdateSelectedState();

        UpdateColors();

        var columns = DataGrid.Columns;

        // Las columnas fijas cambian el ZIndex y, con él, el orden de los controles nativos. Hay que
        // devolverlo antes de reemplazar o quitar celdas, o MAUI deja en pantalla la que ya no está.
        foreach (var child in Children)
        {
            if (child is View { ZIndex: not 0 } view)
            {
                view.ZIndex = 0;
            }
        }

        // El botón de detalle no es una celda: se quita y se vuelve a poner al final.
        if (_detail != null)
        {
            _ = Children.Remove(_detail);
        }

        if (columns == null || columns.Count == 0)
        {
            ColumnDefinitions.Clear();
            Children.Clear();
            return;
        }

        var isEditing = IsEditing;

        var columnCount = columns.Count;

        // Invisible columns still occupy a column definition, but they have no cell,
        // so the cell index trails the column index.
        var cellIndex = 0;

        for (var i = 0; i < columnCount; i++)
        {
            var col = columns[i];

            if (col.ColumnDefinition == null)
            {
                continue;
            }

            // Add or update columns as needed
            ColumnDefinitions.AddOrUpdate(col.ColumnDefinition, i);

            if (!col.IsShown)
            {
                continue;
            }

            if (Children.TryGetItem(cellIndex, out var existingChild))
            {
                if (existingChild is not DataGridCell existingCell)
                {
                    throw new InvalidDataException($"{nameof(DataGridRow)} should only contain {nameof(DataGridCell)}s");
                }

                if (CanReuseCell(existingCell, col, isEditing))
                {
                    // The cell is reusable as is, but a hidden or removed column may have shifted it.
                    SetColumn((BindableObject)existingCell, i);
                }
                else
                {
                    Children[cellIndex] = GenerateCellForColumn(col, i);
                }
            }
            else
            {
                var newCell = GenerateCellForColumn(col, i);
                Children.Add(newCell);
            }

            cellIndex++;
        }

        // Remove cells belonging to columns which are gone or no longer visible
        while (Children.Count > cellIndex)
        {
            Children.RemoveAt(Children.Count - 1);
        }

        // Remove extra columns, if any
        ColumnDefinitions.RemoveAfter(columnCount);

        if (DataGrid.HasDetailColumn)
        {
            AddDetailButton(columnCount);
        }

        DataGrid.ScheduleFrozen();

        // This row's cells now hold different content, which an Auto column may have to grow to fit.
        DataGrid.ColumnWidths.InvalidateAutoWidths();
    }

    private void AddDetailButton(int index)
    {
        if (_detail == null)
        {
            var button = new Button
            {
                Text = "›",
                FontSize = 20,
                BackgroundColor = Colors.White,
                TextColor = Color.FromArgb("#0B4F8A"),
                Padding = 0,
                WidthRequest = 40,
                HeightRequest = 32,
                MinimumHeightRequest = 0,
                MinimumWidthRequest = 0,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
            };

            // La fila se reutiliza: se lee el objeto actual al tocar.
            button.Clicked += (_, _) =>
            {
                if (BindingContext != null)
                {
                    DataGrid.ShowDetail(BindingContext);
                }
            };

            _detail = DataGrid.CreateDetailCell(new ContentView { Content = button });
        }

        var inner = (ContentView)_detail.Content!;
        var content = (Button)inner.Content!;
        ToolTipProperties.SetText(content, DataGrid.DetailButtonText);
        SemanticProperties.SetDescription(content, DataGrid.DetailButtonText);
        inner.BackgroundColor = CellBackgroundColor;

        ColumnDefinitions.Add(DataGrid.DetailColumnDefinition);
        SetColumn((BindableObject)_detail, index);
        Children.Add(_detail);
    }

    private void ApplyRowHeight()
    {
        if (DataGrid.RowSizing == RowSizing.Fixed)
        {
            HeightRequest = DataGrid.EffectiveRowHeight;
            MinimumHeightRequest = -1;
            MaximumHeightRequest = double.PositiveInfinity;
            return;
        }

        HeightRequest = -1;
        MinimumHeightRequest = DataGrid.EffectiveMinRowHeight;
        MaximumHeightRequest = DataGrid.MaxRowHeight > 0
            ? Math.Max(DataGrid.MaxRowHeight, DataGrid.EffectiveMinRowHeight)
            : double.PositiveInfinity;
    }

    /// <summary>
    /// Determines whether an existing cell can be kept as is. A cell survives its row being recycled
    /// onto another item, unless it belongs to a different column, is in the wrong editing state, or a
    /// <see cref="DataTemplateSelector"/> now picks a different template for the row's item.
    /// </summary>
    private bool CanReuseCell(DataGridCell cell, DataGridColumn col, bool isEditing)
    {
        if (cell.Column != col || cell.IsEditing != isEditing)
        {
            return false;
        }

        // El comando por celda pudo asignarse o quitarse después de crear la celda.
        if (col is not (DataGridActionsColumn or DataGridCheckBoxColumn) && !isEditing && (col.CellTappedCommand != null) != (cell.GestureRecognizers.Count > 0))
        {
            return false;
        }

        return cell.ContentTemplate == ResolveCellTemplate(col, isEditing);
    }

    /// <summary>
    /// Determines the template a cell's content is created from, resolving a
    /// <see cref="DataTemplateSelector"/> against this row's item. Calling <c>CreateContent()</c> on a
    /// selector silently yields an empty <see cref="Label"/> instead of the selected template.
    /// </summary>
    private DataTemplate? ResolveCellTemplate(DataGridColumn col, bool isEditing)
    {
        var template = isEditing ? col.EditCellTemplate : col.CellTemplate;

        return template is DataTemplateSelector selector
            ? selector.SelectTemplate(BindingContext, this)
            : template;
    }

    private DataGridCell GenerateCellForColumn(DataGridColumn col, int columnIndex)
    {
        var dataGridCell = CreateCell(col);

        dataGridCell.UpdateBindings(DataGrid);

        SetColumn((BindableObject)dataGridCell, columnIndex);

        return dataGridCell;
    }

    private DataGridCell CreateCell(DataGridColumn col)
    {
        var isEditing = IsEditing;

        var contentTemplate = ResolveCellTemplate(col, isEditing);

        View cellContent;

        if (col is DataGridActionsColumn actionsColumn)
        {
            // Los botones son los mismos al editar la fila.
            var actions = new RowActionsView(DataGrid, actionsColumn);
            actions.SetRowColor(TextColorFor(col), IsShownSelected);
            cellContent = actions;
        }
        else if (col is DataGridCheckBoxColumn checkColumn)
        {
            cellContent = new CheckCellView(DataGrid, checkColumn);
        }
        else
        {
            cellContent = isEditing
                ? CreateEditCell(col, contentTemplate)
                : CreateViewCell(col, contentTemplate);
        }

        var celda = new DataGridCell(cellContent, CellBackgroundColor, col, isEditing, contentTemplate);

        if (celda.Content is ContentView container)
        {
            container.Padding = col.EffectivePadding;

            if (contentTemplate != null && col is not (DataGridActionsColumn or DataGridCheckBoxColumn) && !isEditing)
            {
                DataGridCell.SetTemplateTextColor(container, TextColorFor(col));
            }
        }

        if (!isEditing && col is not (DataGridActionsColumn or DataGridCheckBoxColumn) && col.CellTappedCommand != null)
        {
            var tapGestureRecognizer = new TapGestureRecognizer();

            // La celda se reutiliza: se lee la fila actual al tocar, no la que tenía al crearse.
            tapGestureRecognizer.Tapped += (sender, e) =>
            {
                if (col.CellTappedCommand.CanExecute(BindingContext))
                {
                    col.CellTappedCommand.Execute(BindingContext);
                }
            };
            celda.GestureRecognizers.Add(tapGestureRecognizer);
        }

        return celda;
    }

    private View CreateViewCell(DataGridColumn col, DataTemplate? cellTemplate)
    {
        View cell;

        if (cellTemplate != null)
        {
            cell = (View)cellTemplate.CreateContent();

            if (cell is CheckBox templateBox)
            {
                CheckBoxes.Align(templateBox, col);
            }

            SetBinding(col, cell, BindingContextProperty, col.StringFormat, BindingMode.OneWay);
        }
        else
        {
            var label = new Label
            {
                TextColor = TextColorFor(col),
                VerticalTextAlignment = col.VerticalTextAlignment,
                HorizontalTextAlignment = col.HorizontalTextAlignment,
                LineBreakMode = col.EffectiveLineBreakMode,
                MaxLines = col.EffectiveMaxLines > 0 ? col.EffectiveMaxLines : -1,
                FontSize = FontSizeFor(col),
                FontFamily = col.FontFamily ?? DataGrid.FontFamily,
            };

            SetBinding(col, label, Label.TextProperty, col.GetDisplayFormat(col.DataType), BindingMode.OneWay);

            var showMore = DataGrid.ShowMoreEnabled && col.ShowMoreEnabled;

            if (showMore || col.ShowCopyButton)
            {
                var textCell = new TextCellView(DataGrid, col, label, showMore);
                textCell.SetColor(TextColorFor(col), IsShownSelected);
                cell = textCell;
            }
            else
            {
                cell = label;
            }
        }

        return cell;
    }

    private View CreateEditCell(DataGridColumn col, DataTemplate? editCellTemplate)
    {
        if (editCellTemplate == null)
        {
            return CreateDefaultEditCell(col);
        }

        var cell = (View)editCellTemplate.CreateContent();

        SetBinding(col, cell, BindingContextProperty);

        return cell;
    }

    private View CreateDefaultEditCell(DataGridColumn col)
    {
        var typeCode = Type.GetTypeCode(col.DataType);

        return typeCode switch
        {
            TypeCode.String => GenerateTextEditCell(col),
            TypeCode.Boolean => GenerateBooleanEditCell(col),
            TypeCode.Decimal => GenerateNumericEditCell(col, v => decimal.TryParse(v.TrimEnd(',', '.'), out _)),
            TypeCode.Double => GenerateNumericEditCell(col, v => double.TryParse(v.TrimEnd(',', '.'), out _)),
            TypeCode.Int16 => GenerateNumericEditCell(col, v => short.TryParse(v, out _)),
            TypeCode.Int32 => GenerateNumericEditCell(col, v => int.TryParse(v, out _)),
            TypeCode.Int64 => GenerateNumericEditCell(col, v => long.TryParse(v, out _)),
            TypeCode.SByte => GenerateNumericEditCell(col, v => sbyte.TryParse(v, out _)),
            TypeCode.Single => GenerateNumericEditCell(col, v => float.TryParse(v.TrimEnd(',', '.'), out _)),
            TypeCode.UInt16 => GenerateNumericEditCell(col, v => ushort.TryParse(v, out _)),
            TypeCode.UInt32 => GenerateNumericEditCell(col, v => uint.TryParse(v, out _)),
            TypeCode.UInt64 => GenerateNumericEditCell(col, v => ulong.TryParse(v, out _)),
            TypeCode.DateTime => GenerateDateTimeEditCell(col),
            _ => new TemplatedView(),
        };
    }

    private Entry GenerateTextEditCell(DataGridColumn col)
    {
        var entry = new Entry
        {
            TextColor = TextColorFor(col),
            BackgroundColor = CellBackgroundColor,
            VerticalTextAlignment = col.VerticalTextAlignment,
            HorizontalTextAlignment = col.HorizontalTextAlignment,
            FontSize = FontSizeFor(col),
            FontFamily = col.FontFamily ?? DataGrid.FontFamily,
        };

        // Sin formato: lo que se ve al editar es lo que se guarda.
        SetBinding(col, entry, Entry.TextProperty, null);

        return entry;
    }

    private CheckBox GenerateBooleanEditCell(DataGridColumn col)
    {
        var checkBox = new CheckBox
        {
            Color = DataGrid.CheckBoxColor,
            BackgroundColor = CellBackgroundColor,
        };

        CheckBoxes.Align(checkBox, col);

        SetBinding(col, checkBox, CheckBox.IsCheckedProperty, null);

        return checkBox;
    }

    private Entry GenerateNumericEditCell(DataGridColumn col, Func<string, bool> numericParser)
    {
        var entry = new Entry
        {
            TextColor = TextColorFor(col),
            BackgroundColor = CellBackgroundColor,
            VerticalTextAlignment = col.VerticalTextAlignment,
            HorizontalTextAlignment = col.HorizontalTextAlignment,
            FontSize = FontSizeFor(col),
            FontFamily = col.FontFamily ?? DataGrid.FontFamily,
            Keyboard = Keyboard.Numeric,
        };

        entry.TextChanged += (s, e) =>
        {
            if (!string.IsNullOrEmpty(e.NewTextValue) && !numericParser(e.NewTextValue))
            {
                ((Entry)s!).Text = e.OldTextValue;
            }
        };

        BindNumber(col, entry);

        return entry;
    }

    private DatePicker GenerateDateTimeEditCell(DataGridColumn col)
    {
        var datePicker = new DatePicker
        {
            TextColor = TextColorFor(col),
            BackgroundColor = CellBackgroundColor,
            FontSize = FontSizeFor(col),
        };

        // El selector solo acepta formatos de día; uno con hora se queda con el del sistema.
        var format = col.GetDisplayFormat(col.DataType);

        if (format != null && format.StartsWith("{0:", StringComparison.Ordinal) && format.EndsWith('}') && format.IndexOfAny(['H', 'h', 'm', 's', 't', 'f'], 3) < 0)
        {
            datePicker.Format = format[3..^1];
        }

        BindDate(col, datePicker);

        return datePicker;
    }

    /// <summary>
    /// Binds a cell view to its column's property. The binding is relative to the row rather than to
    /// the item, so that it follows the row when the CollectionView recycles it onto another item.
    /// Binding to the item directly would pin the cell to whichever item the row happened to hold when
    /// the cell was built, which is why cells used to be thrown away on every recycle.
    /// </summary>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Reflection is needed here.")]
    private void SetBinding(DataGridColumn col, View view, BindableProperty bindableProperty)
        => SetBinding(col, view, bindableProperty, col.StringFormat, BindingMode.TwoWay);

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Reflection is needed here.")]
    private void SetBinding(DataGridColumn col, View view, BindableProperty bindableProperty, string? stringFormat, BindingMode mode = BindingMode.TwoWay)
    {
        if (string.IsNullOrWhiteSpace(col.PropertyName))
        {
            return;
        }

        // A column bound to the item itself needs no property appended, since appending one would
        // produce the invalid path "BindingContext.". Such a binding is also one-way, because writing
        // back through it would replace the row's item rather than one of the item's properties.
        var binding = col.PropertyName == Binding.SelfPath
            ? new Binding(nameof(BindingContext), BindingMode.OneWay, stringFormat: stringFormat, source: this)
            : new Binding($"{nameof(BindingContext)}.{col.PropertyName}", mode, stringFormat: stringFormat, source: this);

        view.SetBinding(bindableProperty, binding);
    }

    // Sin formato de texto: convertir la fecha a texto y de vuelta cambiaba el valor al abrir la edición.
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Reflection is needed here.")]
    private void BindDate(DataGridColumn col, DatePicker picker)
    {
        if (string.IsNullOrWhiteSpace(col.PropertyName) || col.PropertyName == Binding.SelfPath)
        {
            SetBinding(col, picker, DatePicker.DateProperty, null, BindingMode.OneWay);
            return;
        }

        picker.SetBinding(DatePicker.DateProperty, new Binding($"{nameof(BindingContext)}.{col.PropertyName}", BindingMode.TwoWay, new KeepTimeConverter(picker), source: this));
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Reflection is needed here.")]
    private void BindNumber(DataGridColumn col, Entry entry)
    {
        if (string.IsNullOrWhiteSpace(col.PropertyName) || col.PropertyName == Binding.SelfPath || col.DataType == null)
        {
            SetBinding(col, entry, Entry.TextProperty, null);
            return;
        }

        entry.SetBinding(Entry.TextProperty, new Binding($"{nameof(BindingContext)}.{col.PropertyName}", BindingMode.TwoWay, new EditNumberConverter(col.DataType), source: this));
    }

    private void UpdateColors()
    {
        var rowIndex = DataGrid.GetItemIndex(BindingContext);

        if (rowIndex == -1)
        {
            return;
        }

        var isSelected = IsShownSelected;

        CellBackgroundColor = isSelected
                ? DataGrid.ActiveRowColor
                : DataGrid.RowsBackgroundColorPalette.GetColor(rowIndex, BindingContext);
        CellTextColor = isSelected
                ? DataGrid.SelectedRowTextColor ?? InverseColor(DataGrid.ActiveRowColor)
                : DataGrid.RowsTextColorPalette.GetColor(rowIndex, BindingContext);

        // Las columnas con color propio lo recuperan aunque el de la fila no haya cambiado.
        foreach (var child in Children)
        {
            if (child is DataGridCell cell)
            {
                cell.UpdateCellTextColor(TextColorFor(cell.Column), IsShownSelected);
            }
        }
    }

    private Color TextColorFor(DataGridColumn col)
        => !IsShownSelected && col.TextColor is { } color ? color : CellTextColor;

    private double FontSizeFor(DataGridColumn col) => col.FontSize > 0 ? col.FontSize : DataGrid.FontSize;

    private void OnRowsTextColorPaletteChanged(object? sender, EventArgs e)
    {
        UpdateColors();
    }

    private void OnInternalItemsChanged(object? sender, EventArgs e)
    {
        // This row's index may have shifted, even though its item did not change.
        UpdateColors();
    }

    private void OnRowsBackgroundColorPaletteChanged(object? sender, EventArgs e)
    {
        UpdateColors();
    }

    /// <summary>
    /// Adds or removes the row's tap gesture to match <see cref="DataGrid.RowTappedCommandMode"/>.
    /// The gesture is only attached when it is needed, so that rows behave exactly as before for
    /// consumers who have not opted into <see cref="RowTappedCommandMode.Tap"/>.
    /// </summary>
    private void UpdateRowTapGesture()
    {
        if (Parent != null && DataGrid.RowTappedCommandMode == RowTappedCommandMode.Tap)
        {
            _tapGestureRecognizer ??= new TapGestureRecognizer { Command = new Command(ExecuteRowTappedCommand) };

            if (!GestureRecognizers.Contains(_tapGestureRecognizer))
            {
                GestureRecognizers.Add(_tapGestureRecognizer);
            }
        }
        else if (_tapGestureRecognizer != null)
        {
            _ = GestureRecognizers.Remove(_tapGestureRecognizer);
        }
    }

    /// <summary>
    /// Executes <see cref="DataGrid.RowTappedCommand"/> with this row's item. Unlike the
    /// selection-changed path, this fires for every tap, including a tap on the already selected
    /// row and any tap while selection is disabled.
    /// </summary>
    private void ExecuteRowTappedCommand()
    {
        var rowTappedCommand = DataGrid.RowTappedCommand;

        if (rowTappedCommand?.CanExecute(BindingContext) == true)
        {
            rowTappedCommand.Execute(BindingContext);
        }
    }

    private void OnRowTappedCommandModeChanged(object? sender, EventArgs e)
    {
        UpdateRowTapGesture();
    }

    private void OnCellFormatChanged(object? sender, EventArgs e)
    {
        // Las celdas reutilizadas conservan el enlace anterior, así que se crean de nuevo.
        Children.Clear();
        InitializeRow();
    }

    private void OnColumnsChanged(object? sender, EventArgs e)
    {
        InitializeRow();
    }

    private void OnVisibilityChanged(object? sender, EventArgs e)
    {
        InitializeRow();
    }

    private void DataGrid_ItemSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_wasSelected || (e.CurrentSelection.Count > 0 && e.CurrentSelection.Any(s => s == BindingContext)))
        {
            UpdateSelectedState();
            UpdateColors();
        }
    }

    private void UpdateSelectedState()
    {
        _wasSelected = DataGrid.SelectedItem == BindingContext || DataGrid.SelectedItems.Contains(BindingContext);
    }

    #endregion Methods
}
