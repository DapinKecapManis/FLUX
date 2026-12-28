// Convert, Compress and PDF Tools: one workspace over the shared file collection, running real Flux presets.
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flux.App.Services;
using Flux.Core.Conversion;
using Flux.Core.Formats;
using Flux.Core.Localization;
using Flux.Core.Presets;
using Flux.Core.Settings;
using PdfSharp.Pdf.IO;

namespace Flux.App.ViewModels.Pages;

public sealed record TargetChoice(string Label, Preset Preset);

public sealed partial class OperationFile : ObservableObject
{
    public required string Path { get; init; }
    public required FileFormat Format { get; init; }
    public required IReadOnlyList<TargetChoice> Targets { get; init; }
    public string Name => System.IO.Path.GetFileName(Path);
    public string Badge => Format.Id.ToUpperInvariant();
    public string Info { get; init; } = "";
    public int Pages { get; init; }
    public bool HasTargets => Targets.Count > 1;
    [ObservableProperty] private TargetChoice? _target;
}

public sealed record QualityLevel(string Label, string Hint, int Value);

public abstract partial class OperationPageViewModel : ObservableObject, IDisposable
{
    private static string s_folder = "";
    protected readonly UserDataStore Store;
    protected readonly ILocalizer Loc;
    private readonly StagedFiles _staged;
    private readonly ConversionService _conversions;
    private readonly PresetAvailability _availability;

    protected OperationPageViewModel(UserDataStore store, ILocalizer loc, StagedFiles staged, ConversionService conversions,
        PresetAvailability availability)
    {
        (Store, Loc, _staged, _conversions, _availability) = (store, loc, staged, conversions, availability);
        _outputFolder = s_folder;
        _staged.Cards.CollectionChanged += OnCardsChanged;
    }

    public abstract string Title { get; }
    public abstract string ActionText { get; }
    public virtual bool ShowTargets => false;
    public virtual bool ShowQuality => false;
    public virtual bool IsPdfTools => false;
    public virtual bool ShowOutputName => false;
    public virtual bool ShowRange => false;

    public ObservableCollection<OperationFile> Files { get; } = [];
    public ObservableCollection<TargetChoice> BatchTargets { get; } = [];
    public ObservableCollection<JobViewModel> Jobs => _conversions.Jobs;
    public bool IsEmpty => Files.Count == 0;

    [ObservableProperty] private string _outputFolder;
    [ObservableProperty] private string _message = "";
    [ObservableProperty] private double _quality = 75;
    [ObservableProperty] private TargetChoice? _batchTarget;
    [ObservableProperty] private string _outputName = "merged";
    [ObservableProperty] private string _pageRange = "";

    partial void OnOutputFolderChanged(string value) => s_folder = value;

    partial void OnBatchTargetChanged(TargetChoice? value)
    {
        if (value is null) return;
        var skipped = new List<string>();
        foreach (var file in Files)
        {
            var match = file.Targets.FirstOrDefault(t => t.Label == value.Label);
            if (match is null) skipped.Add(file.Name);
            else file.Target = match;
        }
        Message = skipped.Count == 0 ? "" : Loc.Format("flux.incompatible", value.Label, string.Join(", ", skipped));
    }

    /// <summary>The preset choices that really work for a format; empty means the file does not belong here.</summary>
    protected abstract IReadOnlyList<TargetChoice> TargetsFor(FileFormat format);

    protected bool Usable(Preset preset, FileFormat format) => _availability.UsableFormats(preset, [format]).Count > 0;

    public void Add(IEnumerable<string> paths) => _staged.Add(paths);

