using System.Linq;
using Mapsui;
using Mapsui.Projections;
using NetTopologySuite.Geometries;
using Xunit;

using ILayer = global::Mapsui.Layers.ILayer;

namespace VL.Mapsui.Tests;

// What docs/PLAN-NODES.md phase 1 added to existing nodes (2026-12-05): CenterOn and ZoomToLevel act on
// a Trigger, and every layer node has Opacity, Name and Enabled set on the layer it already built.

/// <summary>
/// The Trigger of the view nodes and the switches of the layer nodes.
/// </summary>
public class NodeSwitchesTests
{
    static Map SizedMap()
    {
        var map = new MapNode().Update(out _, out _);
        map.Navigator.SetSize(800, 600);
        return Nav.Drawn(map);
    }

    [Fact]
    public void CenterOn_moves_once_per_rising_edge_and_leaves_the_view_alone_while_held()
    {
        var map = SizedMap();
        var node = new CenterOnNode(() => 0);

        node.Update(map, new Coordinate(10, 50), trigger: false);
        var untouched = map.Navigator.Viewport.CenterX;
        Assert.NotEqual(SphericalMercator.FromLonLat(10, 50).x, untouched, precision: 0);

        node.Update(map, new Coordinate(10, 50), trigger: true);
        Assert.Equal(SphericalMercator.FromLonLat(10, 50).x, map.Navigator.Viewport.CenterX, precision: 0);

        // Held on, as a Toggle would: the view is the user's again, so a drag is not undone.
        map.Navigator.CenterOn(0, 0);
        for (int frame = 0; frame < 10; frame++) node.Update(map, new Coordinate(10, 50), trigger: true);
        Assert.Equal(0, map.Navigator.Viewport.CenterX, precision: 0);

        // Off and on again is a second edge.
        node.Update(map, new Coordinate(10, 50), trigger: false);
        node.Update(map, new Coordinate(10, 50), trigger: true);
        Assert.Equal(SphericalMercator.FromLonLat(10, 50).x, map.Navigator.Viewport.CenterX, precision: 0);
    }

    [Fact]
    public void A_trigger_on_the_first_frame_survives_the_maps_first_view()
    {
        // Seen in vvvv 2026-12-05: a Bang firing on the first frame moved nothing, because the map's
        // Home (its Initial pins) runs on the first draw and overwrote the move.
        var map = new MapNode().Update(out _, out _);
        map.Navigator.SetSize(800, 600);
        var node = new CenterOnNode(() => 0);

        node.Update(map, new Coordinate(10, 50), trigger: true);       // frame 1: not drawn yet
        Nav.Drawn(map);                                 // the renderer's first draw runs Home
        node.Update(map, new Coordinate(10, 50), trigger: false);       // frame 2: the Bang has gone back to off

        Assert.Equal(SphericalMercator.FromLonLat(10, 50).x, map.Navigator.Viewport.CenterX, precision: 0);

        // And it was one edge: later frames leave the view to the mouse.
        map.Navigator.CenterOn(0, 0);
        node.Update(map, new Coordinate(10, 50), trigger: false);
        Assert.Equal(0, map.Navigator.Viewport.CenterX, precision: 0);
    }

    [Fact]
    public void ZoomToLevel_zooms_only_on_the_rising_edge()
    {
        var map = SizedMap();
        var node = new ZoomToLevelNode(() => 0);
        var before = map.Navigator.Viewport.Resolution;

        for (int frame = 0; frame < 5; frame++) node.Update(map, 3, trigger: false);
        Assert.Equal(before, map.Navigator.Viewport.Resolution);

        node.Update(map, 3, trigger: true);
        Assert.True(map.Navigator.Viewport.Resolution > before * 100, "zoom 3 from the map's zoom 12 is a far coarser resolution");
    }

    [Fact]
    public void Graticule_switches_set_the_layer_it_already_has()
    {
        using var node = new GraticuleNode();

        var on = node.Update(out _, out _, out _, out var onStatus)!;
        var off = node.Update(out _, out _, out _, out var offStatus, opacity: 0.4f, name: "grid", enabled: false)!;

        Assert.Same(on, off);
        Assert.False(off.Enabled);
        Assert.Equal(0.4, off.Opacity, precision: 3);
        Assert.Equal("grid", off.Name);
        Assert.Equal("", onStatus);
        Assert.Equal("", offStatus);
    }

    [Fact]
    public void Geometry_switches_reach_the_layer_without_rebuilding_it()
    {
        using var node = new GeometryLayerNode();
        var shapes = new[] { new GeometryFactory().CreatePoint(new Coordinate(139.7, 35.6)) };

        var first = node.Update(out _, out _, out _, shapes)!;
        ILayer? last = null;
        int built = 0;
        for (int frame = 0; frame < 20; frame++)
            last = node.Update(out built, out _, out _, shapes, opacity: 0.5f, name: "stations", enabled: frame % 2 == 0);

        Assert.Same(first, last);
        Assert.Equal(1, built);
        Assert.False(last!.Enabled);
        Assert.Equal(0.5, last.Opacity, precision: 3);
        Assert.Equal("stations", last.Name);
    }
}
