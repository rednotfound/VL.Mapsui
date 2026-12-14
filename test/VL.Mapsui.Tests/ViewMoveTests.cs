using System;
using Mapsui;
using Coordinate = global::NetTopologySuite.Geometries.Coordinate;
using Mapsui.Projections;
using VL.Lib.Mathematics;
using Xunit;

namespace VL.Mapsui.Tests;

// CenterOn's and ZoomToLevel's Duration, in frames: a clock turned by hand, the nodes updated as
// vvvv would every frame. PLAN-NODES 2.14.

/// <summary>
/// The view eased by CenterOn and ZoomToLevel over vvvv's frame clock.
/// </summary>
public class ViewMoveTests
{
    double _t;

    static Map SizedMap()
    {
        var map = new Map();
        map.Navigator.SetSize(800, 600);
        map.Navigator.CenterOnAndZoomTo(new MPoint(0, 0), ZoomLadder.Resolution(10));
        return Nav.Drawn(map);
    }

    static double Level(Map map) => Math.Log2(ZoomLadder.TopResolution / map.Navigator.Viewport.Resolution);

    [Fact]
    public void Duration_zero_jumps_as_before()
    {
        var map = SizedMap();
        new CenterOnNode(() => _t).Update(map, new Coordinate(10, 0), duration: 0, trigger: true);
        Assert.Equal(SphericalMercator.FromLonLat(10, 0).x, map.Navigator.Viewport.CenterX, 3);
    }

    [Fact]
    public void CenterOn_glides_over_the_duration_and_lands()
    {
        var map = SizedMap();
        var node = new CenterOnNode(() => _t);
        var x = SphericalMercator.FromLonLat(10, 0).x;

        node.Update(map, new Coordinate(10, 0), duration: 2, transition: TweenerTransition.Linear, trigger: true);
        Assert.Equal(0, map.Navigator.Viewport.CenterX, 3);      // the trigger frame is the start

        _t = 1;
        node.Update(map, new Coordinate(10, 0), duration: 2, transition: TweenerTransition.Linear, trigger: true);
        Assert.Equal(x / 2, map.Navigator.Viewport.CenterX, 3);
        Assert.True(node.Moving);

        _t = 7;                                                   // a late frame lands, not short
        node.Update(map, new Coordinate(10, 0), duration: 2, transition: TweenerTransition.Linear, trigger: false);
        Assert.Equal(x, map.Navigator.Viewport.CenterX, 3);
        Assert.False(node.Moving);
    }

    [Fact]
    public void The_default_curve_is_Sine_InOut()
    {
        var map = SizedMap();
        var node = new CenterOnNode(() => _t);
        var x = SphericalMercator.FromLonLat(10, 0).x;
        node.Update(map, new Coordinate(10, 0), duration: 1, trigger: true);

        _t = 0.25;
        node.Update(map, new Coordinate(10, 0), duration: 1, trigger: true);
        var expected = x * TweenerFloat32.Tween(0.25f, TweenerTransition.Sine, TweenerMode.InOut);
        Assert.Equal(expected, map.Navigator.Viewport.CenterX, 0);
        Assert.InRange(map.Navigator.Viewport.CenterX, 1, x / 4 - 1);   // slower than linear at the start
    }

    [Fact]
    public void A_drag_on_the_way_stops_the_move_where_it_is()
    {
        var map = SizedMap();
        var node = new CenterOnNode(() => _t);
        node.Update(map, new Coordinate(10, 0), duration: 2, trigger: true);
        _t = 1;
        node.Update(map, new Coordinate(10, 0), duration: 2, trigger: true);

        map.Navigator.Drag(new MPoint(400, 300), new MPoint(450, 300));   // the mouse, between frames
        var dragged = map.Navigator.Viewport.CenterX;

        _t = 1.5;
        node.Update(map, new Coordinate(10, 0), duration: 2, trigger: true);
        Assert.Equal(dragged, map.Navigator.Viewport.CenterX);
        Assert.False(node.Moving);
    }

    [Fact]
    public void A_new_trigger_on_the_way_starts_from_where_the_view_is()
    {
        var map = SizedMap();
        var node = new CenterOnNode(() => _t);
        node.Update(map, new Coordinate(10, 0), duration: 2, transition: TweenerTransition.Linear, trigger: true);
        _t = 1;
        node.Update(map, new Coordinate(10, 0), duration: 2, transition: TweenerTransition.Linear, trigger: false);
        var halfway = map.Navigator.Viewport.CenterX;

        node.Update(map, new Coordinate(-10, 0), duration: 2, transition: TweenerTransition.Linear, trigger: true);
        Assert.Equal(halfway, map.Navigator.Viewport.CenterX, 3);
        _t = 2;
        node.Update(map, new Coordinate(-10, 0), duration: 2, transition: TweenerTransition.Linear, trigger: false);
        var target = SphericalMercator.FromLonLat(-10, 0).x;
        Assert.Equal((halfway + target) / 2, map.Navigator.Viewport.CenterX, 3);
    }

