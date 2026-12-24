namespace Maui.DataGrid;

using System.Windows.Input;
using Maui.DataGrid.Extensions;
using Microsoft.Maui.Controls;

/// <summary>
/// Un botón de una <see cref="DataGridActionsColumn"/>. El comando recibe el objeto de la fila.
/// Todos nacen visibles y activos.
/// </summary>
public sealed class DataGridAction : BindableObject
{
    /// <summary>Lo que ejecuta el botón. Se respeta su <see cref="ICommand.CanExecute"/> para cada fila.</summary>
    public static readonly BindableProperty CommandProperty = Create<ICommand>();

    /// <summary>Icono incluido en la DLL.</summary>
    public static readonly BindableProperty IconProperty = Create(DataGridIcon.None);

    /// <summary>Imagen propia; tiene prioridad sobre <see cref="Icon"/>.</summary>
    public static readonly BindableProperty IconSourceProperty = Create<ImageSource>();

    /// <summary>Texto del botón, solo o junto al icono.</summary>
    public static readonly BindableProperty TextProperty = Create<string>();

    /// <summary>Ayuda al pasar el puntero y nombre para lectores de pantalla.</summary>
    public static readonly BindableProperty ToolTipProperty = Create<string>();

    /// <summary>Muestra el botón con el color de las acciones delicadas.</summary>
    public static readonly BindableProperty IsDestructiveProperty = Create(false);

    /// <summary>Color propio del botón.</summary>
    public static readonly BindableProperty ColorProperty = Create<Color>();

    /// <summary>Quita el botón de todas las filas, por ejemplo por permisos.</summary>
    public static readonly BindableProperty IsVisibleProperty = Create(true);

    /// <summary>Deshabilita el botón en todas las filas.</summary>
    public static readonly BindableProperty IsEnabledProperty = Create(true);

    /// <summary>Motivo que se muestra cuando el botón está deshabilitado.</summary>
    public static readonly BindableProperty DisabledReasonProperty = Create<string>();

    /// <summary>Propiedad de la fila que dice si el botón está activo.</summary>
    public static readonly BindableProperty EnabledPropertyNameProperty = Create<string>();

    /// <summary>Convierte el valor de <see cref="EnabledPropertyName"/> a verdadero o falso.</summary>
    public static readonly BindableProperty EnabledConverterProperty = Create<IValueConverter>();

    /// <summary>Propiedad de la fila que dice si el botón se ve.</summary>
    public static readonly BindableProperty VisiblePropertyNameProperty = Create<string>();

    /// <summary>Convierte el valor de <see cref="VisiblePropertyName"/> a verdadero o falso.</summary>
    public static readonly BindableProperty VisibleConverterProperty = Create<IValueConverter>();

    /// <summary>Función que recibe la fila y decide el estado del botón.</summary>
    public static readonly BindableProperty StateSelectorProperty = Create<Func<object, DataGridActionState>>();

    internal DataGridActionsColumn? Column { get; set; }

    /// <inheritdoc cref="CommandProperty"/>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <inheritdoc cref="IconProperty"/>
    public DataGridIcon Icon
    {
        get => (DataGridIcon)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc cref="IconSourceProperty"/>
    public ImageSource? IconSource
    {
        get => (ImageSource?)GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    /// <inheritdoc cref="TextProperty"/>
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <inheritdoc cref="ToolTipProperty"/>
    public string? ToolTip
    {
        get => (string?)GetValue(ToolTipProperty);
        set => SetValue(ToolTipProperty, value);
    }

    /// <inheritdoc cref="IsDestructiveProperty"/>
    public bool IsDestructive
    {
        get => (bool)GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    /// <inheritdoc cref="ColorProperty"/>
    public Color? Color
    {
        get => (Color?)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <inheritdoc cref="IsVisibleProperty"/>
    public bool IsVisible
    {
        get => (bool)GetValue(IsVisibleProperty);
        set => SetValue(IsVisibleProperty, value);
    }

    /// <inheritdoc cref="IsEnabledProperty"/>
    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    /// <inheritdoc cref="DisabledReasonProperty"/>
    public string? DisabledReason
    {
        get => (string?)GetValue(DisabledReasonProperty);
        set => SetValue(DisabledReasonProperty, value);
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

    /// <inheritdoc cref="VisiblePropertyNameProperty"/>
    public string? VisiblePropertyName
    {
        get => (string?)GetValue(VisiblePropertyNameProperty);
        set => SetValue(VisiblePropertyNameProperty, value);
    }

    /// <inheritdoc cref="VisibleConverterProperty"/>
    public IValueConverter? VisibleConverter
    {
        get => (IValueConverter?)GetValue(VisibleConverterProperty);
        set => SetValue(VisibleConverterProperty, value);
    }

    /// <inheritdoc cref="StateSelectorProperty"/>
    public Func<object, DataGridActionState>? StateSelector
    {
        get => (Func<object, DataGridActionState>?)GetValue(StateSelectorProperty);
        set => SetValue(StateSelectorProperty, value);
    }

    private static BindableProperty Create<T>(T? defaultValue = default, [System.Runtime.CompilerServices.CallerMemberName] string name = "")
        => BindableProperty.Create(
            name[..^"Property".Length],
            typeof(T),
            typeof(DataGridAction),
            defaultValue,
            propertyChanged: (b, _, _) => (b as DataGridAction)?.Column?.RefreshRows());
}
