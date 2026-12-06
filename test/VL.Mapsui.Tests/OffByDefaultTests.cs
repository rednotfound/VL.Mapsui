using Xunit;

using TileLayer = global::Mapsui.Tiling.Layers.TileLayer;

namespace VL.Mapsui.Tests;

/// <summary>
/// A tile layer placed in a patch fetches nothing until Enabled is switched on, and says so.
/// </summary>
/// <remarks>
/// Off by default again since 2026-12-05 (docs/PLAN-NODES.md 1.3), the maintainer's rule for the
/// family: anything that fetches is off, renderers are on, as in vvvv's own packs. From 2026-11-15 to
/// 12-05 this file was EnabledByDefaultTests and asserted the opposite. No network here: a layer
/// requests nothing until it is on a map that has a size and is refreshed, and none of these is.
/// </remarks>
public class OffByDefaultTests
{
    [Fact]
    public void OpenStreetMap_with_nothing_set_gives_no_layer_and_says_how_to_switch_it_on()
    {
        using var node = new OpenStreetMapLayerNode();

        Assert.Null(node.Update(out var built, out var status));
        Assert.Equal(0, built);
        Assert.Equal("off - switch Enabled on to fetch", status);
    }

    [Fact]
    public void XYZ_with_a_template_and_nothing_else_set_gives_no_layer()
    {
        using var node = new XyzTileLayerNode();

        Assert.Null(node.Update(out var built, out var status, urlTemplate: "https://tile.example/{z}/{x}/{y}.png"));
        Assert.Equal(0, built);
        Assert.Equal("off - switch Enabled on to fetch", status);
    }

    [Fact]
    public void Switched_on_OpenStreetMap_gives_a_layer_with_its_credit_and_a_cache()
    {
        using var node = new OpenStreetMapLayerNode();

        var layer = Assert.IsAssignableFrom<TileLayer>(node.Update(out var built, out _, enabled: true));

        Assert.Equal(1, built);
        Assert.Contains("OpenStreetMap", layer.Attribution.Text);
        var http = Assert.IsType<BruTile.Web.HttpTileSource>(layer.TileSource);
        Assert.IsType<BruTile.Cache.FileCache>(http.PersistentCache);
    }

    [Fact]
    public void A_hundred_frames_switched_on_build_one_layer_and_opacity_or_name_rebuild_nothing()
    {
        using var node = new OpenStreetMapLayerNode();

        var first = node.Update(out _, out _, enabled: true);
        var built = 0;
        for (int frame = 0; frame < 100; frame++)
            Assert.Same(first, node.Update(out built, out _, opacity: frame / 100f, name: $"basemap {frame % 3}", enabled: true));

        Assert.Equal(1, built);
        Assert.Equal(0.99, first!.Opacity, precision: 3);
        Assert.Equal("basemap 0", first.Name);
    }
}
