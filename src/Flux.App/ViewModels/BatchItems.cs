// Queue items shared by the batch picture windows.

using System.Collections.ObjectModel;
using System.IO;
using Avalonia;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Flux.App.Controls;
using Flux.App.Services;
using Flux.Core.Conversion;
using Flux.Core.History;
using Flux.Core.Localization;
using Flux.Core.Presets;
using Flux.Core.Settings;
using Microsoft.Extensions.Logging;

namespace Flux.App.ViewModels;

public enum CropItemState
{
    Waiting,
    Current,
    Done,
    Skipped,
    Failed,
}

/// <summary>
/// One file of the strip of the crop overlay (and of the "Pixelate / blur" window): a small thumbnail once it has been
/// opened, and how it went. <paramref name="doneKey"/> names a file that is done.
/// </summary>
public sealed partial class CropQueueItem(ILocalizer loc, string name, int index, string doneKey = "crop.state_done")
    : ObservableObject, IDisposable
{
    /// <summary>Longest side of a thumbnail in the strip (at twice its size on screen, for high-DPI displays).</summary>
    private const int ThumbnailSide = 72;

    public string Name { get; } = name;
    public string Number { get; } = (index + 1).ToString(System.Globalization.CultureInfo.CurrentCulture);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCurrent))]
    [NotifyPropertyChangedFor(nameof(IsDone))]
    [NotifyPropertyChangedFor(nameof(IsSkipped))]
    [NotifyPropertyChangedFor(nameof(IsFailed))]
    [NotifyPropertyChangedFor(nameof(HasBadge))]
    [NotifyPropertyChangedFor(nameof(StateText))]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    private CropItemState _state;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasThumbnail))]
    private Bitmap? _thumbnail;

    public bool IsCurrent => State == CropItemState.Current;
    public bool IsDone => State == CropItemState.Done;
    public bool IsSkipped => State == CropItemState.Skipped;
    public bool IsFailed => State == CropItemState.Failed;
    public bool HasBadge => IsDone || IsSkipped || IsFailed;
    public bool HasThumbnail => Thumbnail is not null;

    public string StateText => loc[State switch
    {
        CropItemState.Current => "crop.state_current",
        CropItemState.Done => doneKey,
        CropItemState.Skipped => "crop.state_skipped",
        CropItemState.Failed => "crop.state_failed",
        _ => "crop.state_waiting",
    }];

    /// <summary>"photo.jpg: Cropped", for the tooltip and screen readers.</summary>
    public string AccessibleName => $"{Name}: {StateText}";

    /// <summary>Keeps a small copy of the preview (made once, from the already downscaled preview).</summary>
    internal void SetThumbnail(Bitmap preview)
    {
        if (Thumbnail is not null)
            return;
        try
        {
            var size = preview.PixelSize;
            var scale = Math.Min(1.0, (double)ThumbnailSide / Math.Max(size.Width, size.Height));
            Thumbnail = preview.CreateScaledBitmap(
                new PixelSize(Math.Max(1, (int)Math.Round(size.Width * scale)), Math.Max(1, (int)Math.Round(size.Height * scale))),
                BitmapInterpolationMode.HighQuality);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Thumbnail = null; // the strip shows the file's number instead
        }
    }

    internal void RefreshTexts()
    {
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(AccessibleName));
    }

    public void Dispose()
    {
        var thumbnail = Thumbnail;
        Thumbnail = null;
        thumbnail?.Dispose();
    }
}
