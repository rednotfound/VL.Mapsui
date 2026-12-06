using System;
using Mapsui;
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
        new CenterOnNode(() => _t).Update(map, 10, 0, duration: 0, trigger: true);
        Assert.Equal(SphericalMercator.FromLonLat(10, 0).x, map.Navigator.Viewport.CenterX, 3);
    }

    [Fact]
    public void CenterOn_glides_over_the_duration_and_lands()
    {
        var map = SizedMap();
        var node = new CenterOnNode(() => _t);
        var x = SphericalMercator.FromLonLat(10, 0).x;

        node.Update(map, 10, 0, duration: 2, transition: TweenerTransition.Linear, trigger: true);
        Assert.Equal(0, map.Navigator.Viewport.CenterX, 3);      // the trigger frame is the start

        _t = 1;
        node.Update(map, 10, 0, duration: 2, transition: TweenerTransition.Linear, trigger: true);
        Assert.Equal(x / 2, map.Navigator.Viewport.CenterX, 3);
        Assert.True(node.Moving);

        _t = 7;                                                   // a late frame lands, not short
        node.Update(map, 10, 0, duration: 2, transition: TweenerTransition.Linear, trigger: false);
        Assert.Equal(x, map.Navigator.Viewport.CenterX, 3);
        Assert.False(node.Moving);
    }

    [Fact]
    public void The_default_curve_is_Sine_InOut()
    {
        var map = SizedMap();
        var node = new CenterOnNode(() => _t);
        var x = SphericalMercator.FromLonLat(10, 0).x;
        node.Update(map, 10, 0, duration: 1, trigger: true);

        _t = 0.25;
        node.Update(map, 10, 0, duration: 1, trigger: true);
        var expected = x * TweenerFloat32.Tween(0.25f, TweenerTransition.Sine, TweenerMode.InOut);
        Assert.Equal(expected, map.Navigator.Viewport.CenterX, 0);
        Assert.InRange(map.Navigator.Viewport.CenterX, 1, x / 4 - 1);   // slower than linear at the start
    }

    [Fact]
    public void A_drag_on_the_way_stops_the_move_where_it_is()
    {
        var map = SizedMap();
        var node = new CenterOnNode(() => _t);
        node.Update(map, 10, 0, duration: 2, trigger: true);
        _t = 1;
        node.Update(map, 10, 0, duration: 2, trigger: true);

        map.Navigator.Drag(new MPoint(400, 300), new MPoint(450, 300));   // the mouse, between frames
        var dragged = map.Navigator.Viewport.CenterX;

        _t = 1.5;
        node.Update(map, 10, 0, duration: 2, trigger: true);
        Assert.Equal(dragged, map.Navigator.Viewport.CenterX);
        Assert.False(node.Moving);
    }

    [Fact]
    public void A_new_trigger_on_the_way_starts_from_where_the_view_is()
    {
        var map = SizedMap();
        var node = new CenterOnNode(() => _t);
        node.Update(map, 10, 0, duration: 2, transition: TweenerTransition.Linear, trigger: true);
        _t = 1;
        node.Update(map, 10, 0, duration: 2, transition: TweenerTransition.Linear, trigger: false);
        var halfway = map.Navigator.Viewport.CenterX;

        node.Update(map, -10, 0, duration: 2, transition: TweenerTransition.Linear, trigger: true);
        Assert.Equal(halfway, map.Navigator.Viewport.CenterX, 3);
        _t = 2;
        node.Update(map, -10, 0, duration: 2, transition: TweenerTransition.Linear, trigger: false);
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
            zoom.Update(center.Update(map, 10, 0, duration: 1, trigger: true), 14, duration: 1, trigger: true);
        }

        Assert.Equal(SphericalMercator.FromLonLat(10, 0).x, map.Navigator.Viewport.CenterX, 3);
        Assert.Equal(14, Level(map), 6);
    }

    [Fact]
    public void A_move_respects_the_maps_zoom_limit()
    {
        var mapNode = new MapNode();
        var map = mapNode.Update(out _, maxZoomLevel: 12);
        map.Navigator.SetSize(800, 600);
        Nav.Drawn(map);
        var node = new ZoomToLevelNode(() => _t);
        for (var frame = 0; frame <= 30; frame++)
        {
            _t = frame / 30.0;
            mapNode.Update(out _, maxZoomLevel: 12);
            node.Update(map, 18, duration: 1, trigger: true);
        }

        Assert.InRange(Level(map), 11.99, 12.01);
        Assert.False(node.Moving);
    }
}
