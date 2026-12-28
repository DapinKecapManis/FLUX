// Combo boxes and the navigation list keep their selection when the selected item is picked again with the toggle
// modifier (Ctrl+Space / Ctrl+click, Cmd on macOS), and the settings behind them never become null (#107).

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Flux.App.Services;
using Flux.App.ViewModels;
using Flux.App.ViewModels.Pages;
using Flux.App.Views;
using Flux.App.Views.Pages;
using Flux.Core.Localization;
using Flux.Core.Platform;
using Flux.Core.Presets;
using Flux.Core.Settings;

namespace Flux.App.Tests;

public class SelectionGuardTests
{
    private static void Pump()
    {
        for (var i = 0; i < 10; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    /// <summary>Ctrl on Windows and Linux, Cmd on macOS: what Avalonia reads as "toggle the selection".</summary>
    private static RawInputModifiers Toggle(TopLevel top) =>
        (RawInputModifiers)(top.GetPlatformSettings() ?? Application.Current!.PlatformSettings)!.HotkeyConfiguration.CommandModifiers;

    private static void CtrlSpace(Window window)
    {
        window.KeyPress(Key.Space, Toggle(window), PhysicalKey.Space, " ");
        window.KeyRelease(Key.Space, Toggle(window), PhysicalKey.Space, " ");
        Pump();
    }

    private static Point Middle(Control control, Visual to) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), to)!.Value;

    private static (Window Window, TriggerGestureViewModel Gesture, ComboBox Kind) ShowTriggers()
    {
        TestServices.EnsureInitialized("en");
        var vm = new TriggersPageViewModel(AppHost.Get<UserDataStore>(), AppHost.Get<ILocalizer>());
        var window = new Window { Content = new TriggersPage { DataContext = vm }, Width = 900, Height = 900 };
        window.Show();
        Pump();
        var gesture = vm.Gestures[0];
        var kind = window.GetVisualDescendants().OfType<ComboBox>().First(c => ReferenceEquals(c.ItemsSource, gesture.Kinds));
        return (window, gesture, kind);
    }

    [AvaloniaFact]
    public void Ctrl_space_twice_on_a_combo_box_keeps_its_choice()
    {
        var (window, gesture, kind) = ShowTriggers();
        try
        {
            var before = gesture.Kind;
            var changes = 0;
            kind.SelectionChanged += (_, _) => changes++;
            Assert.True(kind.Focus(NavigationMethod.Tab));

            CtrlSpace(window); // opens the drop-down on the selected item
            CtrlSpace(window); // picks that item again: used to clear the selection
            CtrlSpace(window);
            CtrlSpace(window);

            Assert.Same(before, gesture.Kind);
            Assert.Same(before, kind.SelectedItem);
            Assert.Equal(0, changes); // never cleared, not just put back
            Assert.False(kind.IsDropDownOpen);
            Assert.Equal(before.Value, gesture.Gesture.Kind);
            Assert.Empty(DataValidationErrors.GetErrors(kind) ?? []);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Ctrl_clicking_the_selected_item_of_an_open_combo_box_keeps_it_and_closes_the_drop_down()
    {
        var (window, gesture, kind) = ShowTriggers();
        try
        {
            var before = gesture.Kind;
            kind.IsDropDownOpen = true;
            Pump();
            var changes = 0;
            kind.SelectionChanged += (_, _) => changes++;
            var item = (ComboBoxItem)kind.ContainerFromItem(before)!;
            var root = TopLevel.GetTopLevel(item)!;
            var at = Middle(item, root);
            root.MouseDown(at, MouseButton.Left, Toggle(root));
            root.MouseUp(at, MouseButton.Left, Toggle(root));
            Pump();

            Assert.Same(before, gesture.Kind);
            Assert.Same(before, kind.SelectedItem);
            Assert.Equal(0, changes);
            Assert.False(kind.IsDropDownOpen);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_combo_box_cleared_anyway_shows_its_choice_again()
    {
        var (window, gesture, kind) = ShowTriggers();
        try
        {
            var before = gesture.Kind;
            kind.SelectedItem = null; // e.g. an Avalonia path the guard does not know
            Pump();

            Assert.Same(before, gesture.Kind);
            Assert.Same(before, kind.SelectedItem);
            Assert.Empty(DataValidationErrors.GetErrors(kind) ?? []);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Ctrl_clicking_the_open_page_in_the_navigation_keeps_it_open()
    {
        TestServices.EnsureInitialized("en");
        var vm = new MainWindowViewModel(AppHost.Services, AppHost.Get<ILocalizer>(), AppHost.Get<UpdateService>(), AppHost.Get<UserDataStore>());
        var window = new MainWindow { DataContext = vm, Width = 1080, Height = 820 };
        window.Show();
        Pump();
        try
        {
            var nav = window.GetVisualDescendants().OfType<ListBox>().First(l => l.Classes.Contains("nav"));
            var home = vm.SelectedItem;
            var page = vm.CurrentPage;
            var changes = 0;
            nav.SelectionChanged += (_, _) => changes++;
            var at = Middle(nav.ContainerFromItem(home)!, window);
            window.MouseDown(at, MouseButton.Left, Toggle(window));
            window.MouseUp(at, MouseButton.Left, Toggle(window));
            Pump();
            Assert.Same(home, vm.SelectedItem);
            Assert.Same(page, vm.CurrentPage);
            Assert.Equal(0, changes);

            // Ctrl+clicking another page still opens it.
            at = Middle(nav.ContainerFromItem(vm.Items[1])!, window);
            window.MouseDown(at, MouseButton.Left, Toggle(window));
            window.MouseUp(at, MouseButton.Left, Toggle(window));
            Pump();
            Assert.Same(vm.Items[1], vm.SelectedItem);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Multi_selection_lists_still_toggle()
    {
        TestServices.EnsureInitialized("en");
        var list = new ListBox { ItemsSource = new[] { "a", "b", "c" }, SelectionMode = SelectionMode.Multiple };
        var window = new Window { Content = list, Width = 300, Height = 300 };
        window.Show();
        Pump();
        try
        {
            list.SelectedIndex = 0;
            Pump();
            Assert.True(list.ContainerFromIndex(0)!.Focus(NavigationMethod.Tab));
            CtrlSpace(window);
            Assert.Empty(list.SelectedItems!);
        }
        finally
        {
            window.Close();
        }
    }

    private static T ActivatorUtilitiesCreate<T>() =>
        Microsoft.Extensions.DependencyInjection.ActivatorUtilities.CreateInstance<T>(AppHost.Services);

    private static void AssertKeeps<T>(System.ComponentModel.INotifyPropertyChanged vm, string property, Func<T> get, Action<T> set)
        where T : class
    {
        var before = get();
        Assert.NotNull(before);
        var announced = false;
        void OnChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => announced |= e.PropertyName == property;
        vm.PropertyChanged += OnChanged;
        try
        {
            set(null!);
        }
        finally
        {
            vm.PropertyChanged -= OnChanged;
        }
        Assert.Equal(before, get()); // the codec choices are rebuilt on every read: equal, not the same
        Assert.True(announced, $"{property} did not announce its value again");
    }
}