    // Derived constructors call this once their own state is ready.
    protected void Reload()
    {
        var chosen = Files.ToDictionary(f => f.Path, f => f.Target?.Label);
        Files.Clear();
        var rejected = new List<string>();
        foreach (var path in _staged.Paths)
        {
            var format = File.Exists(path) ? FormatRegistry.Detect(path) : null;
            var targets = format is null ? [] : TargetsFor(format);
            if (format is null || targets.Count == 0)
            {
                rejected.Add(Path.GetFileName(path));
                continue;
            }
            var pages = IsPdfTools ? PageCount(path) : 0;
            if (IsPdfTools && pages == 0)
            {
                rejected.Add(Path.GetFileName(path));
                continue;
            }
            var file = new OperationFile
            {
                Path = path, Format = format, Targets = targets, Pages = pages,
                Info = $"{new FileInfo(path).Length / 1048576.0:0.##} MB" + (pages > 0 ? $" · {Loc.Format("flux.pages", pages)}" : ""),
            };
            file.Target = targets.FirstOrDefault(t => t.Label == chosen.GetValueOrDefault(path)) ?? targets[0];
            Files.Add(file);
        }
        BatchTargets.Clear();
        foreach (var target in Files.SelectMany(f => f.Targets).DistinctBy(t => t.Label).OrderBy(t => t.Label))
            BatchTargets.Add(target);
        Message = rejected.Count == 0 ? "" : Loc.Format("flux.unsupported", string.Join(", ", rejected));
#pragma warning disable MVVMTK0034 // shows the first file's format without re-applying it to every file
        _batchTarget = BatchTargets.FirstOrDefault(t => t.Label == Files.FirstOrDefault()?.Target?.Label);
#pragma warning restore MVVMTK0034
        OnPropertyChanged(nameof(BatchTarget));
        OnPropertyChanged(nameof(ShowBatch));
        OnPropertyChanged(nameof(IsEmpty));
    }

    /// <summary>One format for all only means something with several files.</summary>
    public bool ShowBatch => ShowTargets && Files.Count > 1 && BatchTargets.Count > 0;

    private static int PageCount(string path)
    {
        try
        {
            using var document = PdfReader.Open(path, PdfDocumentOpenMode.Import);
            return document.PageCount;
        }
        catch (Exception) { return 0; } // encrypted or damaged: listed as unsupported
    }

    private void OnCardsChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => Reload();

    /// <summary>A private copy of the preset with the chosen output folder; originals are never replaced.</summary>
    protected Preset Prepare(Preset source)
    {
        var preset = source.Clone();
        preset.AskCompression = false;
        preset.Output.AskEveryTime = false;
        preset.Output.ReplaceOriginal = false;
        preset.Output.TrashOriginalAfterConvert = false;
        preset.Output.Conflict = ConflictPolicy.Rename;
        if (OutputFolder.Length > 0)
        {
            preset.Output.Location = OutputLocation.CustomFolder;
            preset.Output.CustomFolder = OutputFolder;
        }
        return preset;
    }

    protected void Start(IReadOnlyList<string> paths, Preset preset) => _conversions.Start(paths, preset, showInToast: true);

    [RelayCommand]
    private void Run()
    {
        Message = "";
        if (OutputFolder.Length > 0 && !Directory.Exists(OutputFolder))
            Message = Loc["flux.bad_folder"];
        else if (Files.Any(f => !File.Exists(f.Path)))
            Message = Loc["flux.missing_file"];
        else
            Execute();
    }

    protected virtual void Execute()
    {
        foreach (var group in Files.Where(f => f.Target is not null).GroupBy(f => f.Target!.Preset.Id))
            Start(group.Select(f => f.Path).ToList(), Prepare(group.First().Target!.Preset));
    }

    [RelayCommand] private void Remove(OperationFile file) => RemovePath(file.Path);
    [RelayCommand] private void Clear() => _staged.Clear();
    [RelayCommand] private void Cancel(JobViewModel job) => job.Job.Cancel();
    [RelayCommand] private void MoveUp(OperationFile file) => Move(file, -1);
    [RelayCommand] private void MoveDown(OperationFile file) => Move(file, 1);

    private void RemovePath(string path)
    {
        if (_staged.Cards.FirstOrDefault(c => c.Path == path) is { } card)
            _staged.Remove(card);
    }

    private void Move(OperationFile file, int delta)
    {
        var from = Files.IndexOf(file);
        var to = from + delta;
        if (from >= 0 && to >= 0 && to < Files.Count)
            Files.Move(from, to); // the order of this list is the merge order
    }

    public void Dispose() => _staged.Cards.CollectionChanged -= OnCardsChanged;
}

public sealed class ConvertPageViewModel : OperationPageViewModel
{
    public ConvertPageViewModel(UserDataStore s, ILocalizer l, StagedFiles f, ConversionService c, PresetAvailability a)
        : base(s, l, f, c, a) => Reload();

    public override string Title => Loc["flux.nav.convert"];
    public override string ActionText => Loc["flux.nav.convert"];
    public override bool ShowTargets => true;

