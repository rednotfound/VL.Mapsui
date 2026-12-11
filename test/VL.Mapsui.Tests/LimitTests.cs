using System;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Limiting;
using Mapsui.Projections;
using NetTopologySuite.Geometries;
using Stride.Core.Mathematics;
using Xunit;

namespace VL.Mapsui.Tests;

// Map's limit pins (PLAN-NODES 2.10): Min Zoom Level, Max Zoom Level, Bounds. Shaped as frame loops,
// with a map that has been "drawn" (Home called), because that is the state the limits meet in vvvv.

/// <summary>
/// The view stays inside the zoom range and the bounds, whatever moves it.
/// </summary>
public class LimitTests
{
    static readonly GeometryFactory Factory = new(new PrecisionModel(), 4326);

    static Geometry Box(double west, double south, double east, double north)
        => Factory.ToGeometry(new Envelope(west, east, south, north));

    // Tokyo's 23 wards, roughly.
    static Geometry Tokyo() => Box(139.56, 35.52, 139.92, 35.82);

    static Map Drawn(MapNode node, int min = 0, int max = 0, Geometry? maxBounds = null, int initialZoom = 12,
        double lon = 139.7, double lat = 35.68)
    {
        var map = node.Update(out _, out _, initialCenter: new global::NetTopologySuite.Geometries.Coordinate(lon, lat), initialZoomLevel: initialZoom,
            minZoomLevel: min, maxZoomLevel: max, maxBounds: maxBounds);
        map.Navigator.SetSize(800, 600);
        map.Navigator.MouseWheelAnimation.Duration = 0;
        Nav.Drawn(map);
        return map;
    }

    static double Level(int level) => ZoomLadder.Resolution(level);

    [Fact]
    public void Unconnected_limits_are_the_whole_world_out_and_level_24_in()
    {
        using var node = new MapNode();
        var map = Drawn(node);

        Assert.Equal(Level(ZoomLadder.DeepestLevel), map.Navigator.OverrideZoomBounds!.Min);
        Assert.Equal(Level(0), map.Navigator.OverrideZoomBounds.Max);
        Assert.IsType<ViewportLimiter>(map.Navigator.Limiter);
        Assert.Equal(-20037508.342789244, map.Navigator.OverridePanBounds!.MinX);
        node.Update(out var success, out var status);
        Assert.True(success);
        Assert.Equal("", status);
    }

    [Fact]
    public void Max_zoom_level_stops_ZoomToLevel_and_the_wheel()
    {
        using var node = new MapNode();
        var map = Drawn(node, max: 10, initialZoom: 8);

        Nav.ZoomToLevel(map, 15);
        Assert.Equal(Level(10), map.Navigator.Viewport.Resolution, precision: 6);

        for (int i = 0; i < 10; i++) NavigateNodes.ZoomByWheel(map, new Vector2(400, 300), wheelDelta: i + 1);
        for (int i = 0; i < 10; i++) node.Update(out _, out _, maxZoomLevel: 10);
        Assert.True(map.Navigator.Viewport.Resolution >= Level(10) - 1e-6);
    }

    [Fact]
    public void The_same_level_on_both_locks_the_zoom()
    {
        // Mapsui's ZoomLock sample, without a pin of its own.
        using var node = new MapNode();
        var map = Drawn(node, min: 12, max: 12);

        NavigateNodes.ZoomByWheel(map, new Vector2(400, 300), wheelDelta: 1f);
        NavigateNodes.ZoomByWheel(map, new Vector2(400, 300), wheelDelta: -3f);
        for (int i = 0; i < 10; i++) node.Update(out _, out _, minZoomLevel: 12, maxZoomLevel: 12);
        Nav.ZoomToLevel(map, 3);

        Assert.Equal(Level(12), map.Navigator.Viewport.Resolution, precision: 6);
    }

    [Fact]
    public void Min_zoom_level_stops_zooming_out()
    {
        using var node = new MapNode();
        var map = Drawn(node, min: 5);

        Nav.ZoomToLevel(map, 2);

        Assert.Equal(Level(5), map.Navigator.Viewport.Resolution, precision: 6);
    }