    [Fact]
    public void ZoomToLevel_eases_in_levels_not_in_resolution()
    {
        // From 10 to 2, linear: half the time is level 6. Mapsui's own would be ~level 3 (ViewAnimationFacts).
        var map = SizedMap();
        var node = new ZoomToLevelNode(() => _t);
        node.Update(map, 2, duration: 2, transition: TweenerTransition.Linear, trigger: true);
        Assert.Equal(10, Level(map), 6);

        _t = 1;
        node.Update(map, 2, duration: 2, transition: TweenerTransition.Linear, trigger: true);
        Assert.Equal(6, Level(map), 6);

        _t = 2;
        node.Update(map, 2, duration: 2, transition: TweenerTransition.Linear, trigger: true);
        Assert.Equal(2, Level(map), 6);
        Assert.False(node.Moving);
    }

    [Fact]
    public void The_wheel_on_the_way_stops_a_zoom()
    {
        var map = SizedMap();
        var node = new ZoomToLevelNode(() => _t);
        node.Update(map, 2, duration: 2, trigger: true);
        _t = 0.5;
        node.Update(map, 2, duration: 2, trigger: true);

        map.Navigator.ZoomTo(map.Navigator.Viewport.Resolution / 2);   // as a wheel notch lands
        var wheeled = map.Navigator.Viewport.Resolution;

        _t = 1;
        node.Update(map, 2, duration: 2, trigger: true);
        Assert.Equal(wheeled, map.Navigator.Viewport.Resolution);
        Assert.False(node.Moving);
    }

    [Fact]
    public void CenterOn_and_ZoomToLevel_chained_move_together()
    {
        // Each writes its own part of the view, so one does not read the other's write as a hand.
        var map = SizedMap();
        var center = new CenterOnNode(() => _t);
        var zoom = new ZoomToLevelNode(() => _t);
        for (var frame = 0; frame <= 60; frame++)
        {
            _t = frame / 60.0;
            zoom.Update(center.Update(map, new Coordinate(10, 0), duration: 1, trigger: true), 14, duration: 1, trigger: true);
        }

        Assert.Equal(SphericalMercator.FromLonLat(10, 0).x, map.Navigator.Viewport.CenterX, 3);
        Assert.Equal(14, Level(map), 6);
    }

    [Fact]
    public void A_drag_stops_the_zoom_of_a_chained_glide_too()
    {
        // Found in vvvv (2026-12-06): each node checked only its own part, so a drag (which keeps
        // the resolution) stopped CenterOn and ZoomToLevel kept zooming.
        var map = SizedMap();
        var center = new CenterOnNode(() => _t);
        var zoom = new ZoomToLevelNode(() => _t);
        void Frame() => zoom.Update(center.Update(map, new Coordinate(10, 0), duration: 2, trigger: true), 14, duration: 2, trigger: true);
        Frame();
        _t = 1; Frame();
        Assert.True(center.Moving && zoom.Moving);

        map.Navigator.Drag(new MPoint(400, 300), new MPoint(450, 300));
        var dragged = map.Navigator.Viewport;
        _t = 1.5; Frame();

        Assert.False(center.Moving);
        Assert.False(zoom.Moving);
        Assert.Equal(dragged.CenterX, map.Navigator.Viewport.CenterX);
        Assert.Equal(dragged.Resolution, map.Navigator.Viewport.Resolution);
    }

    [Fact]
    public void A_drag_stops_a_flight_after_a_glide()
    {
        // FlyTo downstream of CenterOn: its writes must not read as another hand to CenterOn either.
        var map = SizedMap();
        var center = new CenterOnNode(() => _t);
        var fly = new FlyToNode(() => _t);
        center.Update(map, new Coordinate(10, 0), duration: 1, trigger: true);
        fly.Update(center.Update(map, new Coordinate(10, 0), duration: 1, trigger: false), out _, new Coordinate(20, 10), 8, duration: 2, trigger: true);
        _t = 0.5;
        fly.Update(center.Update(map, new Coordinate(10, 0), duration: 1, trigger: false), out var flying, new Coordinate(20, 10), 8, duration: 2, trigger: true);
        Assert.True(flying);
    }

    [Fact]
    public void A_move_respects_the_maps_zoom_limit()
    {
        var mapNode = new MapNode();
        var map = mapNode.Update(out _, out _, maxZoomLevel: 12);
        map.Navigator.SetSize(800, 600);
        Nav.Drawn(map);
        var node = new ZoomToLevelNode(() => _t);
        for (var frame = 0; frame <= 30; frame++)
        {
            _t = frame / 30.0;
            mapNode.Update(out _, out _, maxZoomLevel: 12);
            node.Update(map, 18, duration: 1, trigger: true);
        }

        Assert.InRange(Level(map), 11.99, 12.01);
        Assert.False(node.Moving);
    }
}

/// <summary>
/// FlyTo: up, across and down, over vvvv's frame clock.
/// </summary>
public class FlyToTests
{
    double _t;