    protected override IReadOnlyList<TargetChoice> TargetsFor(FileFormat format) =>
        Store.Presets
            .Where(p => p.Kind == PresetKind.Convert && !p.Id.StartsWith("compress-", StringComparison.Ordinal)
                        && !p.TargetFormat.StartsWith('*') && p.TargetFormat != format.Id && !p.Pdf.SplitPages
                        && !p.Pdf.MergeIntoSingle && !p.EditsMetadata && p.Clean is null)
            .Where(p => Usable(p, format))
            .DistinctBy(p => p.TargetFormat)
            .Select(p => new TargetChoice(p.TargetFormat.ToUpperInvariant(), p))
            .ToList();
}

public sealed class CompressPageViewModel : OperationPageViewModel
{
    public CompressPageViewModel(UserDataStore s, ILocalizer l, StagedFiles f, ConversionService c, PresetAvailability a)
        : base(s, l, f, c, a) => Reload();

    public override string Title => Loc["flux.nav.compress"];
    public override string ActionText => Loc["flux.nav.compress"];
    public override bool ShowQuality => true;

    public IReadOnlyList<QualityLevel> Levels =>
    [
        new(Loc["flux.level.light"], Loc["flux.level.light_hint"], 90),
        new(Loc["flux.level.balanced"], Loc["flux.level.balanced_hint"], 75),
        new(Loc["flux.level.strong"], Loc["flux.level.strong_hint"], 45),
    ];

    public QualityLevel? Level
    {
        get => Levels.FirstOrDefault(l => l.Value == (int)Quality);
        set
        {
            if (value is not null)
                Quality = value.Value;
        }
    }

    protected override IReadOnlyList<TargetChoice> TargetsFor(FileFormat format) =>
        Store.Presets
            .Where(p => p.Id.StartsWith("compress-", StringComparison.Ordinal) && Usable(p, format))
            .Take(1)
            .Select(p => new TargetChoice(Loc.DisplayName(p), p))
            .ToList();

    protected override void Execute()
    {
        foreach (var group in Files.GroupBy(f => f.Target!.Preset.Id))
        {
            var preset = Prepare(group.First().Target!.Preset);
            preset.Image.Quality = (int)Quality;
            preset.Media.Quality = Quality >= 80 ? MediaQuality.Balanced : MediaQuality.Small;
            Start(group.Select(f => f.Path).ToList(), preset);
        }
    }
}

public sealed partial class PdfToolsPageViewModel : OperationPageViewModel
{
    public PdfToolsPageViewModel(UserDataStore s, ILocalizer l, StagedFiles f, ConversionService c, PresetAvailability a)
        : base(s, l, f, c, a) => Reload();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowOutputName), nameof(ShowRange), nameof(ActionText), nameof(IsSplit))]
    private bool _isMerge = true;

    public bool IsSplit { get => !IsMerge; set => IsMerge = !value; }
    public override string Title => Loc["flux.nav.pdf"];
    public override string ActionText => Loc[IsMerge ? "flux.merge" : "flux.split"];
    public override bool IsPdfTools => true;
    public override bool ShowOutputName => IsMerge;
    public override bool ShowRange => !IsMerge;

    protected override IReadOnlyList<TargetChoice> TargetsFor(FileFormat format) =>
        format.Id != "pdf" ? [] : [new TargetChoice("PDF", BuiltInData.CreatePresets().First(p => p.Id == "merge-pdf"))];

    protected override void Execute()
    {
        var id = IsMerge ? "merge-pdf" : "pdf-split";
        // The user may have deleted the built-in preset from the library; the built-in definition still applies.
        var source = Store.Presets.FirstOrDefault(p => p.Id == id) ?? BuiltInData.CreatePresets().First(p => p.Id == id);
        var preset = Prepare(source);
        if (IsMerge)
        {
            if (Files.Count < 2) { Message = Loc["flux.need_two"]; return; }
            var name = OutputName.Trim();
            if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains('{'))
            {
                Message = Loc["flux.bad_name"];
                return;
            }
            preset.Output.FileNamePattern = name;
            Start(Files.Select(f => f.Path).ToList(), preset);
            return;
        }
        var range = PageRange.Trim();
        var invalid = Files.Where(f => range.Length > 0 && !Core.Conversion.PageRange.Check(range, f.Pages).IsValid).ToList();
        if (invalid.Count > 0)
        {
            Message = Loc.Format("flux.bad_range", string.Join(", ", invalid.Select(f => f.Name)));
            return;
        }
        preset.Pdf.AskPageRange = false;
        preset.Pdf.PageRange = range;
        Start(Files.Select(f => f.Path).ToList(), preset);
    }
}
