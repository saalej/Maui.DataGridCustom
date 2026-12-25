namespace Maui.DataGrid;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using ScrollBar = Microsoft.UI.Xaml.Controls.Primitives.ScrollBar;
using ScrollContentPresenter = Microsoft.UI.Xaml.Controls.ScrollContentPresenter;

/// <content>
/// Lo que el desplazamiento horizontal necesita de los controles de Windows.
/// </content>
public partial class DataGrid
{
    private ScrollBar? _verticalBar;

    partial void AttachWheel(Microsoft.Maui.Controls.View view)
    {
        if (view.Handler?.PlatformView is UIElement element)
        {
            element.PointerWheelChanged -= OnWheel;
            element.PointerWheelChanged += OnWheel;
        }
    }

    partial void MoveVerticalScrollBar(double shift)
    {
        if (_verticalBar is not { IsLoaded: true })
        {
            _verticalBar = _collectionView.Handler?.PlatformView is DependencyObject list ? FindVerticalBar(list) : null;
        }

        if (_verticalBar != null)
        {
            _verticalBar.RenderTransform = new TranslateTransform { X = shift };
        }
    }

    // No se entra al contenido: una plantilla de celda puede traer sus propias barras.
    private static ScrollBar? FindVerticalBar(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);

            if (child is ScrollBar { Name: "VerticalScrollBar" } bar)
            {
                return bar;
            }

            if (child is not ScrollContentPresenter && FindVerticalBar(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    // La lista se queda con la rueda: Mayús + rueda se atiende antes de que llegue a ella.
    private void OnWheel(object sender, PointerRoutedEventArgs e)
    {
        if ((e.KeyModifiers & global::Windows.System.VirtualKeyModifiers.Shift) == 0
            || _scroller == null
            || AvailableWidth <= Width + 0.5)
        {
            return;
        }

        var delta = e.GetCurrentPoint((UIElement)sender).Properties.MouseWheelDelta;
        var target = Math.Clamp(_scroller.ScrollX - delta, 0, AvailableWidth - Width);

        _ = _scroller.ScrollToAsync(target, 0, false);
        e.Handled = true;
    }
}
