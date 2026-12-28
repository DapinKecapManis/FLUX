using System.Reflection;
using Avalonia.Platform.Storage;

namespace Flux.App.Tests;

/// <summary>
/// What Avalonia gives for a Windows virtual file: a storage file with no local path (with <c>local</c>, a file on
/// disk). Avalonia's storage interfaces can't be implemented by hand, so a proxy answers for one.
/// </summary>
public class VirtualFile : DispatchProxy
{
    private string _name = "";
    private byte[] _contents = [];
    private string? _local;

    public bool Disposed { get; private set; }

    public IStorageFile Item { get; private set; } = null!;

    public static VirtualFile Create(string name, byte[] contents, string? local = null)
    {
        var item = DispatchProxy.Create<IStorageFile, VirtualFile>();
        var file = (VirtualFile)(object)item;
        (file._name, file._contents, file._local, file.Item) = (name, contents, local, item);
        return file;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? args) => method?.Name switch
    {
        "get_Name" => _name,
        "get_Path" => _local is null ? new Uri($"virtual-file:///{Uri.EscapeDataString(_name)}") : new Uri(_local),
        "get_CanBookmark" => false,
        "OpenReadAsync" => Task.FromResult<Stream>(new MemoryStream(_contents, writable: false)),
        "GetBasicPropertiesAsync" => Task.FromResult(new StorageItemProperties((ulong)_contents.Length)),
        "Dispose" => Dispose(),
        _ => throw new NotSupportedException(method?.Name),
    };

    private object? Dispose()
    {
        Disposed = true;
        return null;
    }
}
