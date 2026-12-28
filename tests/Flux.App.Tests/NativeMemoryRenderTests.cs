// The UI's Skia rendering and the idle memory trim at the same time. The crop canvas swaps its preview and disposes
// the old one (as the crop overlay does), the donut redraws, and each frame is captured and encoded as PNG, while
// another thread runs MemoryTrimmer.Trim (engine caches released, every generation collected, finalizers run, working
// set trimmed) with compacting collections in between. Native code left with a pointer into moved or freed memory
// crashes the test host. FLUX_STRESS_SECONDS runs it longer.

using System.Runtime;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Flux.App.Controls;
using Flux.App.Services;
using ImageMagick;
using Microsoft.Extensions.Logging.Abstractions;

namespace Flux.App.Tests;

public class NativeMemoryRenderTests
{
    private static TimeSpan Duration =>
        TimeSpan.FromSeconds(int.TryParse(Environment.GetEnvironmentVariable("FLUX_STRESS_SECONDS"), out var s) && s > 0 ? s : 5);

}
