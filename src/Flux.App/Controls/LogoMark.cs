using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Flux.App.Services;

namespace Flux.App.Controls;

/// <summary>
/// The living logo: it floats, sways and breathes in a 4 s loop, and a band of light crosses its own shape. Drawn at
/// 20 fps only while its window is in front; still when animations are turned off.
/// </summary>
public sealed class LogoMark : Control
{
    private const double Period = 4;

    private readonly Bitmap _bitmap = new(AssetLoader.Open(new Uri("avares://FLUX/Assets/Icons/flux.png")));
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(50) };

    public LogoMark()
    {
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        _timer.Tick += (_, _) =>
        {
            if (IsEffectivelyVisible && TopLevel.GetTopLevel(this) is Window { IsActive: true, WindowState: not WindowState.Minimized })
                InvalidateVisual();
        };
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _timer.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _timer.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    public override void Render(DrawingContext context)
    {
        var size = Math.Min(Bounds.Width, Bounds.Height);
        if (size <= 0)
            return;
        var moving = Motion.Enabled;
        var time = moving ? _clock.Elapsed.TotalSeconds % Period : 0;
        var wave = Math.Sin(time / Period * Math.Tau);
        var breath = moving ? (1 - Math.Cos(time / Period * Math.Tau)) / 2 : 0;
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var scale = 0.9 + 0.1 * breath;
        var matrix = Matrix.CreateTranslation(-center.X, -center.Y)
                     * Matrix.CreateScale(scale, scale)
                     * Matrix.CreateRotation(wave * 8 * Math.PI / 180)
                     * Matrix.CreateTranslation(center.X, center.Y - wave * 2);
        var rect = new Rect(center.X - size / 2, center.Y - size / 2, size, size);
        using (context.PushTransform(matrix))
        {
            context.DrawImage(_bitmap, rect);
            if (!moving || time > 1.4)
                return;
            var at = time / 1.4 * 1.6 - 0.3;
            var light = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Colors.Transparent, at - 0.2),
                    new GradientStop(Color.FromArgb(190, 255, 255, 255), at),
                    new GradientStop(Colors.Transparent, at + 0.2),
                },
            };
            using (context.PushOpacityMask(new ImageBrush(_bitmap), rect))
                context.FillRectangle(light, rect);
        }
    }
}
