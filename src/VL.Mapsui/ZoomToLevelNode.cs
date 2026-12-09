using System;
using Mapsui;
using VL.Core;
using VL.Core.Import;
using VL.Lib.Mathematics;
using VL.Lib.Animation;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line. The reasoning lives here.
//
// A process node with a Trigger since 2026-12-05, for the reason CenterOnNode gives: applied every
// frame, a zoom wired to an IOBox holds the view and the wheel cannot change it.
//
// Not map.Navigator.ZoomToLevel: on a map with no tile layer that is a silent no-op
// (2026-09-25, HowTo Draw a graticule). See ZoomLadder.
//
// Duration since 2026-12-06 (PLAN-NODES 2.14), as CenterOn's. The zoom eases in levels - log2 of
// the resolution - so each level takes the same time; Mapsui's own animation eases the resolution
// itself and rushes a deep zoom into its last moments (ViewAnimationFacts, ViewMove.cs).

/// <summary>
/// Zooms to a map zoom level each time Trigger turns on: 0 is the whole world, 19 is a building.
/// </summary>
/// <remarks>
/// With a Duration the view glides there; a drag or the wheel on the way stops it where it is.
/// </remarks>
[ProcessNode(Name = "ZoomToLevel", Category = "Mapsui.Navigate")]
public class ZoomToLevelNode
{
    readonly ViewTrigger _trigger = new();
    readonly ViewMove _move;

    /// <summary>Creates the node on vvvv's frame clock.</summary>
    public ZoomToLevelNode(NodeContext nodeContext)
    {
        var clock = Clocks.FrameClock;
        _move = new ViewMove(() => clock.Time.Seconds);
    }

    // For tests: no vvvv, a clock they turn by hand.
    internal ZoomToLevelNode(Func<double> now) => _move = new ViewMove(now);

    /// <summary>True while the view is on its way.</summary>
    internal bool Moving => _move.Running;

    /// <param name="map">The map to zoom.</param>
    /// <param name="zoomLevel">The zoom level, 0 to 22.</param>
    /// <param name="duration">Seconds the zoom takes. 0 jumps.</param>
    /// <param name="transition">The curve of the zoom, as on a Tweener.</param>
    /// <param name="mode">Where the curve eases: at the start (In), the end (Out) or both.</param>
    /// <param name="trigger">Zooms once when this turns on.</param>
    /// <returns>The same map.</returns>
    [return: Pin(Name = "Output")]
    public Map Update(
        Map map,
        int zoomLevel = 12,
        float duration = 0f,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] TweenerTransition transition = TweenerTransition.Sine,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] TweenerMode mode = TweenerMode.InOut,
        bool trigger = false)
    {
        if (map is null) return map!;
        var navigator = map.Navigator;

        if (_trigger.Fire(map, trigger))
        {
            var level = Math.Clamp(zoomLevel, 0, 22);
            if (duration <= 0)
            {
                _move.Stop();
                ZoomLadder.ZoomToLevel(navigator, level);
                NavigateNodes.Refresh(map, continuous: false);
                return map;
            }
            _move.Start(map, Math.Log2(navigator.Viewport.Resolution), 0,
                Math.Log2(ZoomLadder.ResolutionOf(navigator, level)), 0, duration, transition, mode);
            ViewLedger.Record(map);
        }

        if (_move.Step(map, ViewLedger.Untouched(map)) is { } at)
        {
            navigator.ZoomTo(Math.Pow(2, at.A));
            NavigateNodes.Refresh(map, continuous: !at.Last);
            ViewLedger.Record(map);
        }
        return map;
    }
}
