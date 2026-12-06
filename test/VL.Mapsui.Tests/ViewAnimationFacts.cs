using System.Threading;
using Mapsui;
using Mapsui.Animations;
using Xunit;

namespace VL.Mapsui.Tests;

// What Mapsui 4.1.9's own view animation does with no MapControl, measured before CenterOn and
// ZoomToLevel take a Duration (PLAN-NODES 2.14). Read first in the decompiled Navigator.SetViewport
// and ViewportAnimation, then run.

/// <summary>
/// Mapsui's Navigator animation, driven only by Navigator.UpdateAnimations, as the Map node drives it.
/// </summary>
public class ViewAnimationFacts
{
    static Navigator Sized()
    {
        var n = new Navigator();
        n.SetSize(800, 600);
        n.CenterOnAndZoomTo(new MPoint(0, 0), 1000);
        return n;
    }

    [Fact]
    public void It_runs_when_only_UpdateAnimations_is_called()
    {
        var n = Sized();
        n.CenterOn(10_000, 0, duration: 10_000, Easing.Linear);
        Assert.Equal(0, n.Viewport.CenterX);         // nothing moves until a frame ticks it

        Thread.Sleep(50);
        Assert.True(n.UpdateAnimations());
        Assert.InRange(n.Viewport.CenterX, 1, 9_999);
    }

    [Fact]
    public void Its_clock_is_the_system_clock_not_the_frame()
    {
        // No clock can be handed in: Animation.UpdateAnimations reads DateTime.Now. A patch that is
        // paused, or renders offline slower than real time, still sees the move finish in wall time.
        var n = Sized();
        n.CenterOn(10_000, 0, duration: 20, Easing.Linear);
        Thread.Sleep(100);
        n.UpdateAnimations();
        Assert.Equal(10_000, n.Viewport.CenterX);
    }

    [Fact]
    public void It_interpolates_the_resolution_linearly_so_a_deep_zoom_happens_at_the_end()
    {
        // Viewport + (end - start) * t: from 1000 m/px to 1 m/px, the half-way frame is at ~500 m/px,
        // one zoom level in of the ten - the other nine come in the last half of the time.
        // An easing that always answers 0.5 holds the animation at its half-way state.
        var n = Sized();
        n.ZoomTo(1, duration: 10_000, new Easing(_ => 0.5));
        Thread.Sleep(20);
        n.UpdateAnimations();
        Assert.Equal(500.5, n.Viewport.Resolution, 6);
    }

    [Fact]
    public void A_drag_ends_it()
    {
        var n = Sized();
        n.CenterOn(10_000, 0, duration: 10_000, Easing.Linear);
        n.Drag(new MPoint(100, 100), new MPoint(100, 100));
        Thread.Sleep(30);
        Assert.False(n.UpdateAnimations());
        Assert.Equal(0, n.Viewport.CenterX);
    }
}
