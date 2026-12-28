// Home: the shared file collection, what can be done with it, and recent results.
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flux.App.Services;
using Flux.Core.Formats;
using Flux.Core.Localization;
using Flux.Core.Platform;
using Flux.Core.Presets;
using Flux.Core.Settings;

namespace Flux.App.ViewModels.Pages;

public sealed record HomeFile(string Path, string Name, string Badge, string Info);

public sealed record HomeAction(string Key, string Title, string Count, string Hint, bool Enabled);

public sealed partial class HomePageViewModel : ObservableObject, IDisposable
{
    private readonly StagedFiles _staged;
    private readonly UserDataStore _store;
    private readonly ILocalizer _loc;
    private readonly PresetAvailability _availability;

    public HomePageViewModel(StagedFiles staged, UserDataStore store, ILocalizer loc, PresetAvailability availability,
        IPlatformServices platform)
    {
        (_staged, _store, _loc, _availability) = (staged, store, loc, availability);
        Activity = new HistoryPageViewModel(store, loc, platform);
        _staged.Cards.CollectionChanged += OnChanged;
        Reload();
    }

    public HistoryPageViewModel Activity { get; }
    public ObservableCollection<HomeFile> Files { get; } = [];
    public ObservableCollection<HomeAction> Actions { get; } = [];
    public bool HasFiles => Files.Count > 0;
    public string CountText => _loc.Format("flux.files", Files.Count);
    public IReadOnlyList<string> Paths => _staged.Paths;

    public void Add(IEnumerable<string> paths) => _staged.Add(paths);

    [RelayCommand] private void Clear() => _staged.Clear();

    [RelayCommand]
    private void Remove(HomeFile file)
    {
        if (_staged.Cards.FirstOrDefault(c => c.Path == file.Path) is { } card)
            _staged.Remove(card);
    }

    private void OnChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => Reload();

    private void Reload()
    {
        Files.Clear();
        int convert = 0, compress = 0, pdf = 0;
        foreach (var path in _staged.Paths)
        {
            var format = File.Exists(path) ? FormatRegistry.Detect(path) : null;
            var size = File.Exists(path) ? $"{new FileInfo(path).Length / 1048576.0:0.##} MB" : _loc["flux.missing_file"];
            var operations = new List<string>();
            if (format is not null)
            {
                if (Supports(format, compression: false)) { convert++; operations.Add(_loc["flux.nav.convert"]); }
                if (Supports(format, compression: true)) { compress++; operations.Add(_loc["flux.nav.compress"]); }
                if (format.Id == "pdf") { pdf++; operations.Add(_loc["flux.nav.pdf"]); }
            }
            var info = operations.Count == 0 ? $"{size} · {_loc["flux.no_operation"]}" : $"{size} · {string.Join(", ", operations)}";
            Files.Add(new HomeFile(path, Path.GetFileName(path), format?.Id.ToUpperInvariant() ?? "?", info));
        }
        Actions.Clear();
        Actions.Add(Action("convert", "flux.nav.convert", convert, convert > 0));
        Actions.Add(Action("compress", "flux.nav.compress", compress, compress > 0));
        Actions.Add(Action("pdf", "flux.merge", pdf, pdf > 1));
        Actions.Add(Action("pdf", "flux.split", pdf, pdf > 0));
        OnPropertyChanged(nameof(HasFiles));
        OnPropertyChanged(nameof(CountText));
    }

    private HomeAction Action(string key, string titleKey, int count, bool enabled) =>
        new(key, _loc[titleKey], $"{count}/{Files.Count}", _loc.Format("flux.supported", count), enabled);

    private bool Supports(FileFormat format, bool compression) =>
        _store.Presets.Any(p => p.Kind == PresetKind.Convert
            && p.Id.StartsWith("compress-", StringComparison.Ordinal) == compression
            && p.TargetFormat != format.Id
            && _availability.UsableFormats(p, [format]).Count > 0);

    public void Dispose()
    {
        _staged.Cards.CollectionChanged -= OnChanged;
        Activity.Dispose();
    }
}
