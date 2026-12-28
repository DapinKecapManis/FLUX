using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Flux.App.Controls;

namespace Flux.App.Views;

/// <summary>The small card with the moving logo shown while FLUX opens.</summary>
public sealed class SplashWindow : Window
{
    public SplashWindow()
    {
        Title = "FLUX";
        Width = 320;
        Height = 340;
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        WindowDecorations = WindowDecorations.None;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        var card = new Border
        {
            // No outline: the card is set off by its own shade and a soft shadow.
            CornerRadius = new(32),
            Margin = new(32),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#2C2C2C"), 0),
                    new GradientStop(Color.Parse("#181818"), 0.6),
                    new GradientStop(Color.Parse("#121212"), 1),
                },
            },
            BoxShadow = BoxShadows.Parse("0 10 28 0 #59000000"),
            Child = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 10,
                Children =
                {
                    new LogoMark { Width = 104, Height = 104, HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock
                    {
                        Text = "FLUX", FontSize = 24, LetterSpacing = 4, FontWeight = FontWeight.Bold,
                        Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center,
                    },
                    new TextBlock
                    {
                        Text = "Transform Files. Simplify Work.", FontSize = 11,
                        Foreground = new SolidColorBrush(Color.Parse("#B0B0AD")), HorizontalAlignment = HorizontalAlignment.Center,
                    },
                    new ProgressBar
                    {
                        IsIndeterminate = true, Width = 96, MinWidth = 96, Height = 3, MinHeight = 3, Margin = new(0, 14, 0, 0),
                        Foreground = new SolidColorBrush(Color.Parse("#E4E6E3")), Background = new SolidColorBrush(Color.Parse("#22FFFFFF")),
                    },
                },
            },
        };
        Content = card;
        Opened += (_, _) => Animate.Appear(card, 320, 10);
    }
}
