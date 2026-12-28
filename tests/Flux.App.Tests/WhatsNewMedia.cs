namespace Flux.App.Tests;

/// <summary>Finds the repository root for tests that read source files.</summary>
internal static class WhatsNewMedia
{
    internal static string RepositoryRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Flux.slnx")))
                dir = dir.Parent;
            return dir!.FullName;
        }
    }
}
