using System.Runtime.Versioning;
using Flux.Platform.Windows;
using Microsoft.Win32;

namespace Flux.Platform.Tests;

[SupportedOSPlatform("windows")]
public sealed class PortableIntegrationTests
{
    [Theory]
    [InlineData("\"C:\\Portable Flux\\FLUX.exe\" --background", true)]
    [InlineData("\"C:\\Other\\FLUX.exe\" --background", false)]
    [InlineData("\"C:\\Portable Flux\\FLUX.exe.old\" --background", false)]
    [InlineData("\"C:\\Other\\launcher.exe\" \"C:\\Portable Flux\\FLUX.exe\"", false)]
    [InlineData("FLUX.exe --background", false)]
    [InlineData("\"C:\\Portable Flux\\FLUX.exe", false)]
    public void Ownership_requires_the_exact_executable_as_the_command_target(string command, bool expected)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows paths.");
        Assert.Equal(expected, PortableIntegration.CommandTargets(command, @"C:\Portable Flux\FLUX.exe"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Cleanup_removes_only_owned_entries_in_an_isolated_registry_tree(bool owned)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows registry.");
        var path = @"Software\Flux.PortableTests\" + Guid.NewGuid().ToString("N");
        try
        {
            using var root = Registry.CurrentUser.CreateSubKey(path);
            using var run = root.CreateSubKey(PortableIntegration.RunKey);
            var executable = @"C:\Portable Flux\FLUX.exe";
            var target = owned ? executable : @"C:\Installed\FLUX.exe";
            run.SetValue("Flux", $"\"{target}\" --background");
            run.SetValue("OtherApp", "keep");
            Assert.Equal(owned, PortableIntegration.HasRegistryEntries(root, executable));
            PortableIntegration.RemoveRegistryEntries(root, executable);
            Assert.Equal(owned ? null : $"\"{target}\" --background", run.GetValue("Flux"));
            Assert.Equal("keep", run.GetValue("OtherApp"));
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(path, false); }
    }


    [Fact]
    public void Clean_with_flux_is_offered_for_every_picture_kind_and_pdf()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "The Explorer verb is Windows only.");
        var appliesTo = WindowsPlatformServices.CleanAppliesTo();
        foreach (var extension in new[] { "jpg", "png", "heic", "avif", "psd", "webp", "pdf" })
            Assert.Contains($"System.FileExtension:=.{extension} ", appliesTo + " ");
        Assert.DoesNotContain("System.FileExtension:=.docx", appliesTo);
    }
}
