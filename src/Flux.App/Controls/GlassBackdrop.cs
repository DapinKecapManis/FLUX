using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;

namespace Flux.App.Controls;

/// <summary>Soft colour pools behind the whole window and a light that follows the pointer anywhere in it.</summary>
public sealed class GlassBackdrop : Control
{
    private Point? _pointer;
    private long _drawn;
    private TopLevel? _top;

    public GlassBackdrop() => IsHitTestVisible = false;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _top = TopLevel.GetTopLevel(this);
        _top?.AddHandler(PointerMovedEvent, OnPointer, handledEventsToo: true);
        ActualThemeVariantChanged += OnThemeChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _top?.RemoveHandler(PointerMovedEvent, OnPointer);
        _top = null;
        ActualThemeVariantChanged -= OnThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => InvalidateVisual();

    private void OnPointer(object? sender, PointerEventArgs e)
    {
        if (LiquidGlass.ReducedEffects)
            return;
        var p = e.GetPosition(this);
        if (_pointer is { } last && Math.Abs(p.X - last.X) + Math.Abs(p.Y - last.Y) < 24 || Environment.TickCount64 - _drawn < 66)
            return;
        _pointer = p;
        _drawn = Environment.TickCount64;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var (w, h) = (Bounds.Width, Bounds.Height);
        var dark = ActualThemeVariant == ThemeVariant.Dark;
        var strength = dark ? (byte)46 : (byte)120;
        using var clip = context.PushClip(new Rect(Bounds.Size));
        Pool(context, new Point(w * 0.08, h * 0.12), 360, Color.FromArgb(strength, 0x8C, 0x8C, 0x8A));
        Pool(context, new Point(w * 0.92, h * 0.20), 420, Color.FromArgb(strength, 0xA8, 0xA8, 0xA6));
        Pool(context, new Point(w * 0.55, h * 1.02), 460, Color.FromArgb(strength, 0x78, 0x78, 0x76));
        if (_pointer is { } at && !LiquidGlass.ReducedEffects)
            Pool(context, at, 240, dark ? Color.FromArgb(42, 0xFF, 0xFF, 0xFF) : Color.FromArgb(150, 255, 255, 255));
    }

    private static void Pool(DrawingContext context, Point center, double radius, Color color)
    {
        var brush = new RadialGradientBrush
        {
            GradientStops = { new GradientStop(color, 0), new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1) },
        };
        context.DrawEllipse(brush, null, center, radius, radius);
    }
}
