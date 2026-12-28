using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Flux.App.Services;

namespace Flux.App.Controls;

/// <summary>One-shot entrance animations. Nothing runs when motion is reduced.</summary>
public static class Animate
{
    private static bool _registered;

    /// <summary>Fades in menus, flyouts, tooltips, dialogs and rows added to lists. Call once at startup.</summary>
    public static void Register()
    {
        if (_registered)
            return;
        _registered = true;
        Control.LoadedEvent.AddClassHandler<FlyoutPresenter>((c, _) => Appear(c, 140, 4));
        Control.LoadedEvent.AddClassHandler<MenuFlyoutPresenter>((c, _) => Appear(c, 140, 4));
        Control.LoadedEvent.AddClassHandler<ContextMenu>((c, _) => Appear(c, 140, 4));
        // A dropdown list unfolds each time it opens.
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<ComboBox>((_, e) =>
        {
            if (e.NameScope.Find<Border>("PopupBorder") is { } popup)
                popup.AttachedToVisualTree += (_, _) => Appear(popup, 200, -8);
        });
        Control.LoadedEvent.AddClassHandler<ToolTip>((c, _) => Appear(c, 120, 0));
        Control.LoadedEvent.AddClassHandler<ListBoxItem>((c, _) => Appear(c, 160, 6));
    }

    /// <summary>Fades <paramref name="control"/> in, rising <paramref name="rise"/> DIPs.</summary>
    public static void Appear(Visual control, int milliseconds = 180, double rise = 8)
    {
        if (!Motion.Enabled)
            return;
        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(milliseconds),
            Easing = new CubicEaseOut(),
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters = { new Setter(Visual.OpacityProperty, 0d), new Setter(TranslateTransform.YProperty, rise) },
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters = { new Setter(Visual.OpacityProperty, 1d), new Setter(TranslateTransform.YProperty, 0d) },
                },
            },
        };
        _ = animation.RunAsync(control);
    }
}
