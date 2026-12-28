using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Flux.App.Services;
using Flux.App.ViewModels;
using Flux.App.ViewModels.Pages;

namespace Flux.App.Views.Pages;

public sealed partial class HomePage : UserControl
{
    public HomePage()
    {
        InitializeComponent();
        DragDrop.SetAllowDrop(this, true);
        DragDrop.AddDragOverHandler(this, (_, e) =>
            e.DragEffects = DraggedFiles.Offered(e.DataTransfer) ? DragDropEffects.Copy : DragDropEffects.None);
        DragDrop.AddDropHandler(this, (_, e) => ViewModel?.Add(DraggedFiles.Read(e.DataTransfer, forDrop: true).Files));
    }

    private HomePageViewModel? ViewModel => DataContext as HomePageViewModel;

    private async void OnAddFiles(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } top || ViewModel is not { } vm)
            return;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = true });
        vm.Add(files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList());
    }

    private void OnOpenDonut(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { HasFiles: true } vm)
            return;
        var at = DonutButton.PointToScreen(new Point(DonutButton.Bounds.Width / 2, DonutButton.Bounds.Height));
        AppHost.Get<RadialController>().ShowForFiles(at.X, at.Y, vm.Paths, keepOrder: true);
    }

    private void OnAction(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string key } && TopLevel.GetTopLevel(this)?.DataContext is MainWindowViewModel main)
            main.Navigate(key);
    }
}
