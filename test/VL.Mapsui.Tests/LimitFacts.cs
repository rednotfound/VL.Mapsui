using System;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Limiting;
using Xunit;

namespace VL.Mapsui.Tests;

// What Mapsui 4.1.9 does with navigation limits, measured before Map gained its limit pins (PLAN-NODES
// 2.10). The Navigator clamps every viewport it sets through its Limiter, with OverridePanBounds and
// OverrideZoomBounds; ViewportLimiterKeepWithinExtent keeps the whole view inside the bounds (MapLibre's
// and Leaflet's maxBounds), the default ViewportLimiter only the centre.

/// <summary>
/// Mapsui's navigation limits, as the library behaves without any of our code.
/// </summary>
public class LimitFacts
{
    static Navigator Sized()
    {
        var n = new Navigator();
        n.SetSize(800, 600);
        n.ZoomTo(1000);
        n.CenterOn(0, 0);
        return n;
    }

    [Fact]
    public void Zoom_bounds_clamp_a_zoom_to_beyond_them()
    {
        var n = Sized();
        n.OverrideZoomBounds = new MMinMax(10, 5000);   // Min is the deepest zoom: the smallest resolution

        n.ZoomTo(1);
        Assert.Equal(10, n.Viewport.Resolution);
        n.ZoomTo(1e6);
        Assert.Equal(5000, n.Viewport.Resolution);
    }

    [Fact]
    public void Keep_within_extent_keeps_the_whole_view_inside_the_bounds()
    {
        var n = Sized();
        n.Limiter = new ViewportLimiterKeepWithinExtent();
        n.OverridePanBounds = new MRect(0, 0, 2_000_000, 2_000_000);

        n.CenterOn(-5_000_000, -5_000_000);

        var e = n.Viewport.ToExtent();
        Assert.True(e.Left >= -1e-6 && e.Bottom >= -1e-6, $"{e}");
    }

    [Fact]
    public void Keep_within_extent_zooms_in_until_the_bounds_fill_the_view()
    {
        var n = Sized();
        n.Limiter = new ViewportLimiterKeepWithinExtent();
        n.OverridePanBounds = new MRect(0, 0, 80_000, 60_000);   // 800 x 600 px at 100 m

        n.ZoomTo(1000);

        Assert.Equal(100, n.Viewport.Resolution, precision: 6);
    }

    [Fact]
    public void A_drag_is_clamped()
    {
        var n = Sized();
        n.Limiter = new ViewportLimiterKeepWithinExtent();
        n.OverridePanBounds = new MRect(-400_000, -300_000, 400_000, 300_000);   // the view exactly

        n.Drag(new MPoint(700, 300), new MPoint(100, 300));

        Assert.Equal(0, n.Viewport.CenterX, precision: 6);
    }

    [Fact]
    public void Changing_the_limits_does_not_clamp_the_view_that_is_already_there()
    {
        // So a node changing them must set the viewport again (SetViewport with no duration limits it).
        var n = Sized();
        n.OverrideZoomBounds = new MMinMax(10, 500);
        Assert.Equal(1000, n.Viewport.Resolution);

        n.SetViewport(n.Viewport);
        Assert.Equal(500, n.Viewport.Resolution);
    }

    [Fact]
    public void A_wheel_animation_ends_inside_the_zoom_bounds()
    {
        var n = Sized();
        n.OverrideZoomBounds = new MMinMax(800, 5000);
        n.MouseWheelAnimation.Duration = 0;

        for (int i = 0; i < 5; i++) n.MouseWheelZoom(120, new MPoint(400, 300));
        for (int i = 0; i < 10; i++) n.UpdateAnimations();

        Assert.True(n.Viewport.Resolution >= 800 - 1e-6, $"{n.Viewport.Resolution}");
    }
}
