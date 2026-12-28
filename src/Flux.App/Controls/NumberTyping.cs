using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Flux.App.Controls;

/// <summary>Stepping a number box with its arrows leaves the value unselected, with the caret at the end.</summary>
public static class NumberTyping
{
    private static bool _registered;

    public static void Register()
    {
        if (_registered)
            return;
        _registered = true;
        Button.ClickEvent.AddClassHandler<NumericUpDown>((box, _) => Dispatcher.UIThread.Post(() =>
        {
            if (box.GetVisualDescendants().OfType<TextBox>().FirstOrDefault() is not { } text)
                return;
            var end = text.Text?.Length ?? 0;
            text.SelectionStart = end;
            text.SelectionEnd = end;
            text.CaretIndex = end;
        }, DispatcherPriority.Background), RoutingStrategies.Bubble, handledEventsToo: true);
    }
}
