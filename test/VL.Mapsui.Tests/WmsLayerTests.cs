using System;
using System.IO;
using System.Linq;
using BruTile;
using BruTile.Web;
using VL.Mapsui;
using Xunit;

namespace VL.Mapsui.Tests;

/// <summary>
/// The WMS layer: one GetMap per tile, through the tile layer XYZ uses. No test fetches anything.
/// </summary>
public class WmsLayerTests : IDisposable
{
    const string Url = "https://wms.example/service";

    readonly string _root = Path.Combine(Path.GetTempPath(), "vl-mapsui-wms-" + Guid.NewGuid().ToString("N"));
    static readonly TileDiskCache NoDisk = TileCache.Off(Path.GetTempPath());

    static HttpTileSource? SourceOf(global::Mapsui.Layers.ILayer? layer)
        => (layer as global::Mapsui.Tiling.Layers.TileLayer)?.TileSource as HttpTileSource;

    static string? RootOf(object? cache)
        => cache?.GetType().GetField("_directory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.GetValue(cache) as string;

    static string TileUrl(global::Mapsui.Layers.ILayer? layer)
        => SourceOf(layer)!.GetUri(new TileInfo { Index = new TileIndex(0, 0, 1) }).ToString();

    [Fact]
    public void A_tile_is_a_GetMap_of_its_own_extent()
    {
        using var node = new WmsLayerNode();
        var url = TileUrl(node.Update(out _, out _, out _, Url, "OSM-WMS", enabled: true, cache: NoDisk));

        Assert.StartsWith(Url + "?SERVICE=WMS&VERSION=1.1.1&REQUEST=GetMap&BBOX=", url, StringComparison.Ordinal);
        // The north-west quarter of the world, west,south,east,north in metres.
        var bbox = url.Split("BBOX=")[1].Split('&')[0].Split(',')
            .Select(s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(new[] { -20037508.34, 0, 0, 20037508.34 }, bbox.Select(v => Math.Round(v, 2)));
        Assert.Contains("&SRS=EPSG:3857", url);
        Assert.Contains("&FORMAT=image/png", url);
        Assert.Contains("&LAYERS=OSM-WMS", url);
        Assert.Contains("&TRANSPARENT=FALSE", url);
    }

    [Fact]
    public void STYLES_is_sent_even_when_no_style_is_named()
    {
        // WMS 1.1.1 requires the parameter; terrestris refused a request without it (2026-12-05).
        using var node = new WmsLayerNode();
        var url = TileUrl(node.Update(out _, out _, out _, Url, "OSM-WMS", enabled: true, cache: NoDisk));

        Assert.Contains("&STYLES=&", url + "&");
    }

    [Fact]
    public void Styles_pair_with_layers_by_position_and_keep_their_gaps()
    {
        using var node = new WmsLayerNode();
        var url = TileUrl(node.Update(out _, out _, out _, Url, " a , b , c ", " x ,, z ", transparent: true, enabled: true, cache: NoDisk));

        Assert.Contains("&LAYERS=a,b,c", url);
        Assert.Contains("&STYLES=x,,z", url);
        Assert.Contains("&TRANSPARENT=TRUE", url);
    }

    [Fact]
    public void Parameters_the_node_writes_are_taken_out_of_a_pasted_URL_and_others_kept()
    {
        // A GetCapabilities link pasted as it is; MapServer's map= must survive.
        var baseUrl = WmsLayerNode.BaseUrl(
            " https://wms.example/cgi?map=/data/x.map&SERVICE=WMS&request=GetCapabilities&Version=1.3.0 ", out var problem);

        Assert.Null(problem);
        Assert.Equal("https://wms.example/cgi?map=/data/x.map", baseUrl);
    }

    [Theory]
    [InlineData("", "", "")]   // nothing connected: no layer, no failure
    [InlineData("ftp://wms.example/x", "a", "the URL is not http:// or https://")]
    [InlineData("wms.example/service", "a", "the URL is not http:// or https://")]
    [InlineData(Url, " , ", "Layers is empty")]
    public void Unusable_inputs_give_no_layer_and_say_why(string url, string layers, string expected)
    {
        using var node = new WmsLayerNode();

        Assert.Null(node.Update(out _, out var success, out var status, url, layers, enabled: true, cache: NoDisk));
        Assert.Equal(expected, status);
        Assert.Equal(expected.Length == 0, success);
    }

    [Fact]
    public void Nothing_is_built_while_Enabled_is_off()
    {
        using var node = new WmsLayerNode();

        Assert.Null(node.Update(out var built, out _, out var status, Url, "OSM-WMS"));
        Assert.Equal(0, built);
        Assert.Equal("", status);
    }

    [Fact]
    public void A_hundred_frames_with_unchanged_inputs_build_one_layer()
    {
        using var node = new WmsLayerNode();

        for (int frame = 0; frame < 100; frame++)
            node.Update(out _, out _, out _, Url, "OSM-WMS", attribution: "© Example", enabled: true, cache: NoDisk);

        Assert.Equal(1, node.LayersBuilt);
    }

    [Fact]
    public void Switching_layers_back_and_forth_builds_each_source_once()
    {
        // Rule 4: a new identity rebuilds the layer, never a second HttpClient for one seen before.
        using var node = new WmsLayerNode();
        var a1 = SourceOf(node.Update(out _, out _, out _, Url, "a", enabled: true, cache: NoDisk));
        var b  = SourceOf(node.Update(out _, out _, out _, Url, "b", enabled: true, cache: NoDisk));
        var a2 = SourceOf(node.Update(out _, out _, out _, Url, "a", enabled: true, cache: NoDisk));

        Assert.Equal(3, node.LayersBuilt);
        Assert.NotSame(a1, b);
        Assert.Same(a1, a2);
    }

    [Fact]
    public void The_attribution_and_name_reach_the_layer()
    {
        using var node = new WmsLayerNode();

        var layer = node.Update(out _, out _, out _, Url, "a", attribution: "© Example", enabled: true, cache: NoDisk)!;

        Assert.Equal("© Example", layer.Attribution.Text);
        Assert.Equal("WMS", layer.Name);
    }

    [Fact]
    public void Two_layer_sets_of_one_service_keep_their_tiles_apart_in_a_folder_named_after_the_host()
    {
        // FileCache stores a tile by z/x/y alone: one folder for both would serve layer a's tile as b's.
        var disk = TileCache.Create(_root);
        using var one = new WmsLayerNode();
        using var two = new WmsLayerNode();

        var a = RootOf(SourceOf(one.Update(out _, out _, out _, Url, "a", enabled: true, cache: disk))!.PersistentCache);
        var b = RootOf(SourceOf(two.Update(out _, out _, out _, Url, "b", enabled: true, cache: disk))!.PersistentCache);

        Assert.NotNull(a);
        Assert.NotEqual(a, b);
        Assert.StartsWith("wms.example-", Path.GetFileName(a!.TrimEnd(Path.DirectorySeparatorChar)));
    }

    public void Dispose()
    {
        try { if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true); }
        catch (IOException) { }
    }
}
