namespace Maui.DataGrid;

using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

/// <summary>
/// Los botones de una fila. Se reutiliza con la fila: al cambiar de objeto solo revisa sus estados.
/// </summary>
internal sealed class RowActionsView : HorizontalStackLayout
{
    private readonly DataGrid _dataGrid;
    private readonly DataGridActionsColumn _column;
    private readonly List<ICommand> _commands = [];
    private readonly Listener _listener;

    private INotifyPropertyChanged? _item;
    private Color _rowColor = Colors.Black;
    private bool _isSelected;
    private bool _isLoaded;

    public RowActionsView(DataGrid dataGrid, DataGridActionsColumn column)
    {
        _dataGrid = dataGrid;
        _column = column;
        _listener = new Listener(this);

        HorizontalOptions = column.HorizontalContentAlignment;
        VerticalOptions = column.VerticalContentAlignment;
        Padding = column.Padding;

        Build();

        // Solo se escucha mientras está en pantalla, para no retener la vista desde objetos que viven más.
        Loaded += (_, _) =>
        {
            _isLoaded = true;
            _dataGrid.ActionsRefreshRequested += OnRefreshRequested;
            Listen();
            UpdateStates();
        };
        Unloaded += (_, _) =>
        {
            _isLoaded = false;
            _dataGrid.ActionsRefreshRequested -= OnRefreshRequested;
            StopListening();
        };
    }

    internal void SetRowColor(Color color, bool isSelected)
    {
        _rowColor = color;
        _isSelected = isSelected;
        UpdateStates();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        if (_isLoaded)
        {
            Listen();
        }

        UpdateStates();
    }

    private void Build()
    {
        Children.Clear();
        Spacing = _dataGrid.ActionSpacing;

        foreach (var action in _column.Actions)
        {
            if (action.IsVisible)
            {
                Add(new ActionButton(this, action));
            }
        }
    }

    private void UpdateStates()
    {
        foreach (var child in Children)
        {
            (child as ActionButton)?.Update();
        }
    }

    private void Listen()
    {
        StopListening();

        // Las reglas por propiedad se actualizan solas; la función necesita que se le vuelva a preguntar.
        if (BindingContext is INotifyPropertyChanged item && _column.Actions.Any(a => a.StateSelector != null || a.Command != null))
        {
            _item = item;
            _item.PropertyChanged += _listener.OnItemChanged;
        }

        foreach (var command in _column.Actions.Select(a => a.Command).OfType<ICommand>().Distinct())
        {
            command.CanExecuteChanged += _listener.OnCanExecuteChanged;
            _commands.Add(command);
        }
    }

    private void StopListening()
    {
        if (_item != null)
        {
            _item.PropertyChanged -= _listener.OnItemChanged;
            _item = null;
        }

        foreach (var command in _commands)
        {
            command.CanExecuteChanged -= _listener.OnCanExecuteChanged;
        }

        _commands.Clear();
    }

    private void OnRefreshRequested(object? sender, EventArgs e)
    {
        if (e is ActionsRefreshEventArgs { Item: { } item } && !ReferenceEquals(item, BindingContext))
        {
            return;
        }

        // Se crean de nuevo: la lista de botones o sus reglas pudieron cambiar.
        Build();
        Listen();
        UpdateStates();
    }

    // Referencia débil: un comando que vive en el ViewModel no debe mantener viva la cuadrícula.
    private sealed class Listener(RowActionsView view)
    {
        private readonly WeakReference<RowActionsView> _view = new(view);

        public void OnItemChanged(object? sender, PropertyChangedEventArgs e) => Notify();

        public void OnCanExecuteChanged(object? sender, EventArgs e) => Notify();

        private void Notify()
        {
            if (!_view.TryGetTarget(out var view))
            {
                return;
            }

            if (view.Dispatcher.IsDispatchRequired)
            {
                _ = view.Dispatcher.Dispatch(view.UpdateStates);
            }
            else
            {
                view.UpdateStates();
            }
        }
    }

    private sealed class ActionButton : Grid
    {
        private static readonly BindableProperty RowEnabledProperty =
            BindableProperty.Create("RowEnabled", typeof(bool), typeof(ActionButton), true, propertyChanged: (b, _, _) => ((ActionButton)b).Update());

        private static readonly BindableProperty RowVisibleProperty =
            BindableProperty.Create("RowVisible", typeof(bool), typeof(ActionButton), true, propertyChanged: (b, _, _) => ((ActionButton)b).Update());

        private readonly RowActionsView _owner;
        private readonly DataGridAction _action;
        private readonly Button _button;
        private readonly HorizontalStackLayout _content;
        private readonly Microsoft.Maui.Controls.Shapes.Path _path;
        private readonly Image _image;
        private readonly Label _label;

        private DataGridIcon _shownIcon = DataGridIcon.None;
        private string? _reason;
        private DataGridActionStatus _status;

