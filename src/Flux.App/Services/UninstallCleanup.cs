// Removes per-user integration and downloaded engines after Flux exits. User settings remain for reinstalling.

using Flux.Core.Platform;
using Flux.Core.Settings;
using Flux.Platform.Linux;
using Flux.Platform.MacOS;
using Flux.Platform.Windows;

namespace Flux.App.Services;

internal static class UninstallCleanup
{
    public static bool Run()
    {
        IPlatformServices platform = OperatingSystem.IsWindows() ? new WindowsPlatformServices()
            : OperatingSystem.IsMacOS() ? new MacOSPlatformServices()
            : OperatingSystem.IsLinux() ? new LinuxPlatformServices() : new NullPlatformServices();
        var succeeded = true;
        // A copy with its own data folder (FLUX_DATA_DIR) never registered anything: only its engines go.
        var integrated = UserDataStore.OverrideDirectory is null;
        if (PortableMode.IsEnabled && Environment.ProcessPath is { } executable)
            Clean(() => PortableIntegrationCleanup.RemoveOwnedEntriesAsync(executable).GetAwaiter().GetResult());
        if (integrated)
        {
            Clean(() => platform.SetStartWithSystem(false, ""));
        }
        if (integrated && OperatingSystem.IsLinux() && platform is LinuxPlatformServices linux)
            Clean(() => linux.SetThunarShortcut(null));
        if (succeeded)
        {
            Clean(() =>
            {
                Flux.Engines.Infrastructure.EngineInstaller.DeleteFolder(Flux.Engines.Infrastructure.EngineEnvironment.DownloadRoot);
            });
        }
        return succeeded;

        void Clean(Action action)
        {
            try { action(); }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                succeeded = false;
                Console.Error.WriteLine(ex.Message);
            }
        }
    }
}
