using System;
using System.IO;
using BruTile;
using BruTile.Cache;
using BruTile.Web;
using VL.Mapsui;
using Xunit;

namespace VL.Mapsui.Tests;

/// <summary>
/// The TMS layer: XYZ's node with rows counted from the bottom. No test fetches anything.
/// </summary>
public class TmsLayerTests : IDisposable
{
    const string Template = "https://tms.example/{z}/{x}/{y}.png";

    readonly string _root = Path.Combine(Path.GetTempPath(), "vl-mapsui-tms-" + Guid.NewGuid().ToString("N"));
    static readonly TileDiskCache NoDisk = TileCache.Off(Path.GetTempPath());

    static HttpTileSource? SourceOf(global::Mapsui.Layers.ILayer? layer)
        => (layer as global::Mapsui.Tiling.Layers.TileLayer)?.TileSource as HttpTileSource;

    // Where a source's FileCache writes, read the way TileCacheIsolationTests reads it.
    static string? RootOf(object? cache)
        => cache?.GetType().GetField("_directory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.GetValue(cache) as string;

    [Fact]
    public void Rows_are_counted_from_the_bottom()
    {
        // The whole difference from XYZ. Row 5 from the bottom at zoom 7 (128 rows) is row 122 from
        // the top, and the schema's index is what the renderer asks for.
        using var node = new TmsTileLayerNode();
        var source = SourceOf(node.Update(out _, out _, out _, Template, enabled: true, cache: NoDisk))!;

        Assert.Equal(YAxis.TMS, source.Schema.YAxis);
        Assert.Equal("https://tms.example/7/3/5.png", source.GetUri(new TileInfo { Index = new TileIndex(3, 5, 7) }).ToString());
    }

    [Fact]
    public void A_url_written_with_minus_y_works_as_it_stands()
    {
        // JOSM's imagery index lists IGN Argentina's service with {-y}.
        using var node = new TmsTileLayerNode();
        var layer = node.Update(out _, out _, out _, "https://tms.example/{z}/{x}/{-y}.png", enabled: true, cache: NoDisk);

        Assert.Equal("https://tms.example/7/3/5.png", SourceOf(layer)!.GetUri(new TileInfo { Index = new TileIndex(3, 5, 7) }).ToString());
    }

    [Fact]
    public void XYZ_refuses_minus_y_and_points_at_TMS()
    {
        // Rather than flipping silently, which would make the two nodes one node under two names.
        using var node = new XyzTileLayerNode();

        Assert.Null(node.Update(out _, out _, out var status, "https://tms.example/{z}/{x}/{-y}.png", enabled: true, cache: NoDisk));
        Assert.Equal("the template has {-y}, rows from the bottom", status);
    }

    [Fact]
    public void Nothing_is_built_while_Enabled_is_off()
    {
        using var node = new TmsTileLayerNode();

        Assert.Null(node.Update(out var built, out _, out var status, Template));
        Assert.Equal(0, built);
        Assert.Equal("", status);
    }

    [Fact]
    public void A_hundred_frames_with_unchanged_inputs_build_one_layer()
    {
        using var node = new TmsTileLayerNode();

        for (int frame = 0; frame < 100; frame++)
            node.Update(out _, out _, out _, Template, "© Example", enabled: true, cache: NoDisk);

        Assert.Equal(1, node.LayersBuilt);
    }

    [Fact]
    public void The_attribution_and_name_reach_the_layer()
    {
        using var node = new TmsTileLayerNode();

        var layer = node.Update(out _, out _, out _, Template, "© Example", enabled: true, cache: NoDisk)!;

        Assert.Equal("© Example", layer.Attribution.Text);
        Assert.Equal("TMS", layer.Name);
    }

    [Fact]
    public void The_same_template_as_XYZ_does_not_share_its_cache_folder()
    {
        // FileCache stores a tile by z/x/y alone, and the same z/x/y is a different tile on the two
        // axes: sharing a folder would serve one service's tile 7/3/5 as the other's.
        var disk = TileCache.Create(_root);
        using var xyz = new XyzTileLayerNode();
        using var tms = new TmsTileLayerNode();

        var a = RootOf(SourceOf(xyz.Update(out _, out _, out _, Template, enabled: true, cache: disk))!.PersistentCache);
        var b = RootOf(SourceOf(tms.Update(out _, out _, out _, Template, enabled: true, cache: disk))!.PersistentCache);

        Assert.NotNull(a);
        Assert.NotNull(b);
        Assert.NotEqual(a, b);
        // Still readable in Explorer: a first version keyed on "tms " + url, which is no URL, and
        // the folder came out as "source-...", seen in vvvv on 2026-12-05.
        Assert.StartsWith("tms.example-", Path.GetFileName(b!.TrimEnd(Path.DirectorySeparatorChar)));
    }

    public void Dispose()
    {
        try { if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true); }
        catch (IOException) { }
    }
}