        public ActionButton(RowActionsView owner, DataGridAction action)
        {
            _owner = owner;
            _action = action;

            var grid = owner._dataGrid;
            var size = grid.ActionButtonSize;

            // Estilo propio y vacío: los estilos de la app no deben cambiar cómo se ve el botón.
            _button = new Button
            {
                Style = new Style(typeof(Button)),
                BackgroundColor = grid.ActionButtonBackground,
                BorderWidth = 0,
                CornerRadius = 6,
                Padding = 0,
                MinimumWidthRequest = size,
                MinimumHeightRequest = size,
            };
            _button.Clicked += OnClicked;

            _path = new Microsoft.Maui.Controls.Shapes.Path
            {
                WidthRequest = 24,
                HeightRequest = 24,
                StrokeThickness = 1.8,
                StrokeLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                VerticalOptions = LayoutOptions.Center,
            };
            _image = new Image { WidthRequest = 24, HeightRequest = 24, VerticalOptions = LayoutOptions.Center };
            _label = new Label { FontSize = grid.FontSize, FontFamily = grid.FontFamily, VerticalOptions = LayoutOptions.Center };

            _content = new HorizontalStackLayout
            {
                Spacing = 6,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                InputTransparent = true,
                Children = { _path, _image, _label },
            };

            HeightRequest = size;
            MinimumWidthRequest = size;
            Add(_button);
            Add(_content);

            // El ancho lo manda el contenido cuando lleva texto.
            _content.SizeChanged += (_, _) => _button.WidthRequest = Math.Max(size, _content.Width + 16);

            BindRules();
        }

        public void Update()
        {
            var item = BindingContext;
            var state = Ask(item);

            var status = state?.Status ?? DataGridActionStatus.Normal;
            var reason = state?.Reason;

            if (!(bool)GetValue(RowVisibleProperty))
            {
                status = DataGridActionStatus.Hidden;
            }
            else if (status == DataGridActionStatus.Normal
                && (!_action.IsEnabled || !(bool)GetValue(RowEnabledProperty) || (item != null && _action.Command?.CanExecute(item) == false)))
            {
                status = DataGridActionStatus.Disabled;
            }

            _status = status;
            _reason = status == DataGridActionStatus.Disabled ? reason ?? _action.DisabledReason : null;

            var icon = state?.Icon ?? _action.Icon;
            var source = state?.IconSource ?? _action.IconSource;
            var text = state?.Text ?? _action.Text;

            if (icon != _shownIcon)
            {
                _path.Data = DataGridIcons.Create(icon);
                _shownIcon = icon;
            }

            _image.Source = source;
            _image.IsVisible = source != null;
            _path.IsVisible = source == null && icon != DataGridIcon.None;
            _label.Text = text;
            _label.IsVisible = !string.IsNullOrEmpty(text);

            var grid = _owner._dataGrid;
            var color = _owner._isSelected
                ? _owner._rowColor
                : state?.Color ?? _action.Color ?? (_action.IsDestructive ? grid.DestructiveActionColor : grid.ActionColor ?? _owner._rowColor);
            _path.Stroke = new SolidColorBrush(color);
            _label.TextColor = color;

            // Oculto conserva su hueco, para que cada icono quede siempre en el mismo sitio.
            Opacity = status == DataGridActionStatus.Hidden ? 0 : 1;
            _button.IsVisible = status != DataGridActionStatus.Hidden;
            _button.MinimumWidthRequest = grid.ActionButtonSize;
            _content.Opacity = status == DataGridActionStatus.Disabled ? 0.38 : 1;

            var name = _action.ToolTip ?? text ?? (icon == DataGridIcon.None ? null : icon.ToString());
            ToolTipProperties.SetText(_button, _reason ?? name ?? string.Empty);
            SemanticProperties.SetDescription(_button, name);
            SemanticProperties.SetHint(_button, status == DataGridActionStatus.Disabled ? _reason ?? "Deshabilitado" : null);
        }

        private DataGridActionState? Ask(object? item)
        {
            if (item == null || _action.StateSelector == null)
            {
                return null;
            }

            try
            {
                return _action.StateSelector(item);
            }
#pragma warning disable CA1031 // Do not catch general exception types
            catch (Exception ex)
            {
                // Ante la duda no se permite la acción.
                Trace.TraceError("Error en StateSelector de '{0}': {1}", _action.ToolTip ?? _action.Text, ex);
                return DataGridActionState.Disabled();
            }
#pragma warning restore CA1031 // Do not catch general exception types
        }

        private void BindRules()
        {
            Bind(RowEnabledProperty, _action.EnabledPropertyName, _action.EnabledConverter);
            Bind(RowVisibleProperty, _action.VisiblePropertyName, _action.VisibleConverter);
        }

        [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Reflection is needed here.")]
        private void Bind(BindableProperty property, string? path, IValueConverter? converter)
        {
            if (!string.IsNullOrWhiteSpace(path))
            {
                SetBinding(property, new Binding(path, BindingMode.OneWay, converter) { FallbackValue = true, TargetNullValue = true });
            }
        }

        private void OnClicked(object? sender, EventArgs e)
        {
            // Se revisa otra vez, releyendo las propiedades: el estado pudo cambiar sin que la fila avisara.
            BindRules();
            Update();

            if (_status == DataGridActionStatus.Disabled)
            {
                if (_reason != null)
                {
                    _owner._dataGrid.ShowActionMessage(_reason);
                }

                return;
            }

            if (_status == DataGridActionStatus.Normal && BindingContext is { } item)
            {
                _action.Command?.Execute(item);
            }
        }
    }
}
