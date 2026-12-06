using System;
using System.Runtime.CompilerServices;
using Mapsui;

namespace VL.Mapsui;

// Where this package's view moves last left each map's view, so a move can tell its own and its
// neighbours' writes from another hand's (PLAN-NODES 2.14, found in vvvv 2026-12-06).
//
// Each move first compared only its own part of the view - CenterOn the centre, ZoomToLevel the
// resolution - so CenterOn and ZoomToLevel chained would not read each other's writes as a hand.
// But a drag keeps the resolution, so it stopped CenterOn and ZoomToLevel zoomed on. Now every
// write by CenterOn, ZoomToLevel or FlyTo records the whole view (centre and resolution, read back
// after the Map's limits) on the map; each move compares the view with that record before it
// writes. A chain's nodes write one after another and each records, so they agree; a drag or the
// wheel between two frames leaves a view no record holds, and every move on that map stops.

/// <summary>
/// The view as this package's moves last left it, per map.
/// </summary>
internal static class ViewLedger
{
    const double Tolerance = 1e-9;

    sealed class Entry { public double X, Y, Resolution; }

    static readonly ConditionalWeakTable<Map, Entry> _left = new();

    /// <summary>Records the map's view as it is now: a move just wrote it, or is starting from it.</summary>
    public static void Record(Map map)
    {
        var v = map.Navigator.Viewport;
        var e = _left.GetOrCreateValue(map);
        e.X = v.CenterX; e.Y = v.CenterY; e.Resolution = v.Resolution;
    }

    /// <summary>True when the view is still as a move last left it - nobody else has moved it.</summary>
    public static bool Untouched(Map map)
    {
        if (!_left.TryGetValue(map, out var e)) return false;
        var v = map.Navigator.Viewport;
        return Near(v.CenterX, e.X) && Near(v.CenterY, e.Y) && Near(v.Resolution, e.Resolution);
    }

    static bool Near(double x, double y) => Math.Abs(x - y) <= Tolerance * Math.Max(1, Math.Max(Math.Abs(x), Math.Abs(y)));
}
