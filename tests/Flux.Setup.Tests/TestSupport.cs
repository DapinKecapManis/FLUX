using Avalonia;
using Avalonia.Headless;
using Flux.App;
using Flux.Setup.Installation;
using Flux.Setup.Platform;

[assembly: AvaloniaTestApplication(typeof(Flux.Setup.Tests.TestAppBuilder))]
// One application for all tests, like Flux.App.Tests.
[assembly: AvaloniaTestIsolation(AvaloniaTestIsolationLevel.PerAssembly)]

namespace Flux.Setup.Tests;

/// <summary>Headless Avalonia with real Skia rendering, so the pages can be captured.</summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHarfBuzz()
            .ConfigureFonts(fonts => fonts.AddFontCollection(new SystemUiFontCollection()))
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

/// <summary>A scratch folder that goes away with the test.</summary>
public sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "flux-setup-tests", Guid.NewGuid().ToString("N")[..10]);
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string Sub(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    /// <summary>Writes a file (and its folder) below the scratch folder; returns its full path.</summary>
    public string Write(string relative, string content = "x")
    {
        var path = Sub(relative);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}

/// <summary>Records what Setup asks Windows to do; never touches the PC.</summary>
public sealed class FakeSystem : ISetupSystem
{
    public List<string> Calls { get; } = [];
    public List<RunningProgram> Running { get; } = [];
    public Func<string, string, int> Run { get; set; } = (_, _) => 0;
    public Action<string>? OnCreateShortcut { get; set; }

    /// <summary>Programs stay in <see cref="Running"/> when killed (not ours to end).</summary>
    public bool CantBeEnded { get; set; }

    /// <summary>A Flux runs whose path can't be read.</summary>
    public bool OutOfSight { get; set; }

    /// <summary>Windows refuses to schedule deletions for the next restart (always without administrator rights).</summary>
    public bool RestartListRefuses { get; set; }

    public void CreateShortcut(string path, string target, string workingFolder, string description)
    {
        Calls.Add($"shortcut {path} -> {target}");
        OnCreateShortcut?.Invoke(path);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, target);
    }

    public void BroadcastEnvironmentChange() => Calls.Add("broadcast");

    public int RunAndWait(string executable, string arguments, TimeSpan timeout)
    {
        Calls.Add($"run {System.IO.Path.GetFileName(executable)} {arguments}");
        return Run(executable, arguments);
    }

    public int RunAsSignedInUser(string executable, string arguments, TimeSpan timeout)
    {
        Calls.Add($"run-as-user {System.IO.Path.GetFileName(executable)} {arguments}");
        return Run(executable, arguments);
    }

    public IReadOnlyList<RunningProgram> ProgramsIn(string folder) =>
        Running.Where(p => p.Path.StartsWith(folder, StringComparison.OrdinalIgnoreCase)).ToList();

    public bool RunsOutOfSight(string programName) => OutOfSight;

    public void Kill(int processId)
    {
        Calls.Add($"kill {processId}");
        if (!CantBeEnded)
            Running.RemoveAll(p => p.Id == processId);
    }

    public bool DeleteAtRestart(string path)
    {
        Calls.Add($"delete-at-restart {path}");
        return !RestartListRefuses;
    }
}

/// <summary>A Setup.exe with a payload, a registry and a PC of its own, all in a scratch folder.</summary>
public sealed class SetupBench : IDisposable
{
    private readonly TempFolder _temp = new();

    public SetupBench(string version = "2.0.0", Action<TempFolder, string>? app = null)
    {
        Paths = SetupPaths.Sandbox(_temp.Sub("pc"));
        Directory.CreateDirectory(Paths.Temp);
        AppFolder = _temp.Sub("app");
        WriteApp(app);
        SetupExe = MakeSetup(version);
        Context = new SetupContext(Registry, System, Paths, Log);
    }

    public SetupPaths Paths { get; }
    public MemoryRegistry Registry { get; } = new();
    public FakeSystem System { get; } = new();
    public SetupLog Log { get; } = new(null);
    public SetupContext Context { get; }
    public string AppFolder { get; }
    public string SetupExe { get; private set; }
    public TempFolder Temp => _temp;

    public string InstallFolder => Paths.DefaultInstallFolder(InstallScope.Machine);

    /// <summary>The published app: FLUX.exe, the "flux" command, an engine and a few more files.</summary>
    private void WriteApp(Action<TempFolder, string>? app)
    {
        _temp.Write(@"app\FLUX.exe", "Flux 2");
        _temp.Write(@"app\Flux.dll", new string('a', 20_000));
        _temp.Write(@"app\cli\flux.cmd", "@\"%~dp0..\\flux-cli.exe\" %*");
        _temp.Write(@"app\flux-cli.exe", "cli");
        _temp.Write(@"app\engines\rhwp\rhwp.exe", "rhwp");
        _temp.Write(@"app\FluxExplorerMenu.dll", "menu");
        _temp.Write(@"app\FluxExplorerMenu.msix", "package");
        app?.Invoke(_temp, AppFolder);
    }

    /// <summary>Packs the app behind a stand-in Setup program (any bytes do: only the payload is read).</summary>
    public string MakeSetup(string version)
    {
        var program = _temp.Write("program.exe", "MZ stand-in for the Setup program " + new string('p', 3000));
        var output = _temp.Sub($"Flux-{version}-win-Setup.exe");
        Flux.Setup.Payload.SetupPayload.Write(program, AppFolder, output, version,
            [new Flux.Setup.Payload.EngineOffer("pandoc", ["pandoc"], 42_000_000, 236_000_000, true)], ".flux-component", fast: true);
        return SetupExe = output;
    }

    public InstallChoices Choices(SetupTasks? tasks = null) =>
        new(InstallFolder, InstallScope.Machine, tasks ?? SetupTasks.Defaults, ["pandoc"], "en");

    public InstallResult Install(InstallChoices? choices = null, PreviousInstall? previous = null)
    {
        using var payload = Flux.Setup.Payload.SetupPayload.Open(SetupExe)!;
        return new Installer(Context, payload).Run(choices ?? Choices(), previous ?? PreviousInstall.Find(Registry, InstallScope.Machine));
    }

    public void Dispose() => _temp.Dispose();
}
