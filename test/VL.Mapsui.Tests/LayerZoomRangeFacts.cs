using System.Linq;
using BruTile.Predefined;
using Mapsui;
using Mapsui.Tiling.Layers;
using Xunit;
using Xunit.Abstractions;

namespace VL.Mapsui.Tests;

// The maintainer's question, walk #16 (2026-12-11): who limits the zoom of HowTo Show tiles from a folder?
// Measured here: Mapsui 4.1.9 with no OverrideZoomBounds clamps the view to the resolutions its tile
// layers declare - a layer's schema becomes a limit on the camera.

/// <summary>
/// A tile layer's schema limits the zoom of the map it is on, as Mapsui behaves without our code.
/// </summary>
public class LayerZoomRangeFacts(ITestOutputHelper output)
{
    static Navigator NavigatorWith(int minLevel, int maxLevel)
    {
        var map = new Map();
        var schema = new GlobalSphericalMercator("png", BruTile.YAxis.OSM, minLevel, maxLevel);
        map.Layers.Add(new TileLayer(new BruTile.Web.HttpTileSource(schema, "http://localhost/{z}/{x}/{y}.png")));
        var n = map.Navigator;
        n.SetSize(800, 600);
        n.CenterOn(0, 0);
        return n;
    }

    [Fact]
    public void A_schema_of_levels_14_to_16_is_what_the_view_may_zoom_through()
    {
        var n = NavigatorWith(14, 16);
        var levels = n.Resolutions.ToArray();
        output.WriteLine($"resolutions: {levels.Length}, {levels.Min():F3} .. {levels.Max():F3}");

        n.ZoomTo(1e6);   // far out: the whole world
        var outMost = n.Viewport.Resolution;
        n.ZoomTo(1e-3);  // far in
        var inMost = n.Viewport.Resolution;
        output.WriteLine($"zoomed out to {outMost:F3}, in to {inMost:F3}");

        Assert.Equal(3, levels.Length);
        Assert.True(outMost <= levels.Max() * 1.0001, $"zoomed out past level 14: {outMost}");
    }
}
