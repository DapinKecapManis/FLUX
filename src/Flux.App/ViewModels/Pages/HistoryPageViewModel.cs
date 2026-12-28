using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flux.Core.History;
using Flux.Core.Localization;
using Flux.Core.Platform;
using Flux.Core.Settings;

namespace Flux.App.ViewModels.Pages;

public sealed record HistoryRow(HistoryEntry Entry, string Title, string Details, bool HasOutput);

public sealed partial class HistoryPageViewModel : ObservableObject, IDisposable
{
    private readonly UserDataStore _store;
    private readonly ILocalizer _loc;
    private readonly IPlatformServices _platform;

    public HistoryPageViewModel(UserDataStore store, ILocalizer loc, IPlatformServices platform)
    {
        (_store, _loc, _platform) = (store, loc, platform);
        _store.HistoryChanged += OnChanged;
        Reload();
    }

    public ObservableCollection<HistoryRow> Rows { get; } = [];
    [ObservableProperty] private string _filter = "";
    [ObservableProperty] private bool _confirmingClear;

    partial void OnFilterChanged(string value) => Reload();
    private void OnChanged(object? sender, EventArgs e) => Dispatcher.UIThread.Post(Reload);

    private void Reload()
    {
        Rows.Clear();
        foreach (var entry in _store.History.ToList())
        {
            var names = string.Join(", ", entry.Sources.Select(Path.GetFileName));
            if (Filter.Length > 0 && !names.Contains(Filter, StringComparison.OrdinalIgnoreCase))
                continue;
            var details = $"{entry.PresetName} · {entry.State} · {entry.FinishedAt:g}";
            if (entry.InputBytes > 0 && entry.OutputBytes > 0)
            {
                var change = (entry.OutputBytes - entry.InputBytes) * 100.0 / entry.InputBytes;
                details += $" · {Mb(entry.InputBytes)} → {Mb(entry.OutputBytes)} ({change:+0;-0;0}%)";
            }
            if (entry.Seconds > 0)
                details += $" · {entry.Seconds:0.#} s";
            Rows.Add(new HistoryRow(entry, names, details, entry.Outputs.Count > 0));
        }
    }

    private static string Mb(long bytes) => $"{bytes / 1048576.0:0.##} MB";

    [RelayCommand]
    private void Open(HistoryRow row)
    {
        if (row.Entry.Outputs.FirstOrDefault() is { } path && (File.Exists(path) || Directory.Exists(path)))
            _platform.OpenFile(path);
    }

    [RelayCommand]
    private void Reveal(HistoryRow row)
    {
        if (row.Entry.Outputs.FirstOrDefault() is { } path && (File.Exists(path) || Directory.Exists(path)))
            _platform.RevealInFileManager(path);
    }

    [RelayCommand] private void Remove(HistoryRow row) => _store.RemoveHistory(row.Entry);

    [RelayCommand]
    private void Clear()
    {
        if (!ConfirmingClear) { ConfirmingClear = true; return; }
        ConfirmingClear = false;
        _store.ClearHistory(); // forgets entries only; result files stay
    }

    public void Dispose() => _store.HistoryChanged -= OnChanged;
}
