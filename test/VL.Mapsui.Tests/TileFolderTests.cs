using System;
using System.IO;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;

using VLPath = VL.Lib.IO.Path;

namespace VL.Mapsui.Tests;

/// <summary>
/// TileFolder as a frame loop: what it builds, what it refuses, and that it never writes to disk.
/// </summary>
public class TileFolderTests : IDisposable
{
    readonly ITestOutputHelper _out;
    readonly string _root = Path.Combine(Path.GetTempPath(), "vl-mapsui-tilefolder-" + Guid.NewGuid().ToString("N"));
    public TileFolderTests(ITestOutputHelper output) => _out = output;
    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }

    [Fact]
    public void A_hundred_frames_build_one_layer_and_Status_names_the_levels()
    {
        TileFolderFacts.Level1(_root);
        var node = new TileFolderNode();
        global::Mapsui.Layers.ILayer? first = null;
        string status = "";
        for (int i = 0; i < 100; i++)
        {
            var layer = node.Update(out status, new VLPath(_root));
            first ??= layer;
            Assert.Same(first, layer);
        }
        _out.WriteLine(status);
        Assert.Equal(1, node.LayersBuilt);
        Assert.StartsWith("zoom 1 from ", status);
    }

    [Fact]
    public void It_draws_the_folder_and_TMS_turns_it_upside_down()
    {
        TileFolderFacts.Level1(_root);
        var node = new TileFolderNode();
        var (n, s) = TileFolderFacts.NorthSouth(node.Update(out _, new VLPath(_root))!, 1);
        var (tn, ts) = TileFolderFacts.NorthSouth(node.Update(out _, new VLPath(_root), tms: true)!, 1);

        _out.WriteLine($"xyz {n}/{s}, tms {tn}/{ts}");
        Assert.Equal(SKColors.Red, n);
        Assert.Equal(SKColors.Blue, s);
        Assert.Equal(SKColors.Blue, tn);
        Assert.Equal(SKColors.Red, ts);
        Assert.Equal(2, node.LayersBuilt);
    }

    [Fact]
    public void A_missing_folder_is_refused_by_name_and_NOT_created()
    {
        var missing = Path.Combine(_root, "typo");
        var node = new TileFolderNode();
        Assert.Null(node.Update(out var status, new VLPath(missing)));
        _out.WriteLine(status);
        Assert.Contains("does not exist", status);
        Assert.False(Directory.Exists(missing));
    }

    [Fact]
    public void Unconnected_a_file_a_folder_without_levels_and_the_wrong_format_each_say_why()
    {
        Directory.CreateDirectory(_root);
        var node = new TileFolderNode();

        Assert.Null(node.Update(out var none));
        Assert.Equal("nothing drawn: connect a Path to a folder of tiles", none);

        var file = Path.Combine(_root, "a.png");
        File.WriteAllBytes(file, TileFolderFacts.Solid(SKColors.Red));
        Assert.Null(node.Update(out var isFile, new VLPath(file)));
        Assert.Contains("is a file", isFile);

        Assert.Null(node.Update(out var empty, new VLPath(_root)));
        Assert.Contains("no zoom level folders", empty);

        TileFolderFacts.Level1(_root);
        Assert.Null(node.Update(out var wrong, new VLPath(_root), format: "jpg"));
        Assert.Equal("nothing drawn: the tiles are .png files and Format is jpg", wrong);

        Assert.NotNull(node.Update(out var ok, new VLPath(_root), format: ".PNG"));
        _out.WriteLine($"{none} | {isFile} | {empty} | {wrong} | {ok}");
    }

    [Fact]
    public void Enabled_off_hides_the_layer_without_rebuilding_it()
    {
        TileFolderFacts.Level1(_root);
        var node = new TileFolderNode();
        var on = node.Update(out _, new VLPath(_root))!;
        var off = node.Update(out _, new VLPath(_root), enabled: false)!;
        Assert.Same(on, off);
        Assert.False(off.Enabled);
        Assert.Equal(1, node.LayersBuilt);
    }

    [Fact]
    public void Nothing_is_written_into_the_folder()
    {
        TileFolderFacts.Level1(_root);
        var before = Directory.GetFileSystemEntries(_root, "*", SearchOption.AllDirectories).Length;
        var node = new TileFolderNode();
        TileFolderFacts.NorthSouth(node.Update(out _, new VLPath(_root))!, 1);
        TileFolderFacts.NorthSouth(node.Update(out _, new VLPath(_root))!, 0);   // a level the folder lacks
        var after = Directory.GetFileSystemEntries(_root, "*", SearchOption.AllDirectories).Length;
        Assert.Equal(before, after);
    }
}
