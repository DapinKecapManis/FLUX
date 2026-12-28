// make-tar.cs <folder> <output.tar.gz>: packs a folder with Unix permissions, so a Linux or macOS app built on
// Windows can still be started after unpacking.
using System.Formats.Tar;
using System.IO.Compression;

var root = Path.GetFullPath(args[0]);
using var gzip = new GZipStream(File.Create(args[1]), CompressionLevel.Optimal);
using var tar = new TarWriter(gzip, TarEntryFormat.Pax);
const UnixFileMode Executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
    | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;
foreach (var path in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
{
    using var data = File.OpenRead(path);
    var entry = new PaxTarEntry(TarEntryType.RegularFile, Path.GetRelativePath(root, path).Replace('\\', '/'))
    {
        DataStream = data,
        Mode = Executable,
    };
    tar.WriteEntry(entry);
}
