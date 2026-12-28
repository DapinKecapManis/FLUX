// FLUX's logo (the app icon), fading and growing in when shown.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Flux.Setup.Controls;

public sealed class FluxLogo : Control
{
    private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(700);
    private static Bitmap? _image;
    private readonly FrameLoop _loop;
    private double _progress;

    public FluxLogo()
    {
        FlowDirection = Avalonia.Media.FlowDirection.LeftToRight;
        _progress = SetupMotion.Enabled ? 0 : 1;
        _loop = new FrameLoop(this, elapsed =>
        {
            _progress = Math.Min(1, elapsed / Duration);
            InvalidateVisual();
            return _progress < 1;
        });
    }

    public override void Render(Avalonia.Media.DrawingContext context)
    {
        var side = Math.Min(Bounds.Width, Bounds.Height);
        if (side <= 0)
            return;
        _image ??= new Bitmap(AssetLoader.Open(new Uri("avares://Flux.Setup/Assets/Icons/flux.png")));
        var size = side * (0.7 + 0.3 * BackOut(_progress));
        var target = new Rect((Bounds.Width - size) / 2, (Bounds.Height - size) / 2, size, size);
        using (context.PushOpacity(EaseOut(_progress)))
            context.DrawImage(_image, target);
    }

    internal static double EaseOut(double t) => 1 - Math.Pow(1 - t, 3);

    internal static double BackOut(double t)
    {
        const double c1 = 1.70158;
        const double c3 = c1 + 1;
        return 1 + c3 * Math.Pow(t - 1, 3) + c1 * Math.Pow(t - 1, 2);
    }
}