    static Map SizedMap()
    {
        var map = new Map();
        map.Navigator.SetSize(800, 600);
        map.Navigator.CenterOnAndZoomTo(new MPoint(SphericalMercator.FromLonLat(139.7, 35.68).x,
            SphericalMercator.FromLonLat(139.7, 35.68).y), ZoomLadder.Resolution(12));
        return Nav.Drawn(map);
    }

    static double Level(Map map) => Math.Log2(ZoomLadder.TopResolution / map.Navigator.Viewport.Resolution);

    [Fact]
    public void A_flight_lands_on_the_place_and_zoom()
    {
        var map = SizedMap();
        var node = new FlyToNode(() => _t);
        node.Update(map, out var flying, new Coordinate(135.5, 34.69), 11, duration: 3, trigger: true);
        Assert.True(flying);

        _t = 3.5;
        node.Update(map, out flying, new Coordinate(135.5, 34.69), 11, duration: 3, trigger: true);
        Assert.False(flying);
        var (x, y) = SphericalMercator.FromLonLat(135.5, 34.69);
        Assert.Equal(x, map.Navigator.Viewport.CenterX, 3);
        Assert.Equal(y, map.Navigator.Viewport.CenterY, 3);
        Assert.Equal(11, Level(map), 6);
    }

    [Fact]
    public void Over_a_long_way_it_rises_above_both_ends()
    {
        // Tokyo to London at zoom 12 both ends: half way, the view is far out.
        var map = SizedMap();
        var node = new FlyToNode(() => _t);
        node.Update(map, out _, new Coordinate(-0.12, 51.5), 12, duration: 4, transition: TweenerTransition.Linear, trigger: true);
        _t = 2;
        node.Update(map, out _, new Coordinate(-0.12, 51.5), 12, duration: 4, transition: TweenerTransition.Linear, trigger: true);
        Assert.InRange(Level(map), 0, 6);
    }

    [Fact]
    public void Duration_zero_jumps_there_in_the_same_frame()
    {
        // 0 is 0 (the maintainer, 2026-12-14): no time chosen by the distance, however far.
        var map = SizedMap();
        var node = new FlyToNode(() => _t);
        node.Update(map, out var flying, new Coordinate(-0.12, 51.5), 11, duration: 0, trigger: true);

        Assert.False(flying);
        var (x, y) = SphericalMercator.FromLonLat(-0.12, 51.5);
        Assert.Equal(x, map.Navigator.Viewport.CenterX, 3);
        Assert.Equal(y, map.Navigator.Viewport.CenterY, 3);
        Assert.Equal(11, Level(map), 6);
    }

    [Fact]
    public void A_drag_on_the_way_ends_the_flight_where_it_is()
    {
        var map = SizedMap();
        var node = new FlyToNode(() => _t);
        node.Update(map, out _, new Coordinate(135.5, 34.69), 11, duration: 2, trigger: true);
        _t = 1;
        node.Update(map, out _, new Coordinate(135.5, 34.69), 11, duration: 2, trigger: true);
        map.Navigator.Drag(new MPoint(400, 300), new MPoint(450, 300));
        var dragged = map.Navigator.Viewport;

        _t = 1.5;
        node.Update(map, out var flying, new Coordinate(135.5, 34.69), 11, duration: 2, trigger: true);
        Assert.False(flying);
        Assert.Equal(dragged.CenterX, map.Navigator.Viewport.CenterX);
        Assert.Equal(dragged.Resolution, map.Navigator.Viewport.Resolution);
    }

    [Fact]
    public void In_place_it_only_zooms()
    {
        var map = SizedMap();
        var x = map.Navigator.Viewport.CenterX;
        var node = new FlyToNode(() => _t);
        node.Update(map, out _, new Coordinate(139.7, 35.68), 16, duration: 1, trigger: true);
        _t = 0.5;
        node.Update(map, out _, new Coordinate(139.7, 35.68), 16, duration: 1, trigger: true);
        Assert.Equal(x, map.Navigator.Viewport.CenterX, 3);
        Assert.InRange(Level(map), 12.5, 15.5);
        _t = 1;
        node.Update(map, out _, new Coordinate(139.7, 35.68), 16, duration: 1, trigger: true);
        Assert.Equal(16, Level(map), 6);
    }

    [Fact]
    public void The_flight_is_continuous()
    {
        // No frame jumps more than a small share of the view: rising and falling are smooth.
        var map = SizedMap();
        var node = new FlyToNode(() => _t);
        double px = map.Navigator.Viewport.CenterX, pl = Level(map);
        for (var frame = 0; frame <= 240; frame++)
        {
            _t = frame / 60.0;
            node.Update(map, out _, new Coordinate(-0.12, 51.5), 12, duration: 4, trigger: true);
            var v = map.Navigator.Viewport;
            Assert.InRange(Math.Abs(v.CenterX - px) / (v.Resolution * v.Width), 0, 0.5);
            Assert.InRange(Math.Abs(Level(map) - pl), 0, 0.25);
            px = v.CenterX; pl = Level(map);
        }
        Assert.Equal(12, Level(map), 6);
    }
}