    [Fact]
    public void The_initial_zoom_level_is_held_inside_the_range()
    {
        using var node = new MapNode();
        var map = Drawn(node, min: 3, max: 9, initialZoom: 14);

        Assert.Equal(Level(9), map.Navigator.Viewport.Resolution, precision: 6);
    }

    [Fact]
    public void Lowering_max_zoom_level_clamps_the_view_already_there()
    {
        using var node = new MapNode();
        var map = Drawn(node, initialZoom: 14);

        node.Update(out _, out _, maxZoomLevel: 11);

        Assert.Equal(Level(11), map.Navigator.Viewport.Resolution, precision: 6);
    }

    [Fact]
    public void Bounds_keep_the_whole_view_inside()
    {
        using var node = new MapNode();
        var map = Drawn(node, maxBounds: Tokyo());

        Nav.CenterOn(map, 135.5, 34.7);   // Osaka
        node.Update(out _, out _, maxBounds: Tokyo());

        var view = map.Navigator.Viewport.ToExtent();
        var (west, south) = SphericalMercator.FromLonLat(139.56, 35.52);
        var (east, north) = SphericalMercator.FromLonLat(139.92, 35.82);
        Assert.True(view.MinX >= west - 1e-3 && view.MinY >= south - 1e-3 && view.MaxX <= east + 1e-3 && view.MaxY <= north + 1e-3,
            $"view {view} outside {west},{south},{east},{north}");
    }

    [Fact]
    public void An_initial_centre_outside_the_bounds_lands_inside()
    {
        using var node = new MapNode();
        var map = Drawn(node, maxBounds: Tokyo(), lon: 0, lat: 0);

        var (x, y) = SphericalMercator.ToLonLat(map.Navigator.Viewport.CenterX, map.Navigator.Viewport.CenterY);
        Assert.InRange(x, 139.56, 139.92);
        Assert.InRange(y, 35.52, 35.82);
    }

    [Fact]
    public void Bounds_too_big_for_the_view_zoom_the_map_in()
    {
        using var node = new MapNode();
        var map = Drawn(node, maxBounds: Tokyo(), initialZoom: 3);

        // At zoom 3 the window is a continent wide; Tokyo must fill it instead.
        Assert.True(map.Navigator.Viewport.Resolution < Level(9), $"{map.Navigator.Viewport.Resolution}");
    }

    [Fact]
    public void Disconnecting_bounds_frees_the_view()
    {
        using var node = new MapNode();
        var map = Drawn(node, maxBounds: Tokyo());

        node.Update(out _, out _);
        Nav.CenterOn(map, 135.5, 34.7);

        var (x, _) = SphericalMercator.ToLonLat(map.Navigator.Viewport.CenterX, map.Navigator.Viewport.CenterY);
        Assert.Equal(135.5, x, precision: 6);
        Assert.IsType<ViewportLimiter>(map.Navigator.Limiter);
    }

    [Fact]
    public void Bounds_given_in_web_mercator_are_taken_as_they_are()
    {
        using var node = new MapNode();
        var mercator = new GeometryFactory(new PrecisionModel(), 3857).ToGeometry(new Envelope(0, 1_000_000, 0, 1_000_000));
        var map = Drawn(node, maxBounds: mercator);

        Assert.Equal(1_000_000, map.Navigator.OverridePanBounds!.MaxX);
    }

    [Fact]
    public void A_bounds_rebuilt_every_frame_does_not_stop_a_running_zoom()
    {
        // A Rectangle upstream hands over a new geometry every frame; setting the viewport again for it
        // would end every wheel animation on the next frame.
        using var node = new MapNode();
        var map = Drawn(node, maxBounds: Tokyo());
        map.Navigator.MouseWheelAnimation.Duration = 300;
        var before = map.Navigator.Viewport.Resolution;

        NavigateNodes.ZoomByWheel(map, new Vector2(400, 300), wheelDelta: 1f);
        var deadline = DateTime.UtcNow.AddMilliseconds(1500);
        while (DateTime.UtcNow < deadline && map.Navigator.Viewport.Resolution == before)
        {
            node.Update(out _, out _, maxBounds: Tokyo());
            System.Threading.Thread.Sleep(8);
        }

        Assert.True(map.Navigator.Viewport.Resolution < before);
    }

