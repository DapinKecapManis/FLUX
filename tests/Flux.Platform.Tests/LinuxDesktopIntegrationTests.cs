using System.Xml.Linq;
using Flux.Core.Settings;
using Flux.Platform.Linux;

namespace Flux.Platform.Tests;

public sealed class LinuxDesktopIntegrationTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "Flux.Platform.Tests", Guid.NewGuid().ToString("N"));



    [Fact]
    public void AutostartEscapesLineBreaksAndKeepsTheExecutableAsOneArgument()
    {
        var integration = new LinuxDesktopIntegration(_root);
        integration.SetAutostart(true, "/opt/Flux test/Flux.App");
        var path = Path.Combine(_root, "autostart", "flux.desktop");
        Assert.Contains("Exec=\"/opt/Flux test/Flux.App\" --background\n", File.ReadAllText(path));
        Assert.Throws<ArgumentException>(() => integration.SetAutostart(true, "/opt/Flux\nExec=bad"));
        Assert.Contains("Exec=\"/opt/Flux test/Flux.App\" --background\n", File.ReadAllText(path));
        integration.SetAutostart(false, "");
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void DesktopArgumentsEscapeBothDesktopParsingLayers()
    {
        Assert.Equal("\"/tmp/a\\\\\"b\\\\$c\\\\`d\\\\\\\\e%%f\"",
            LinuxDesktopIntegration.DesktopArgument("/tmp/a\"b$c`d\\e%f"));
        Assert.Equal("'/tmp/a'\\''b $c'", LinuxDesktopIntegration.ShellArgument("/tmp/a'b $c"));
        Assert.Equal("label\\nExec=bad", LinuxDesktopIntegration.DesktopValue("label\nExec=bad"));
    }

    [Fact]
    public void ShortcutUpdatePreservesOthersAndIsIdempotent()
    {
        const string original = "; other comment\n(gtk_accel_path \"<Actions>/ThunarWindow/open\" \"<Control>o\")\n";
        var updated = LinuxDesktopIntegration.UpdateThunarShortcut(original, "<Control><Alt>space");
        Assert.StartsWith(original, updated);
        Assert.Contains("\"<Control><Alt>space\")\n", updated);
        Assert.Equal(updated, LinuxDesktopIntegration.UpdateThunarShortcut(updated, "<Control><Alt>space"));
        Assert.Equal(original, LinuxDesktopIntegration.UpdateThunarShortcut(updated, null));
        Assert.Throws<InvalidOperationException>(() => LinuxDesktopIntegration.UpdateThunarShortcut(original, "<Primary>o"));
        Assert.Throws<InvalidOperationException>(() => LinuxDesktopIntegration.UpdateThunarShortcut(
            original.Replace("<Control>o", "<Alt><Control>space", StringComparison.Ordinal), "<Control><Alt>space"));
        Assert.Throws<ArgumentException>(() => LinuxDesktopIntegration.UpdateThunarShortcut(original, "space\")\n(bad)"));
    }

    [Theory]
    [InlineData("Backslash", "backslash")]
    [InlineData("BackSlash", "backslash")]
    [InlineData("NumPad0", "KP_0")]
    [InlineData("NumPad7", "KP_7")]
    [InlineData("NumPad9", "KP_9")]
    [InlineData("PrintScreen", "Print")]
    [InlineData("Pause", "Pause")]
    [InlineData("PageDown", "Page_Down")]
    [InlineData("Space", "space")]
    public void RecordedKeysHaveGtkAccelerators(string recorded, string expected)
    {
        var gesture = new TriggerGesture
        {
            Kind = TriggerKind.KeyChord,
            Modifiers = ModifierKeys.Ctrl | ModifierKeys.Alt,
            Key = recorded,
        };
        var accelerator = LinuxDesktopIntegration.ToThunarAccelerator(gesture);
        Assert.Equal("<Control><Alt>" + expected, accelerator);
        var contents = LinuxDesktopIntegration.UpdateThunarShortcut("", accelerator);
        Assert.Contains("\"" + accelerator + "\"", contents);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}
