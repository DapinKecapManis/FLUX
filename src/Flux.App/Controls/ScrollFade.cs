using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Flux.App.Controls;

/// <summary>Content fades out at an edge of a ScrollViewer that has more beyond it, instead of being cut off.</summary>
public static class ScrollFade
{
    private const double Fade = 32;

    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, bool>("IsEnabled", typeof(ScrollFade));

    static ScrollFade() => IsEnabledProperty.Changed.AddClassHandler<ScrollViewer>((viewer, e) =>
    {
        viewer.ScrollChanged -= OnScrollChanged;
        viewer.SizeChanged -= OnSizeChanged;
        if (e.NewValue is true)
        {
            viewer.ScrollChanged += OnScrollChanged;
            viewer.SizeChanged += OnSizeChanged;
        }
        else
        {
            viewer.OpacityMask = null;
        }
    });

    public static bool GetIsEnabled(ScrollViewer viewer) => viewer.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(ScrollViewer viewer, bool value) => viewer.SetValue(IsEnabledProperty, value);

    private static void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => Update((ScrollViewer)sender!);
    private static void OnSizeChanged(object? sender, SizeChangedEventArgs e) => Update((ScrollViewer)sender!);

    private static void Update(ScrollViewer viewer)
    {
        var height = viewer.Bounds.Height;
        var above = viewer.Offset.Y > 1;
        var below = viewer.Offset.Y < viewer.Extent.Height - viewer.Viewport.Height - 1;
        // Small scrollers (text boxes) stay crisp.
        if (height < 160 || (!above && !below))
        {
            viewer.OpacityMask = null;
            return;
        }
        var edge = Fade / height;
        viewer.OpacityMask = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(above ? Colors.Transparent : Colors.Black, 0),
                new GradientStop(Colors.Black, edge),
                new GradientStop(Colors.Black, 1 - edge),
                new GradientStop(below ? Colors.Transparent : Colors.Black, 1),
            },
        };
    }
}