    [Fact]
    public void A_hundred_frames_with_limits_build_one_map()
    {
        using var node = new MapNode();
        Map? first = null;
        for (int frame = 0; frame < 100; frame++)
        {
            var map = node.Update(out _, out _, minZoomLevel: 3, maxZoomLevel: 15, maxBounds: Tokyo());
            first ??= map;
            Assert.Same(first, map);
        }
        Assert.Equal(1, node.MapsBuilt);
    }

    [Theory]
    [InlineData(12, 8, "Min Zoom Level 12 is above Max Zoom Level 8, not applied")]
    [InlineData(-1, 0, "a zoom level below 0, zoom limits not applied")]
    [InlineData(3, 0, "")]
    [InlineData(0, 16, "")]
    public void Error_Message_names_a_zoom_range_that_is_refused(int min, int max, string expected)
    {
        using var node = new MapNode();
        node.Update(out var success, out var status, minZoomLevel: min, maxZoomLevel: max);
        Assert.Equal(expected, status);
        Assert.Equal(expected.Length == 0, success);
    }

    [Fact]
    public void A_bad_zoom_range_is_not_applied()
    {
        using var node = new MapNode();
        var map = node.Update(out _, out _, minZoomLevel: 12, maxZoomLevel: 8);
        Assert.Equal(Level(ZoomLadder.DeepestLevel), map.Navigator.OverrideZoomBounds!.Min);
        Assert.Equal(Level(0), map.Navigator.OverrideZoomBounds.Max);
    }

    // Walk #16 (2026-12-11, the maintainer): a layer draws, only the map's pins limit the camera. Mapsui's
    // default range is the ENABLED tile layers' schemas (LayerZoomRangeFacts), so a layer of levels 14-16
    // held the zoom at 14-17, and switching it off released it.
    [Fact]
    public void A_tile_layer_neither_limits_the_zoom_nor_changes_its_steps_on_or_off()
    {
        using var node = new MapNode();
        var schema = new BruTile.Predefined.GlobalSphericalMercator("png", BruTile.YAxis.OSM, 14, 16);
        var tiles = new global::Mapsui.Tiling.Layers.TileLayer(new BruTile.Web.HttpTileSource(schema, "http://localhost/{z}/{x}/{y}.png"));
        var map = node.Update(out _, out _, new[] { tiles });
        map.Navigator.SetSize(800, 600);
        Nav.Drawn(map);

        foreach (var enabled in new[] { true, false, true })
        {
            tiles.Enabled = enabled;
            node.Update(out _, out _, new[] { tiles });
            Assert.Equal(ZoomLadder.Levels, map.Navigator.Resolutions);
            map.Navigator.ZoomTo(1e9);
            Assert.Equal(Level(0), map.Navigator.Viewport.Resolution, 6);
            map.Navigator.ZoomTo(1e-9);
            Assert.Equal(Level(ZoomLadder.DeepestLevel), map.Navigator.Viewport.Resolution, 9);
        }
    }

    [Fact]
    public void Error_Message_names_a_bounds_that_cannot_be_used()
    {
        using var node = new MapNode();

        node.Update(out _, out var srid, maxBounds: new GeometryFactory(new PrecisionModel(), 6677).ToGeometry(new Envelope(0, 1, 0, 1)));
        Assert.Equal("Max Bounds is in EPSG:6677, not applied", srid);

        node.Update(out _, out var empty, maxBounds: Factory.CreatePolygon());
        Assert.Equal("Max Bounds is empty, not applied", empty);

        node.Update(out _, out var line, maxBounds: Factory.CreateLineString(new[] { new Coordinate(139, 35), new Coordinate(140, 35) }));
        Assert.Equal("Max Bounds has no area, not applied", line);

        node.Update(out _, out var ok, maxBounds: Tokyo());
        Assert.Equal("", ok);
    }
}
