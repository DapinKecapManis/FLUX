using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;

namespace Flux.App.Controls;

/// <summary>Liquid glass for cards: the surface and its rim light up where the pointer is, as the navigation does.</summary>
public static class GlassRim
{
    private const double Reach = 280;

    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<Border, bool>("IsEnabled", typeof(GlassRim));

    private static readonly AttachedProperty<EventHandler<PointerEventArgs>?> HandlerProperty =
        AvaloniaProperty.RegisterAttached<Border, EventHandler<PointerEventArgs>?>("Handler", typeof(GlassRim));

    // Laid over whatever the card's own style says, and taken off again by disposing.
    private static readonly AttachedProperty<IDisposable?[]?> LightsProperty =
        AvaloniaProperty.RegisterAttached<Border, IDisposable?[]?>("Lights", typeof(GlassRim));

    static GlassRim() => IsEnabledProperty.Changed.AddClassHandler<Border>((card, e) =>
    {
        card.AttachedToVisualTree -= OnAttached;
        card.DetachedFromVisualTree -= OnDetached;
        if (e.NewValue is true)
        {
            card.AttachedToVisualTree += OnAttached;
            card.DetachedFromVisualTree += OnDetached;
            if (TopLevel.GetTopLevel(card) is { } top)
                Listen(card, top);
        }
    });

    public static bool GetIsEnabled(Border card) => card.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(Border card, bool value) => card.SetValue(IsEnabledProperty, value);

    private static void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Border card && TopLevel.GetTopLevel(card) is { } top)
            Listen(card, top);
    }

    private static void Listen(Border card, TopLevel top)
    {
        if (card.GetValue(HandlerProperty) is not null)
            return;
        EventHandler<PointerEventArgs> handler = (_, e) => Light(card, e.GetPosition(card));
        card.SetValue(HandlerProperty, handler);
        top.AddHandler(InputElement.PointerMovedEvent, handler, handledEventsToo: true);
    }

    private static void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is not Border card || card.GetValue(HandlerProperty) is not { } handler)
            return;
        (e.Root as TopLevel ?? TopLevel.GetTopLevel(card))?.RemoveHandler(InputElement.PointerMovedEvent, handler);
        card.SetValue(HandlerProperty, null);
    }

    private static void Light(Border card, Point at)
    {
        var near = new Rect(card.Bounds.Size).Inflate(Reach).Contains(at);
        foreach (var light in card.GetValue(LightsProperty) ?? [])
            light?.Dispose();
        card.SetValue(LightsProperty, null);
        if (LiquidGlass.ReducedEffects || !card.IsEffectivelyVisible || !near)
            return;
        var dark = card.ActualThemeVariant == ThemeVariant.Dark;
        card.SetValue(LightsProperty,
        [
            card.SetValue(Border.BackgroundProperty,
                Spot(at, Reach, Color.Parse(dark ? "#D9333333" : "#F5FFFFFF"), Color.Parse(dark ? "#C21C1C1C" : "#B3FFFFFF")), BindingPriority.Animation),
            card.SetValue(Border.BorderBrushProperty,
                Spot(at, Reach, Color.Parse(dark ? "#CCFFFFFF" : "#FF5A5C59"), Color.Parse(dark ? "#24FFFFFF" : "#FFBEBEBB")), BindingPriority.Animation),
        ]);
    }

    private static RadialGradientBrush Spot(Point at, double radius, Color lit, Color rest) => new()
    {
        Center = new RelativePoint(at, RelativeUnit.Absolute),
        GradientOrigin = new RelativePoint(at, RelativeUnit.Absolute),
        RadiusX = new RelativeScalar(radius, RelativeUnit.Absolute),
        RadiusY = new RelativeScalar(radius, RelativeUnit.Absolute),
        GradientStops = { new GradientStop(lit, 0), new GradientStop(rest, 1) },
    };
}
