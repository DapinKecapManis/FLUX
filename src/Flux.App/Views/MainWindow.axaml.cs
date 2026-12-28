using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Flux.App.Controls;
using Flux.App.Services;
using Flux.App.ViewModels;
using Flux.Core.Localization;
using Flux.Core.Settings;

namespace Flux.App.Views;

public partial class MainWindow : Window
{
    /// <summary>
    /// Asks, on a card over this window, which parts of a bundle file to export or import (the presets and toolbars, the app
    /// settings, or both). Null when cancelled.
    /// </summary>
    public Task<BundleParts?> AskLibraryPartsAsync(bool forImport) => PartsCard.AskAsync(forImport);

    private bool _releasePosted;
    private bool _releasing;

    public MainWindow()
    {
        InitializeComponent();
        Motion.Track(this);
        UiZoom.Track(this);
        Animate.Register();
        NumberTyping.Register();
        ActualThemeVariantChanged += (_, _) => Animate.Appear(PageHost, 200, 0);
        PropertyChanged += (_, e) =>
        {
            // Once its normal size is in (some systems report the state first).
            if (e.Property == WindowStateProperty && WindowState == WindowState.Normal && WidthOwed is not null)
                Dispatcher.UIThread.Post(() =>
                {
                    if (WindowState == WindowState.Normal && WidthOwed is { } width)
                    {
                        WidthOwed = null;
                        Width = width;
                    }
                }, DispatcherPriority.Background);
        };
    }

    /// <summary>Closing the window only hides the dashboard: FLUX and the donut stay ready in the tray.</summary>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (e.CloseReason is not WindowCloseReason.WindowClosing || _releasing)
            return;
        e.Cancel = true;
        HideToTray();
    }

    internal void CloseAsTheUserChose() => HideToTray();

    /// <summary>
    /// Where the window was, and how large, before Settings → Donut toolbar moved it over for a moment to make room for
    /// the donut on screen: what closing it remembers instead (<see cref="WindowService"/>). Null while it is where the
    /// user put it.
    /// </summary>
    internal (PixelPoint Position, Size ClientSize)? RestPlace { get; set; }

    /// <summary>
    /// Where it landed, moved over (null while it is on its way): moved by the user since, it stays where they put it,
    /// and closing remembers that rather than <see cref="RestPlace"/>'s place.
    /// </summary>
    internal PixelPoint? Landed { get; set; }

    /// <summary>
    /// Its own width, while it is maximized or minimized after Settings → Donut toolbar made it narrower and was left
    /// meanwhile: it gets it back once it is a normal window again, and closing remembers it.
    /// </summary>
    internal double? WidthOwed { get; set; }

    /// <summary>Where it was sent, moving over (null on its way back).</summary>
    internal PixelPoint? SlidTo { get; set; }

    /// <summary>
    /// Still where it moved over to: where it landed, or where it was sent (an X11 window reports its new place only
    /// once the window manager has moved it).
    /// </summary>
    internal bool StillWhereItSlid => Landed is { } at && IsNear(Position, at) || SlidTo is { } to && IsNear(Position, to);

    /// <summary>
    /// The place closing remembers: where it was before it moved over, unless the user moved it since.
    /// </summary>
    internal PixelPoint PlaceToRemember => RestPlace is { } rest && (Landed is null || StillWhereItSlid) ? rest.Position : Position;

    /// <summary>Within 2 pixels (a window manager may nudge a window it moved).</summary>
    internal static bool IsNear(PixelPoint a, PixelPoint b) => Math.Abs(a.X - b.X) <= 2 && Math.Abs(a.Y - b.Y) <= 2;

    /// <summary>
    /// Leaves Flux in the tray: hides the window at once, then closes it for real, so its pages, visuals and images
    /// don't stay in memory until the next time (issue #119). <see cref="WindowService.ShowMain"/> opens a new one.
    /// </summary>
    internal void HideToTray()
    {
        Hide();
        if (_releasePosted)
            return;
        _releasePosted = true;
        // Posted: a window can't close inside its own Closing handler.
        Dispatcher.UIThread.Post(() =>
        {
            _releasePosted = false;
            if (IsVisible)
                return; // shown again meanwhile
            _releasing = true;
            Close();
            // Still open (the close was cancelled): the next close goes to the tray again, not for good.
            if (PlatformImpl is not null)
                _releasing = false;
        });
    }

    /// <summary>
    /// Being closed for good after going to the tray, or closed: it can't be shown again, so
    /// <see cref="WindowService.ShowMain"/> opens a new one instead.
    /// </summary>
    internal bool IsReleased => _releasing || PlatformImpl is null;
}
