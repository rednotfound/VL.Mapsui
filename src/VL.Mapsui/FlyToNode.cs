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
// PLAN-NODES 2.14, Mapsui's "fly to" sample (2026-12-06). CenterOn and ZoomToLevel chained with a
// Duration glide straight there; over a long way that crosses the map at the target's zoom, a blur
// of tiles. A flight rises, crosses and comes down. VL.Globe has FlyTo with the same pins and the
// same path, so a patch moved between the two packages keeps its wiring.
//
// The path is van Wijk and Nuij's ("Smooth and efficient zooming and panning", 2003), as MapLibre's
// flyTo, rho 1.42: here on the flat Web Mercator plane, which is where the paper's formulas live.
// Not Mapsui's Navigator.FlyTo: it doubles the resolution once at most whatever the distance, its
// clock is DateTime.Now and its centre eases separately from its zoom (FlyToAnimation, decompiled).
//
// The time is eased by vvvv's tweener curves, optional pins as CenterOn's, Sine InOut when unset.
// Duration 0 is a jump, as CenterOn's and ZoomToLevel's, and as MapLibre, Cesium and OpenLayers read
// a duration of 0. Until 2026-12-14 it chose a time by the distance (S / 1.2 seconds, at most 10),
// wrongly credited to MapLibre: MapLibre does that only when no duration is given at all. The
// maintainer: "0 就是 0", and no automatic time. A drag, the wheel or another node on the way ends
// the flight where it is.

/// <summary>
/// Flies to a place each time Trigger turns on: up, across and down, as MapLibre's flyTo.
/// </summary>
/// <remarks>
/// A drag or the wheel during the flight ends it where it is.
/// On a map with another SRID it does nothing: degrees need PROJ to reach that CRS.
/// </remarks>
[ProcessNode(Name = "FlyTo", Category = "Mapsui.Navigate")]
public class FlyToNode
{
    readonly ViewTrigger _trigger = new();
    readonly Func<double> _now;
    Flight? _flight;
    Map? _map;
    double _startTime;
    TweenerTransition _transition;
    TweenerMode _mode;

    /// <summary>Creates the node on vvvv's frame clock.</summary>
    public FlyToNode(NodeContext nodeContext)
    {
        var clock = Clocks.FrameClock;
        _now = () => clock.Time.Seconds;
    }

    // For tests: no vvvv, a clock they turn by hand.
    internal FlyToNode(Func<double> now) => _now = now;

    /// <summary>The flight under way, for tests.</summary>
    internal Flight? Current => _flight;

