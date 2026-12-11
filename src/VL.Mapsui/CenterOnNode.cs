using System;
using Mapsui;
using Mapsui.Projections;
using Coordinate = NetTopologySuite.Geometries.Coordinate;
using VL.Core;
using VL.Core.Import;
using VL.Lib.Mathematics;
using VL.Lib.Animation;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line. The reasoning lives here.
//
// A process node with a Trigger since 2026-12-05 (docs/PLAN-NODES.md 1.6). It was a static method
// that centred the map every frame, so wired to an IOBox it held the view and the mouse could not
// move the map - the failure ZoomToLayer's comment already recorded for a help patch. VL.Globe's
// CenterOn has the same shape. The map's starting view is Map's Initial pins; this node moves it
// afterwards. The output keeps the name the static node had, so chains of Navigate nodes keep
// their links.
//
// Duration since 2026-12-06 (PLAN-NODES 2.14): seconds of vvvv's frame clock, 0 jumps (the default,
// so saved patches do not change), eased by vvvv's own TweenerTransition and TweenerMode as
// MovingPoints is. Sine InOut by default, not MovingPoints' Linear: a view move is one move that
// starts and stops, where a moving point follows a steady feed. ViewMove.cs says why not Mapsui's
// own Navigator animation.

/// <summary>
/// Puts a longitude/latitude at the centre of the view each time Trigger turns on.
/// </summary>
/// <remarks>
/// With a Duration the view glides there; a drag or the wheel on the way stops it where it is.
/// On a map with another SRID it does nothing: degrees need PROJ to reach that CRS.
/// </remarks>
[ProcessNode(Name = "CenterOn", Category = "Mapsui.Navigate")]
public class CenterOnNode
{
    readonly ViewTrigger _trigger = new();
    readonly ViewMove _move;

    /// <summary>Creates the node on vvvv's frame clock.</summary>
    public CenterOnNode(NodeContext nodeContext)
    {
        var clock = Clocks.FrameClock;
        _move = new ViewMove(() => clock.Time.Seconds);
    }

    // For tests: no vvvv, a clock they turn by hand.
    internal CenterOnNode(Func<double> now) => _move = new ViewMove(now);

    /// <summary>True while the view is on its way.</summary>
    internal bool Moving => _move.Running;

    /// <param name="map">The map to move.</param>
    /// <param name="center">Longitude (X) and latitude (Y) in degrees, WGS84. Unconnected: Trigger does nothing.</param>
    /// <param name="duration">Seconds the move takes. 0 jumps.</param>
    /// <param name="transition">The curve of the move, as on a Tweener.</param>
    /// <param name="mode">Where the curve eases: at the start (In), the end (Out) or both.</param>
    /// <param name="trigger">Moves once when this turns on.</param>
    /// <returns>The same map.</returns>
    [return: Pin(Name = "Output")]
    public Map Update(
        Map map,
        Coordinate? center = null,
        float duration = 0f,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] TweenerTransition transition = TweenerTransition.Sine,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] TweenerMode mode = TweenerMode.InOut,
        bool trigger = false)
    {
        if (map is null) return map!;
        var navigator = map.Navigator;

        // On a map with another SRID (phase 3's small version) degrees have nowhere to go.
        if (_trigger.Fire(map, trigger) && center is not null && MapCrs.IsWebMercator(MapCrs.Of(map)))
        {
            var (x, y) = SphericalMercator.FromLonLat(center.X, center.Y);
            if (duration <= 0)
            {
                _move.Stop();
                navigator.CenterOn(x, y);
                NavigateNodes.Refresh(map, continuous: false);
                return map;
            }
            var v = navigator.Viewport;
            _move.Start(map, v.CenterX, v.CenterY, x, y, duration, transition, mode);
            ViewLedger.Record(map);
        }

        if (_move.Step(map, ViewLedger.Untouched(map)) is { } at)
        {
            navigator.CenterOn(at.A, at.B);
            NavigateNodes.Refresh(map, continuous: !at.Last);
            ViewLedger.Record(map);
        }
        return map;
    }
}
