namespace Maui.DataGrid;

using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

/// <content>
/// Botones por fila.
/// </content>
public partial class DataGrid
{
    /// <summary>Alto y ancho mínimos de cada botón de fila: 40, o 48 en Android.</summary>
    public static readonly BindableProperty ActionButtonSizeProperty =
        BindablePropertyExtensions.Create<DataGrid, double>(
            defaultValue: DeviceInfo.Platform == DevicePlatform.Android ? 48 : 40,
            propertyChanged: (b, _, _) => OnActionAppearanceChanged(b));

    /// <summary>Separación entre botones de fila.</summary>
    public static readonly BindableProperty ActionSpacingProperty =
        BindablePropertyExtensions.Create<DataGrid, double>(defaultValue: 8, propertyChanged: (b, _, _) => OnActionAppearanceChanged(b));

    /// <summary>Color de los botones; sin valor, el del texto de la fila.</summary>
    public static readonly BindableProperty ActionColorProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(propertyChanged: (b, _, _) => OnActionAppearanceChanged(b));

    /// <summary>Color de los botones marcados como delicados.</summary>
    public static readonly BindableProperty DestructiveActionColorProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(
            defaultValue: Color.FromArgb("#B3261E"),
            propertyChanged: (b, _, _) => OnActionAppearanceChanged(b));

    /// <summary>Fondo de los botones de fila.</summary>
    public static readonly BindableProperty ActionButtonBackgroundProperty =
        BindablePropertyExtensions.Create<DataGrid, Color>(
            defaultValue: Colors.Transparent,
            propertyChanged: (b, _, _) => OnActionAppearanceChanged(b));

    private readonly WeakEventManager _actionsRefreshEventManager = new();

    private Border? _actionMessage;

    private int _actionMessageNumber;

    internal event EventHandler ActionsRefreshRequested
    {
        add => _actionsRefreshEventManager.AddEventHandler(value);
        remove => _actionsRefreshEventManager.RemoveEventHandler(value);
    }

    /// <inheritdoc cref="ActionButtonSizeProperty"/>
    public double ActionButtonSize
    {
        get => (double)GetValue(ActionButtonSizeProperty);
        set => SetValue(ActionButtonSizeProperty, value);
    }

    /// <inheritdoc cref="ActionSpacingProperty"/>
    public double ActionSpacing
    {
        get => (double)GetValue(ActionSpacingProperty);
        set => SetValue(ActionSpacingProperty, value);
    }

    /// <inheritdoc cref="ActionColorProperty"/>
    public Color? ActionColor
    {
        get => (Color?)GetValue(ActionColorProperty);
        set => SetValue(ActionColorProperty, value);
    }

    /// <inheritdoc cref="DestructiveActionColorProperty"/>
    public Color DestructiveActionColor
    {
        get => (Color)GetValue(DestructiveActionColorProperty);
        set => SetValue(DestructiveActionColorProperty, value);
    }

    /// <inheritdoc cref="ActionButtonBackgroundProperty"/>
    public Color ActionButtonBackground
    {
        get => (Color)GetValue(ActionButtonBackgroundProperty);
        set => SetValue(ActionButtonBackgroundProperty, value);
    }

    /// <summary>
    /// Vuelve a revisar los botones de fila. Hace falta cuando la clase de la fila no avisa de sus cambios
    /// o cuando cambia algo que las reglas consultan, como un permiso.
    /// </summary>
    /// <param name="item">La fila que cambió, o null para revisar todas.</param>
    public void RefreshActions(object? item = null)
        => _actionsRefreshEventManager.HandleEvent(this, new ActionsRefreshEventArgs(item), nameof(ActionsRefreshRequested));

    // Muestra el motivo de un botón deshabilitado al tocarlo, donde no hay puntero para la ayuda.
    internal async void ShowActionMessage(string message)
    {
        if (Content is not Grid root)
        {
            return;
        }

        if (_actionMessage == null)
        {
            _actionMessage = new Border
            {
                BackgroundColor = Color.FromArgb("#323232"),
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 6 },
                Padding = new Thickness(16, 10),
                Margin = 12,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.End,
                InputTransparent = true,
                Content = new Label { TextColor = Colors.White, FontSize = 14 },
            };
            Grid.SetRowSpan(_actionMessage, root.RowDefinitions.Count);
            root.Add(_actionMessage);
        }

        ((Label)_actionMessage.Content!).Text = message;
        _actionMessage.IsVisible = true;

        var number = ++_actionMessageNumber;
        await Task.Delay(2500).ConfigureAwait(true);

        // Un aviso más reciente tiene su propio plazo.
        if (number == _actionMessageNumber)
        {
            _actionMessage.IsVisible = false;
        }
    }

    private static void OnActionAppearanceChanged(BindableObject b)
    {
        if (b is DataGrid self)
        {
            self.RefreshAppearance();
            self.RefreshActions();
        }
    }
}

internal sealed class ActionsRefreshEventArgs(object? item) : EventArgs
{
    public object? Item { get; } = item;
}
