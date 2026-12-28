// Exercises generated Linux/macOS entries in isolated directories without changing the real user profile.

using System.Xml.Linq;
using Flux.Platform.Linux;
using Flux.Platform.MacOS;

namespace Flux.Platform.Tests;

public sealed class UnixPortableIntegrationTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("flux-portable-integration-").FullName;
    private const string Executable = "/opt/Flux's portable % $ copy/Flux";
    private const string Other = "/opt/Installed Flux/Flux";


    [Fact]
    public void Linux_malformed_actions_and_launchers_with_multiple_commands_are_preserved()
    {
        var config = Path.Combine(_root, "config");
        var data = Path.Combine(_root, "data");
        var normal = new LinuxDesktopIntegration(config);
        normal.SetAutostart(true, Executable);
        var startup = Path.Combine(config, "autostart", "flux.desktop");
        File.AppendAllText(startup, "Exec=\"/opt/Other/Flux\" --background\n");
        var thunar = Path.Combine(config, "Thunar", "uca.xml");
        Directory.CreateDirectory(Path.GetDirectoryName(thunar)!);
        File.WriteAllText(thunar, "<actions><broken");
        var cleanup = new LinuxPortableIntegration(config, data);
        Assert.False(cleanup.HasOwnedEntries(Executable));
        cleanup.RemoveOwnedEntries(Executable);
        Assert.True(File.Exists(startup));
        Assert.Equal("<actions><broken", File.ReadAllText(thunar));
    }

    [Fact]
    public void Linux_portable_paths_that_cannot_be_registered_do_not_break_first_start()
    {
        var cleanup = new LinuxPortableIntegration(Path.Combine(_root, "config"), Path.Combine(_root, "data"));
        Assert.False(cleanup.HasOwnedEntries("/opt/portable=copy/Flux"));
        cleanup.RemoveOwnedEntries("/opt/portable=copy/Flux");
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Mac_cleanup_preserves_entries_for_other_executables(bool ownAgent, bool ownWorkflow)
    {
        var agent = Write("Library/LaunchAgents/com.flux.app.plist", MacOSIntegrationFiles.LaunchAgent(ownAgent ? Executable : Other));
        var workflow = WriteWorkflow(ownWorkflow ? Executable : Other);
        var sharedPreferences = Write("Library/Preferences/pbs.plist", "shared Finder service preferences");
        var cleanup = new MacOSPortableIntegration(Path.Combine(_root, "Library"));
        Assert.Equal(ownAgent || ownWorkflow, cleanup.HasOwnedEntries(Executable));
        cleanup.RemoveOwnedEntries(Executable);
        Assert.False(cleanup.HasOwnedEntries(Executable));
        Assert.Equal(!ownAgent, File.Exists(agent));
        Assert.Equal(!ownWorkflow, File.Exists(workflow));
        Assert.Equal("shared Finder service preferences", File.ReadAllText(sharedPreferences));
        cleanup.RemoveOwnedEntries(Executable);
    }

    [Fact]
    public void Mac_bundle_workflow_is_matched_using_its_exact_quoted_open_command()
    {
        const string executable = "/Users/a & b/Portable 'copy'/Flux.app/Contents/MacOS/Flux";
        var workflow = WriteWorkflow(executable);
        var cleanup = new MacOSPortableIntegration(Path.Combine(_root, "Library"));
        Assert.False(cleanup.HasOwnedEntries(executable + ".old"));
        Assert.True(cleanup.HasOwnedEntries(executable));
        cleanup.RemoveOwnedEntries(executable);
        Assert.False(File.Exists(workflow));
    }

    [Fact]
    public void Mac_does_not_match_an_executable_passed_as_an_argument_to_another_program()
    {
        Write("Library/LaunchAgents/com.flux.app.plist", MacOSIntegrationFiles.LaunchAgent(Other).Replace("--background", Executable));
        Write("Library/Services/Flux.workflow/Contents/document.wflow", "not a property list");
        var cleanup = new MacOSPortableIntegration(Path.Combine(_root, "Library"));
        Assert.False(cleanup.HasOwnedEntries(Executable));
        cleanup.RemoveOwnedEntries(Executable);
        Assert.True(File.Exists(Path.Combine(_root, "Library/LaunchAgents/com.flux.app.plist")));
    }

    [Fact]
    public void Mac_workflows_with_actions_for_more_than_one_copy_are_preserved()
    {
        var path = WriteWorkflow(Executable);
        var document = XDocument.Load(path);
        document.Root!.Element("dict")!.Add(new XElement("dict", new XElement("key", "COMMAND_STRING"),
            new XElement("string", MacOSPortableIntegration.ConversionCommand(Other))));
        document.Save(path);
        var cleanup = new MacOSPortableIntegration(Path.Combine(_root, "Library"));
        Assert.False(cleanup.HasOwnedEntries(Executable));
        cleanup.RemoveOwnedEntries(Executable);
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void Unix_cleanup_does_not_follow_linked_entries_or_delete_linked_workflow_contents()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Unix symbolic links.");
        var original = Write("original.plist", MacOSIntegrationFiles.LaunchAgent(Executable));
        var agent = Path.Combine(_root, "Library/LaunchAgents/com.flux.app.plist");
        Directory.CreateDirectory(Path.GetDirectoryName(agent)!);
        File.CreateSymbolicLink(agent, original);
        var cleanup = new MacOSPortableIntegration(Path.Combine(_root, "Library"));
        Assert.False(cleanup.HasOwnedEntries(Executable));
        cleanup.RemoveOwnedEntries(Executable);
        Assert.True(File.Exists(original));
        var workflow = WriteWorkflow(Executable);
        File.CreateSymbolicLink(Path.Combine(Path.GetDirectoryName(workflow)!, "linked"), original);
        Assert.Throws<IOException>(() => cleanup.RemoveOwnedEntries(Executable));
        Assert.True(File.Exists(workflow));
        Assert.True(File.Exists(original));
        var config = Path.Combine(_root, "config");
        var data = Path.Combine(_root, "data");
        var desktop = Write("original.desktop", $"[Desktop Entry]\nExec={LinuxDesktopIntegration.DesktopArgument(Executable)} --background\n");
        var startup = Path.Combine(config, "autostart", "flux.desktop");
        Directory.CreateDirectory(Path.GetDirectoryName(startup)!);
        File.CreateSymbolicLink(startup, desktop);
        new LinuxPortableIntegration(config, data).RemoveOwnedEntries(Executable);
        Assert.True(File.Exists(startup));
        Assert.True(File.Exists(desktop));
    }

    private string WriteWorkflow(string executable) => Write("Library/Services/Flux.workflow/Contents/document.wflow",
        new XDocument(new XElement("plist", new XElement("dict", new XElement("key", "COMMAND_STRING"),
            new XElement("string", MacOSPortableIntegration.ConversionCommand(executable))))).ToString());

    private string Write(string relative, string contents)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, contents);
        return path;
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
