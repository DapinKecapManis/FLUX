// Label fitting and validation are independent of the host filesystem and the image writer.
using System.Text.Json;
using Flux.Core.Presets;
using Flux.Core.Settings;

namespace Flux.Core.Tests;

public sealed class IsoVolumeLabelTests
{
    [Theory]
    [InlineData("my photos", IsoFileSystem.Joliet, "my photos")]
    [InlineData("照片", IsoFileSystem.Joliet, "照片")]
    [InlineData("__", IsoFileSystem.Joliet, "__")]
    [InlineData("abcdefghijklmnopq", IsoFileSystem.Joliet, "abcdefghijklmnop")]
    [InlineData("Flux-ISO-Label-1492-Test1-win", IsoFileSystem.Joliet, "Flux-ISO-Label-")]
    [InlineData("😀", IsoFileSystem.Joliet, "FLUX")]
    [InlineData("照片", IsoFileSystem.Udf201, "照片")]
    [InlineData("  ", IsoFileSystem.Udf201, "FLUX")]
    [InlineData("abcdefghijklmn text字", IsoFileSystem.Udf201, "abcdefghijklmn")]
    public void Automatic_names_fit_the_selected_filesystem(string input, IsoFileSystem filesystem, string expected)
    {
        var label = IsoVolumeLabels.FromName(input, filesystem);
        Assert.Equal(expected, label);
        Assert.Null(IsoVolumeLabels.ErrorKey(label, filesystem));
    }

    [Theory]
    [InlineData("", IsoFileSystem.Joliet, true)]
    [InlineData("ABCDEFGHIJKLMNOP", IsoFileSystem.Joliet, true)]
    [InlineData("ABCDEFGHIJKLMNOPQ", IsoFileSystem.Joliet, false)]
    [InlineData("lower", IsoFileSystem.Joliet, true)]
    [InlineData("MY DISC", IsoFileSystem.Joliet, true)]
    [InlineData("é", IsoFileSystem.Joliet, true)]
    [InlineData("a/b", IsoFileSystem.Joliet, false)]
    [InlineData("😀", IsoFileSystem.Joliet, false)]
    [InlineData("My disc", IsoFileSystem.Udf201, true)]
    [InlineData(" data", IsoFileSystem.Udf201, false)]
    [InlineData("data ", IsoFileSystem.Udf201, false)]
    [InlineData("a\0b", IsoFileSystem.Udf201, false)]
    public void Explicit_labels_are_accepted_or_refused_without_changes(string label, IsoFileSystem filesystem, bool valid) =>
        Assert.Equal(valid, IsoVolumeLabels.ErrorKey(label, filesystem) is null);

    [Fact]
    public void Udf_field_limits_use_encoded_bytes_and_keep_surrogate_pairs()
    {
        Assert.Null(IsoVolumeLabels.ErrorKey(new string('é', 30), IsoFileSystem.Udf201));
        Assert.NotNull(IsoVolumeLabels.ErrorKey(new string('é', 31), IsoFileSystem.Udf201));
        Assert.Null(IsoVolumeLabels.ErrorKey(new string('字', 15), IsoFileSystem.Udf201));
        Assert.NotNull(IsoVolumeLabels.ErrorKey(new string('字', 16), IsoFileSystem.Udf201));
        Assert.NotNull(IsoVolumeLabels.ErrorKey(new string((char)0xd800, 1), IsoFileSystem.Udf201));
        var fitted = IsoVolumeLabels.FromName(new string('a', 14) + "😀", IsoFileSystem.Udf201);
        Assert.Equal(new string('a', 14), fitted);
        Assert.Null(IsoVolumeLabels.ErrorKey(fitted, IsoFileSystem.Udf201));
    }

    [Fact]
    public void Label_survives_json_clone_and_old_presets_need_no_migration()
    {
        var old = JsonSerializer.Deserialize("{\"targetFormat\":\"iso\"}", FluxJsonContext.Default.Preset)!;
        Assert.Equal("", old.Archive.IsoVolumeLabel);
        Assert.False(old.Archive.AskIsoVolumeLabel);
        old.Archive.IsoVolumeLabel = "MY_DISC";
        old.Archive.AskIsoVolumeLabel = true;
        var copy = old.Clone();
        var json = JsonSerializer.Serialize(copy, FluxJsonContext.Default.Preset);
        Assert.Equal("MY_DISC", JsonSerializer.Deserialize(json, FluxJsonContext.Default.Preset)!.Archive.IsoVolumeLabel);
        Assert.True(JsonSerializer.Deserialize(json, FluxJsonContext.Default.Preset)!.Archive.AskIsoVolumeLabel);
        copy.Archive.AskIsoVolumeLabel = false;
        Assert.True(old.Archive.AskIsoVolumeLabel);
    }

}
