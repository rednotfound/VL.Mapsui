using System;
using VL.Lib.Mathematics;

namespace VL.Mapsui;

// One eased move of part of the view, for CenterOn (the centre, x and y) and ZoomToLevel (the zoom,
// as log2 of the resolution). PLAN-NODES 2.14.
//
// Not Mapsui's Navigator animation, though it runs here (ViewAnimationFacts): its clock is
// DateTime.Now, so a paused or offline-rendered patch sees the view finish in wall time while
// MovingPoints follows vvvv's frame clock; and it interpolates the resolution itself, so a zoom from
// level 2 to 12 spends half the time on the first level and rushes the other nine. Here the zoom
// moves in levels (log of the resolution), at a steady rate, as MapLibre's easeTo does.
//
// A move ends early when something else changed the view since the last frame - a drag, the wheel:
// the node asks ViewLedger whether the view is still as this package's moves left it.

/// <summary>
/// Two numbers of the view eased from where they are to a target over seconds of a clock.
/// </summary>
internal sealed class ViewMove
{
    readonly Func<double> _now;
    double _startTime, _seconds;
    double _fromA, _fromB, _toA, _toB;
    TweenerTransition _transition;
    TweenerMode _mode;
    object? _owner;

    public ViewMove(Func<double> now) => _now = now;

    /// <summary>True while a move is under way.</summary>
    public bool Running { get; private set; }

    /// <summary>Starts a move from (a, b) to (toA, toB); owner is the map, so a new map ends it.</summary>
    public void Start(object owner, double a, double b, double toA, double toB, double seconds,
        TweenerTransition transition, TweenerMode mode)
    {
        _owner = owner;
        _fromA = a; _fromB = b; _toA = toA; _toB = toB;
        _startTime = _now();
        _seconds = seconds;
        _transition = transition;
        _mode = mode;
        Running = true;
    }

    /// <summary>
    /// Where the view should be this frame, or null when no move is running or another hand moved it.
    /// </summary>
    public (double A, double B, bool Last)? Step(object owner, bool untouched)
    {
        if (!Running) return null;
        if (!ReferenceEquals(owner, _owner) || !untouched)
        {
            Running = false;
            return null;
        }

        var t = _seconds <= 0 ? 1 : (_now() - _startTime) / _seconds;
        if (t >= 1)
        {
            Running = false;
            return (_toA, _toB, true);
        }
        if (t < 0) t = 0;
        else if (_transition != TweenerTransition.Linear) t = TweenerFloat32.Tween((float)t, _transition, _mode);

        return (_fromA + (_toA - _fromA) * t, _fromB + (_toB - _fromB) * t, false);
    }

    /// <summary>Ends a move under way where it is.</summary>
    public void Stop() => Running = false;

}
