using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Flux.App.Services;
using Flux.App.ViewModels.Pages;

namespace Flux.App.Views.Pages;

public sealed partial class OperationPage : UserControl
{
    public OperationPage()
    {
        InitializeComponent();
        DragDrop.SetAllowDrop(this, true);
        DragDrop.AddDragOverHandler(this, (_, e) =>
            e.DragEffects = DraggedFiles.Offered(e.DataTransfer) ? DragDropEffects.Copy : DragDropEffects.None);
        DragDrop.AddDropHandler(this, (_, e) => ViewModel?.Add(DraggedFiles.Read(e.DataTransfer, forDrop: true).Files));
    }

    private OperationPageViewModel? ViewModel => DataContext as OperationPageViewModel;

    private void OnPdfMode(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is PdfToolsPageViewModel pdf && SplitChoice is not null)
            pdf.IsMerge = SplitChoice.IsChecked != true;
    }

    private async void OnAddFiles(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } top || ViewModel is not { } vm)
            return;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { AllowMultiple = true });
        vm.Add(files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList());
    }

    private async void OnChooseFolder(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } top || ViewModel is not { } vm)
            return;
        var folders = await top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions());
        if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } path)
            vm.OutputFolder = path;
    }
}