    /// <param name="map">The map to move.</param>
    /// <param name="flying">True while on the way.</param>
    /// <param name="center">Longitude (X) and latitude (Y) to arrive at, WGS84. Unconnected: Trigger does nothing.</param>
    /// <param name="zoomLevel">The zoom level to arrive at, as ZoomToLevel's.</param>
    /// <param name="duration">Seconds the flight takes. 0 jumps there.</param>
    /// <param name="transition">The curve of the flight's time, as on a Tweener.</param>
    /// <param name="mode">Where the curve eases: at the start (In), the end (Out) or both.</param>
    /// <param name="trigger">Starts a flight when this turns on.</param>
    /// <returns>The same map.</returns>
    [return: Pin(Name = "Output")]
    public Map Update(
        Map map,
        out bool flying,
        Coordinate? center = null,
        int zoomLevel = 12,
        float duration = 0f,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] TweenerTransition transition = TweenerTransition.Sine,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] TweenerMode mode = TweenerMode.InOut,
        bool trigger = false)
    {
        flying = false;
        if (map is null) return map!;
        var navigator = map.Navigator;
        var v = navigator.Viewport;

        // On a map with another SRID (phase 3's small version) degrees have nowhere to go.
        if (_trigger.Fire(map, trigger) && center is not null && MapCrs.IsWebMercator(MapCrs.Of(map)))
        {
            var (x, y) = SphericalMercator.FromLonLat(center.X, center.Y);
            var res = ZoomLadder.ResolutionOf(navigator, Math.Clamp(zoomLevel, 0, 22));
            _flight = new Flight(v.CenterX, v.CenterY, v.Resolution, x, y, res, Math.Max(1, v.Width), duration);
            _map = map;
            _startTime = _now();
            _transition = transition;
            _mode = mode;
            ViewLedger.Record(map);
        }

        if (_flight is null) return map;
        if (!ReferenceEquals(map, _map) || !ViewLedger.Untouched(map))
        {
            _flight = null;   // another hand moved the view
            return map;
        }

        var t = _flight.Duration <= 0 ? 1 : (_now() - _startTime) / _flight.Duration;
        var last = t >= 1;
        if (last) t = 1;
        else if (t < 0) t = 0;
        else if (_transition != TweenerTransition.Linear) t = TweenerFloat32.Tween((float)t, _transition, _mode);

        var at = _flight.At(t);
        navigator.CenterOnAndZoomTo(new MPoint(at.X, at.Y), at.Resolution);
        NavigateNodes.Refresh(map, continuous: !last);
        ViewLedger.Record(map);

        if (last) _flight = null;
        else flying = true;
        return map;
    }

    /// <summary>
    /// van Wijk and Nuij's path on the plane: the view's width and centre for a share of the way.
    /// </summary>
    // maplibre-gl-js src/ui/camera.ts flyTo: w is the width of the view in world units, u the
    // distance covered, S the length of the path; the same code as VL.Globe's Flight, without the
    // sphere.
    internal sealed class Flight
    {
        const double Rho = 1.42, Rho2 = Rho * Rho;
        readonly double _x0, _y0, _x1, _y1, _res0, _res1, _w0, _u1, _r0, _sign;
        readonly bool _straight;

        /// <summary>The path's length in van Wijk's units, the screens the flight crosses.</summary>
        public double S { get; }

        /// <summary>Seconds the flight takes.</summary>
        public double Duration { get; }

        public Flight(double x0, double y0, double res0, double x1, double y1, double res1, double widthPx, double seconds)
        {
            (_x0, _y0, _x1, _y1, _res0, _res1) = (x0, y0, x1, y1, res0, res1);
            _w0 = res0 * widthPx;
            var w1 = res1 * widthPx;
            _u1 = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            double s;
            if (_u1 < 1e-6 * Math.Min(_w0, w1))
            {
                _straight = true;
                _sign = w1 < _w0 ? -1 : 1;
                s = Math.Abs(Math.Log(w1 / _w0)) / Rho;
            }
            else
            {
                double b0 = (w1 * w1 - _w0 * _w0 + Rho2 * Rho2 * _u1 * _u1) / (2 * _w0 * Rho2 * _u1);
                double b1 = (w1 * w1 - _w0 * _w0 - Rho2 * Rho2 * _u1 * _u1) / (2 * w1 * Rho2 * _u1);
                _r0 = Math.Log(Math.Sqrt(b0 * b0 + 1) - b0);
                double r1 = Math.Log(Math.Sqrt(b1 * b1 + 1) - b1);
                s = (r1 - _r0) / Rho;
            }
            S = double.IsFinite(s) ? s : 0;
            Duration = Math.Max(0, seconds);
        }

        /// <summary>The centre and resolution at a share k (0 to 1) of the way.</summary>
        public (double X, double Y, double Resolution) At(double k)
        {
            if (k >= 1) return (_x1, _y1, _res1);
            if (k <= 0) return (_x0, _y0, _res0);
            double s = k * S, scale, share;
            if (_straight || S == 0)
            {
                scale = S == 0 ? 1 + k * (_res1 / _res0 - 1) : Math.Exp(_sign * Rho * s);
                share = k;
            }
            else
            {
                scale = Math.Cosh(_r0) / Math.Cosh(Rho * s + _r0);
                double u = _w0 * (Math.Cosh(_r0) * Math.Tanh(Rho * s + _r0) - Math.Sinh(_r0)) / Rho2;
                share = Math.Clamp(u / _u1, 0, 1);
            }
            return (_x0 + (_x1 - _x0) * share, _y0 + (_y1 - _y0) * share, _res0 * scale);
        }
    }
}
