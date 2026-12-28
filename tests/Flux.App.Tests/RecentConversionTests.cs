// The Home page's recent conversions: thumbnails of the results (decoded off the UI thread, upright, without holding
// the files), the buttons that open a result, and Undo (#553).

using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Flux.App.Services;
using Flux.App.ViewModels;
using Flux.App.ViewModels.Pages;
using Flux.App.Views;
using Flux.Core.Conversion;
using Flux.Core.History;
using Flux.Core.Localization;
using Flux.Core.Platform;
using Flux.Core.Settings;
using SkiaSharp;

namespace Flux.App.Tests;

public class RecentConversionTests
{
    [AvaloniaFact]
    public void A_picture_becomes_an_upright_square_and_the_file_stays_free()
    {
        var folder = Directory.CreateTempSubdirectory("flux-thumbs-").FullName;
        try
        {
            // Wide: red on the left, blue on the right. The middle square keeps a bit of both.
            var wide = Path.Combine(folder, "wide.png");
            WritePicture(wide, 300, 150, SKEncodedImageFormat.Png);
            var square = HistoryThumbnails.Load(wide);
            Assert.NotNull(square);
            Assert.Equal(new PixelSize(HistoryThumbnails.Size, HistoryThumbnails.Size), square.PixelSize);
            AssertMostly(Pixel(square, 10, 48), red: true);
            AssertMostly(Pixel(square, 86, 48), red: false);

            // Read in one go and closed: the file can be replaced and deleted right away.
            using (new FileStream(wide, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }

            // Unchanged, it comes from the cache; changed, it is read again.
            Assert.Same(square, HistoryThumbnails.Load(wide));
            Assert.Same(square, HistoryThumbnails.Cached(wide));
            WritePicture(wide, 320, 150, SKEncodedImageFormat.Png);
            File.SetLastWriteTimeUtc(wide, DateTime.UtcNow.AddMinutes(1));
            Assert.NotSame(square, HistoryThumbnails.Load(wide));
            File.Delete(wide);
            Assert.Null(HistoryThumbnails.Load(wide));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [AvaloniaFact]
    public void A_photo_turned_by_its_exif_orientation_shows_upright()
    {
        var folder = Directory.CreateTempSubdirectory("flux-thumbs-").FullName;
        try
        {
            // Stored on its side (red left, blue right) with orientation 6: shown turned a quarter clockwise, red on top.
            var photo = Path.Combine(folder, "photo.jpg");
            WritePicture(photo, 200, 100, SKEncodedImageFormat.Jpeg, exifOrientation: 6);
            var thumbnail = HistoryThumbnails.Decode(photo, HistoryThumbnails.MaxDecodedPixels);
            Assert.NotNull(thumbnail);
            AssertMostly(Pixel(thumbnail, 48, 10), red: true);
            AssertMostly(Pixel(thumbnail, 48, 86), red: false);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [AvaloniaFact]
    public void Only_a_picture_that_fits_the_budget_is_decoded()
    {
        var folder = Directory.CreateTempSubdirectory("flux-thumbs-").FullName;
        try
        {
            // A PNG decodes whole: past the budget it shows its format instead.
            var png = Path.Combine(folder, "large.png");
            WritePicture(png, 300, 150, SKEncodedImageFormat.Png);
            Assert.Null(HistoryThumbnails.Decode(png, maxPixels: 300 * 150 - 1));
            Assert.NotNull(HistoryThumbnails.Decode(png, maxPixels: 300 * 150));

            // A JPEG decodes at an eighth of its size: 1600 × 1600 fits a budget a quarter of its pixels.
            var jpeg = Path.Combine(folder, "large.jpg");
            WritePicture(jpeg, 1600, 1600, SKEncodedImageFormat.Jpeg);
            Assert.NotNull(HistoryThumbnails.Decode(jpeg, maxPixels: 1600 * 1600 / 4));

            var broken = Path.Combine(folder, "broken.png");
            File.WriteAllBytes(broken, [0x89, 0x50, 0x4E, 0x47, 1, 2, 3]);
            Assert.Null(HistoryThumbnails.Load(broken));

            var brokenVideo = Path.Combine(folder, "broken.mp4");
            File.WriteAllBytes(brokenVideo, [0, 0, 0, 0x18, 0x66, 0x74, 0x79, 0x70]);
            Assert.Null(HistoryThumbnails.Load(brokenVideo));

            Assert.True(HistoryThumbnails.CanShow(@"C:\a\photo.JPG"));
            Assert.True(HistoryThumbnails.CanShow(@"C:\a\clip.mp4"));
            Assert.True(HistoryThumbnails.CanShow(@"C:\a\movie.MKV"));
            Assert.True(HistoryThumbnails.CanShow(@"C:\a\sample.webm"));
            Assert.True(HistoryThumbnails.CanShow(@"C:\a\phone.MOV"));
            // A playlist Flux refused is in the history too: FFmpeg would open the files it names, unchecked (#689).
            Assert.False(HistoryThumbnails.CanShow(@"C:\a\index.m3u8"));
            Assert.False(HistoryThumbnails.CanShow(@"C:\a\report.pdf"));
            Assert.False(HistoryThumbnails.CanShow(@"C:\a\folder"));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [AvaloniaFact]
    public void A_video_generates_a_thumbnail_when_ffmpeg_is_available()
    {
        var tools = Flux.Engines.Media.FfmpegConverter.Locate();
        Assert.SkipUnless(tools is not null, "FFmpeg is not installed (pwsh build/fetch-engines.ps1 -Only ffmpeg)");

        var folder = Directory.CreateTempSubdirectory("flux-videothumbs-").FullName;
        try
        {
            var video = Path.Combine(folder, "sample.mp4");
            var psi = new System.Diagnostics.ProcessStartInfo(tools.Value.Ffmpeg)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("-hide_banner");
            psi.ArgumentList.Add("-nostdin");
            psi.ArgumentList.Add("-v");
            psi.ArgumentList.Add("error");
            psi.ArgumentList.Add("-y");
            psi.ArgumentList.Add("-f");
            psi.ArgumentList.Add("lavfi");
            psi.ArgumentList.Add("-i");
            psi.ArgumentList.Add("testsrc=duration=2:size=320x240:rate=10");
            psi.ArgumentList.Add("-pix_fmt");
            psi.ArgumentList.Add("yuv420p");
            psi.ArgumentList.Add(video);

            using var process = System.Diagnostics.Process.Start(psi);
            Assert.NotNull(process);
            Assert.True(process.WaitForExit(20_000));
            Assert.True(process.ExitCode == 0 && File.Exists(video), "Sample video could not be created by FFmpeg.");

            var thumbnail = HistoryThumbnails.Load(video);
            Assert.NotNull(thumbnail);
            Assert.Equal(new PixelSize(HistoryThumbnails.Size, HistoryThumbnails.Size), thumbnail.PixelSize);
            Assert.Same(thumbnail, HistoryThumbnails.Cached(video));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [AvaloniaFact]
    public void A_video_shorter_than_one_second_generates_a_thumbnail()
    {
        var tools = Flux.Engines.Media.FfmpegConverter.Locate();
        Assert.SkipUnless(tools is not null, "FFmpeg is not installed (pwsh build/fetch-engines.ps1 -Only ffmpeg)");

        var folder = Directory.CreateTempSubdirectory("flux-videoshort-").FullName;
        try
        {
            var video = Path.Combine(folder, "short.mp4");
            var psi = new System.Diagnostics.ProcessStartInfo(tools.Value.Ffmpeg)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("-hide_banner");
            psi.ArgumentList.Add("-nostdin");
            psi.ArgumentList.Add("-v");
            psi.ArgumentList.Add("error");
            psi.ArgumentList.Add("-y");
            psi.ArgumentList.Add("-f");
            psi.ArgumentList.Add("lavfi");
            psi.ArgumentList.Add("-i");
            psi.ArgumentList.Add("testsrc=duration=0.5:size=320x240:rate=10");
            psi.ArgumentList.Add("-pix_fmt");
            psi.ArgumentList.Add("yuv420p");
            psi.ArgumentList.Add(video);

            using var process = System.Diagnostics.Process.Start(psi);
            Assert.NotNull(process);
            Assert.True(process.WaitForExit(20_000));
            Assert.True(process.ExitCode == 0 && File.Exists(video), "Short sample video could not be created by FFmpeg.");

            var thumbnail = HistoryThumbnails.Load(video);
            Assert.NotNull(thumbnail);
            Assert.Equal(new PixelSize(HistoryThumbnails.Size, HistoryThumbnails.Size), thumbnail.PixelSize);
            Assert.Same(thumbnail, HistoryThumbnails.Cached(video));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static HistoryOutput Stamp(string path)
    {
        var info = new FileInfo(path);
        return new HistoryOutput { Path = path, Length = info.Length, WrittenUtc = info.LastWriteTimeUtc };
    }

    private static HistoryEntry Entry(List<string> outputs, string preset = "PNG", List<string>? sources = null) => new()
    {
        FinishedAt = DateTime.Now,
        PresetName = preset,
        State = JobState.Completed,
        Sources = sources ?? [Path.Combine(Path.GetTempPath(), "source.heic")],
        Outputs = outputs,
    };

    /// <summary>Red on the left half, blue on the right; a JPEG may carry an EXIF orientation.</summary>
    private static void WritePicture(string path, int width, int height, SKEncodedImageFormat format, int exifOrientation = 0)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Blue);
            using var red = new SKPaint { Color = SKColors.Red };
            canvas.DrawRect(0, 0, width / 2f, height, red);
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        var bytes = data.ToArray();
        if (exifOrientation != 0)
            bytes = WithExifOrientation(bytes, exifOrientation);
        File.WriteAllBytes(path, bytes);
    }

    /// <summary>A JPEG with an APP1 Exif segment holding only the orientation, right after its SOI marker.</summary>
    private static byte[] WithExifOrientation(byte[] jpeg, int orientation)
    {
        byte[] tiff =
        [
            (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8, // big-endian TIFF header, first IFD at 8
            0, 1, // one entry
            0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, (byte)orientation, 0, 0, // Orientation, SHORT, 1 value
            0, 0, 0, 0, // no next IFD
        ];
        var payload = new List<byte> { (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0 };
        payload.AddRange(tiff);
        var length = payload.Count + 2;
        return [.. jpeg[..2], 0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. payload, .. jpeg[2..]];
    }

    private static (byte R, byte G, byte B) Pixel(Bitmap bitmap, int x, int y)
    {
        var buffer = new byte[4];
        var native = System.Runtime.InteropServices.Marshal.AllocHGlobal(4);
        try
        {
            bitmap.CopyPixels(new PixelRect(x, y, 1, 1), native, 4, 4);
            System.Runtime.InteropServices.Marshal.Copy(native, buffer, 0, 4);
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FreeHGlobal(native);
        }
        return bitmap.Format == PixelFormat.Rgba8888 ? (buffer[0], buffer[1], buffer[2]) : (buffer[2], buffer[1], buffer[0]);
    }

    private static void AssertMostly((byte R, byte G, byte B) pixel, bool red)
    {
        if (red)
            Assert.True(pixel.R > 180 && pixel.B < 80, $"expected red, got {pixel}");
        else
            Assert.True(pixel.B > 180 && pixel.R < 80, $"expected blue, got {pixel}");
    }

    private sealed class OpeningPlatform(bool openWith) : IPlatformServices
    {
        public List<string> Opened { get; } = [];
        public List<string> OpenedWith { get; } = [];
        public List<string> Trashed { get; } = [];
        public TrashRefusal? Refuse { get; set; }

        /// <summary>Refuses only this path, when set.</summary>
        public string? RefuseOnly { get; set; }

        public TrashRefusal? MoveToTrash(string path)
        {
            if (Refuse is not null && (RefuseOnly is null || RefuseOnly == path))
                return Refuse;
            File.Delete(path);
            Trashed.Add(path);
            return null;
        }

        public bool SupportsOpenWith => openWith;
        public void OpenFile(string path) => Opened.Add(path);
        public void OpenWith(string path) => OpenedWith.Add(path);
        public bool IsFileManagerAt(int x, int y) => false;
        public string? ProcessNameAt(int x, int y) => null;
        public IReadOnlyList<string> GetFileManagerSelection() => [];
        public int SystemDragThreshold => 4;
        public bool PrefersReducedMotion => false;
        public void SetStartWithSystem(bool enabled, string executablePath) { }
        public void RevealInFileManager(string path) { }
        public void RaiseTopmost(nint windowHandle) { }
    }
}
