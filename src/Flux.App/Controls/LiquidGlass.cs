// Liquid Glass backdrop: samples what Skia has already drawn under this control, then blurs it and bends it near the
// rounded edge. The lensing is a signed-distance approximation, not physical refraction. Falls back to an opaque tint
// without Skia, without a GPU surface or with reduced effects.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Styling;
using SkiaSharp;

namespace Flux.App.Controls;

public sealed class LiquidGlass : Control
{
    public static readonly StyledProperty<double> CornerRadiusProperty =
        AvaloniaProperty.Register<LiquidGlass, double>(nameof(CornerRadius), 20);

    /// <summary>Set from the settings; also covers slow GPUs.</summary>
    public static bool ReducedEffects { get; set; }

    private Point _pointer = new(-1000, -1000);
    private TopLevel? _top;

    static LiquidGlass() => AffectsRender<LiquidGlass>(CornerRadiusProperty);

    public LiquidGlass() => IsHitTestVisible = false;

    public double CornerRadius { get => GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }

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
        if (ReducedEffects || !IsEffectivelyVisible)
            return;
        var p = e.GetPosition(this);
        // Repaint only while the pointer is over the glass, and only after it moved a visible distance.
        if (!new Rect(Bounds.Size).Contains(p) || Math.Abs(p.X - _pointer.X) + Math.Abs(p.Y - _pointer.Y) < 6)
            return;
        _pointer = p;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var dark = ActualThemeVariant == ThemeVariant.Dark;
        context.Custom(new Draw(new Rect(Bounds.Size), (float)CornerRadius, _pointer, dark, ReducedEffects));
    }

    private sealed class Draw(Rect bounds, float radius, Point pointer, bool dark, bool reduced) : ICustomDrawOperation
    {
        private const string Sksl = @"
uniform shader bg;
uniform float2 origin;
uniform float2 size;
uniform float radius;
uniform float2 pointer;
uniform float4 tint;
float sdf(float2 p) {
    float2 q = abs(p - size * 0.5) - size * 0.5 + radius;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
}
half4 main(float2 coord) {
    float2 p = coord - origin;
    float d = sdf(p);
    float alpha = clamp(0.5 - d, 0.0, 1.0);
    float2 n = normalize(float2(sdf(p + float2(1, 0)) - sdf(p - float2(1, 0)), sdf(p + float2(0, 1)) - sdf(p - float2(0, 1))) + 0.0001);
    float edge = pow(clamp(1.0 + d / 18.0, 0.0, 1.0), 2.0);
    float2 s = p - n * edge * 14.0;
    half4 c = bg.eval(s) * 0.2;
    for (int i = 0; i < 8; i++) {
        float a = float(i) * 0.785398;
        c += bg.eval(s + float2(cos(a), sin(a)) * 9.0) * 0.1;
    }
    c.rgb = mix(c.rgb, half3(tint.rgb), tint.a);
    float rim = smoothstep(-2.5, 0.0, d) * clamp(dot(n, normalize(float2(-0.6, -0.8))) * 0.6 + 0.4, 0.0, 1.0);
    float spec = exp(-dot(p - pointer, p - pointer) / 14000.0) * 0.07;
    float sheen = clamp(1.0 - p.y / 56.0, 0.0, 1.0) * 0.05;
    float shade = smoothstep(-10.0, 0.0, d) * clamp(dot(n, float2(0.4, 0.9)), 0.0, 1.0) * 0.08;
    c.rgb = c.rgb + rim * 0.45 + spec + sheen - shade;
    return half4(c.rgb * alpha, alpha);
}";

        private static readonly SKRuntimeEffect? Effect = SKRuntimeEffect.CreateShader(Sksl, out _);

        // One builder for the life of the process: disposing a builder also disposes its effect, and the next frame
        // then crashes inside native Skia. Only the render thread uses it.
        private static readonly SKRuntimeShaderBuilder? Builder = Effect is null ? null : new SKRuntimeShaderBuilder(Effect);

        public Rect Bounds => bounds;
        public bool HitTest(Point p) => false;
        public bool Equals(ICustomDrawOperation? other) => false;
        public void Dispose() { }

        public void Render(ImmediateDrawingContext context)
        {
            if (context.TryGetFeature(typeof(ISkiaSharpApiLeaseFeature)) is not ISkiaSharpApiLeaseFeature feature)
                return;
            using var lease = feature.Lease();
            var canvas = lease.SkCanvas;
            var local = SKRect.Create((float)bounds.Width, (float)bounds.Height);
            var tint = dark ? new SKColor(27, 30, 25) : SKColors.White;
            var matrix = canvas.TotalMatrix;
            var device = SKRectI.Round(matrix.MapRect(local));
            using var backdrop = reduced || Builder is null || device.Width <= 0 || device.Height <= 0
                ? null : lease.SkSurface?.Snapshot(device);
            if (backdrop is null)
            {
                using var flat = new SKPaint { Color = tint.WithAlpha(reduced ? (byte)255 : (byte)220), IsAntialias = true };
                canvas.DrawRoundRect(local, radius, radius, flat);
                return;
            }
            var scale = matrix.ScaleX;
            using var image = backdrop.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);
            var builder = Builder!;
            builder.Children["bg"] = image;
            builder.Uniforms["origin"] = new[] { (float)device.Left, device.Top };
            builder.Uniforms["size"] = new[] { (float)device.Width, device.Height };
            builder.Uniforms["radius"] = radius * scale;
            builder.Uniforms["pointer"] = new[] { (float)pointer.X * scale, (float)pointer.Y * scale };
            builder.Uniforms["tint"] = new[] { tint.Red / 255f, tint.Green / 255f, tint.Blue / 255f, dark ? 0.76f : 0.7f };
            using var shader = builder.Build();
            using var paint = new SKPaint { Shader = shader };
            canvas.Save();
            canvas.ResetMatrix();
            canvas.DrawRect(device, paint);
            canvas.Restore();
        }
    }
}
