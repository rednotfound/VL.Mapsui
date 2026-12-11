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
    public void A_hundred_frames_build_one_layer_and_the_levels_come_out()
    {
        TileFolderFacts.Level1(_root);
        var node = new TileFolderNode();
        global::Mapsui.Layers.ILayer? first = null;
        int min = -1, max = -1;
        string status = "x";
        for (int i = 0; i < 100; i++)
        {
            var layer = node.Update(out min, out max, out _, out status, new VLPath(_root));
            first ??= layer;
            Assert.Same(first, layer);
        }
        Assert.Equal(1, node.LayersBuilt);
        Assert.Equal((1, 1), (min, max));
        Assert.Equal("", status);
    }

    [Fact]
    public void It_draws_the_folder_and_TMS_turns_it_upside_down()
    {
        TileFolderFacts.Level1(_root);
        var node = new TileFolderNode();
        var (n, s) = TileFolderFacts.NorthSouth(node.Update(out _, out _, out _, out _, new VLPath(_root))!, 1);
        var (tn, ts) = TileFolderFacts.NorthSouth(node.Update(out _, out _, out _, out _, new VLPath(_root), tms: true)!, 1);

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
        Assert.Null(node.Update(out _, out _, out var success, out var status, new VLPath(missing)));
        Assert.False(success);
        Assert.Equal("folder not found: typo", status);
        Assert.False(Directory.Exists(missing));
    }

    [Fact]
    public void Unconnected_a_file_a_folder_without_levels_and_the_wrong_format_each_say_why()
    {
        Directory.CreateDirectory(_root);
        var node = new TileFolderNode();

        Assert.Null(node.Update(out _, out _, out var noneOk, out var none));
        Assert.True(noneOk);            // nothing connected is no failure
        Assert.Equal("", none);

        var file = Path.Combine(_root, "a.png");
        File.WriteAllBytes(file, TileFolderFacts.Solid(SKColors.Red));
        Assert.Null(node.Update(out _, out _, out _, out var isFile, new VLPath(file)));
        Assert.Equal("a.png is a file, not a folder", isFile);

        Assert.Null(node.Update(out _, out _, out _, out var empty, new VLPath(_root)));
        Assert.Equal($"no zoom level folders in {Path.GetFileName(_root)}", empty);

        // level folders without a tile in them
        Directory.CreateDirectory(Path.Combine(_root, "3", "1"));
        Assert.Null(node.Update(out _, out _, out _, out var wrong, new VLPath(_root)));
        Assert.Equal($"no tiles in {Path.GetFileName(_root)}", wrong);
        Directory.Delete(Path.Combine(_root, "3"), true);

        TileFolderFacts.Level1(_root);
        Assert.NotNull(node.Update(out _, out _, out _, out var ok, new VLPath(_root)));
        Assert.Equal("", ok);
        _out.WriteLine($"{none} | {isFile} | {empty} | {wrong} | {ok}");
    }

    [Fact]
    public void Enabled_off_hides_the_layer_without_rebuilding_it()
    {
        TileFolderFacts.Level1(_root);
        var node = new TileFolderNode();
        var on = node.Update(out _, out _, out _, out _, new VLPath(_root))!;
        var off = node.Update(out _, out _, out _, out _, new VLPath(_root), enabled: false)!;
        Assert.Same(on, off);
        Assert.False(off.Enabled);
        Assert.Equal(1, node.LayersBuilt);
    }

    // Walk #16 (2026-12-11): the schema started at the lowest level found, and Mapsui made that a camera
    // limit. The levels found still come out, for a patch to wire to Map's limits in the open.
    [Fact]
    public void The_help_tiles_14_to_16_report_their_levels_but_the_schema_starts_at_0()
    {
        var node = new TileFolderNode();
        var layer = (global::Mapsui.Tiling.Layers.TileLayer)node.Update(out var min, out var max, out _, out var status,
            new VLPath(Path.Combine(HelpFolder(), "plan tiles")), tms: true)!;

        Assert.Equal("", status);
        Assert.Equal((14, 16), (min, max));
        var levels = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.OrderBy(layer.TileSource.Schema.Resolutions.Keys, k => k));
        Assert.Equal(0, levels[0]);
        Assert.Equal(16, levels[^1]);
    }

    [Fact]
    public void On_a_map_the_help_tiles_no_longer_limit_the_zoom()
    {
        using var map = new MapNode();
        var node = new TileFolderNode();
        var layer = node.Update(out _, out _, out _, out _, new VLPath(Path.Combine(HelpFolder(), "plan tiles")), tms: true)!;
        var m = map.Update(out _, out _, new[] { layer }, initialZoomLevel: 15);
        m.Navigator.SetSize(800, 600);
        Nav.Drawn(m);

        m.Navigator.ZoomTo(1e9);
        Assert.Equal(ZoomLadder.Resolution(0), m.Navigator.Viewport.Resolution, 6);
        m.Navigator.ZoomTo(1e-9);
        Assert.Equal(ZoomLadder.Resolution(ZoomLadder.DeepestLevel), m.Navigator.Viewport.Resolution, 9);
    }

    static string HelpFolder()
    {
        var dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "VL.Mapsui.nuspec"))) dir = Path.GetDirectoryName(dir);
        return Path.Combine(dir!, "help", "VL.Mapsui");
    }

    static SKBitmap Draw(global::Mapsui.Layers.ILayer layer)
    {
        // zoom 16 around the plan's centre, 512 px
        const int size = 512;
        var res = TileFolderFacts.ResolutionAt(16);
        var c = global::Mapsui.Projections.SphericalMercator.FromLonLat(135.758, 34.986);
        var extent = new global::Mapsui.MRect(c.x - size / 2.0 * res, c.y - size / 2.0 * res, c.x + size / 2.0 * res, c.y + size / 2.0 * res);
        if (layer is global::Mapsui.Fetcher.IAsyncDataFetcher fetcher)
        {
            fetcher.RefreshData(new global::Mapsui.Layers.FetchInfo(new global::Mapsui.MSection(extent, res)));
            System.Threading.Thread.Sleep(100);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < 10000 && (layer.Busy || !System.Linq.Enumerable.Any(layer.GetFeatures(extent, res)))) System.Threading.Thread.Sleep(20);
        }
        using var surface = SKSurface.Create(new SKImageInfo(size, size));
        surface.Canvas.Clear(SKColors.White);
        new global::Mapsui.Rendering.Skia.MapRenderer().Render(surface.Canvas, new global::Mapsui.Viewport(c.x, c.y, res, 0, size, size),
            new System.Collections.Generic.List<global::Mapsui.Layers.ILayer> { layer },
            new System.Collections.Generic.List<global::Mapsui.Widgets.IWidget>(), global::Mapsui.Styles.Color.White);
        using var image = surface.Snapshot();
        return SKBitmap.FromImage(image);
    }

    static double MeanDifference(SKBitmap a, SKBitmap b)
    {
        double sum = 0; int n = 0;
        for (int y = 0; y < a.Height; y += 4)
            for (int x = 0; x < a.Width; x += 4)
            {
                SKColor p = a.GetPixel(x, y), q = b.GetPixel(x, y);
                sum += (Math.Abs(p.Red - q.Red) + Math.Abs(p.Green - q.Green) + Math.Abs(p.Blue - q.Blue)) / 3.0;
                n++;
            }
        return sum / n;
    }

    /// <summary>
    /// The help's sample, help\VL.Mapsui\plan tiles, is plan.png cut by tools\Cut-Tiles.ps1 with rows
    /// from the bottom: read with TMS on it matches ImageLayer drawing plan.png itself.
    /// </summary>
    [Fact]
    public void The_help_sample_read_as_TMS_matches_the_picture_it_was_cut_from()
    {
        var help = HelpFolder();
        var bounds = new global::NetTopologySuite.IO.WKTReader().Read(
            "POLYGON ((135.752 34.982, 135.764 34.982, 135.764 34.99, 135.752 34.99, 135.752 34.982))");
        using var picture = Draw(new ImageLayerNode().Update(out _, out _, SKImage.FromEncodedData(File.ReadAllBytes(Path.Combine(help, "plan.png"))), bounds));

        var node = new TileFolderNode();
        using var tms = Draw(node.Update(out var min, out var max, out _, out var status, new VLPath(Path.Combine(help, "plan tiles")), tms: true)!);
        using var xyz = Draw(new TileFolderNode().Update(out _, out _, out _, out _, new VLPath(Path.Combine(help, "plan tiles")))!);

        double right = MeanDifference(picture, tms), wrong = MeanDifference(picture, xyz);
        _out.WriteLine($"{status}; mean difference with TMS {right:0.0}, without {wrong:0.0}");
                Assert.Equal((14, 16), (min, max));
        Assert.Equal("", status);
        Assert.True(right < 6, $"the tiles do not match the picture: {right:0.0}");
        Assert.True(wrong > right * 3, $"TMS made no difference: {wrong:0.0} vs {right:0.0}");
    }

    [Fact]
    public void Nothing_is_written_into_the_folder()
    {
        TileFolderFacts.Level1(_root);
        var before = Directory.GetFileSystemEntries(_root, "*", SearchOption.AllDirectories).Length;
        var node = new TileFolderNode();
        TileFolderFacts.NorthSouth(node.Update(out _, out _, out _, out _, new VLPath(_root))!, 1);
        TileFolderFacts.NorthSouth(node.Update(out _, out _, out _, out _, new VLPath(_root))!, 0);   // a level the folder lacks
        var after = Directory.GetFileSystemEntries(_root, "*", SearchOption.AllDirectories).Length;
        Assert.Equal(before, after);
    }
}
