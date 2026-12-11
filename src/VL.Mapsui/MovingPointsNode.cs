using System;
using System.Collections.Generic;
using System.Linq;
using VL.Core;
using VL.Core.Import;
using VL.Lib.Animation;
using VL.Lib.Mathematics;

using ILayer = global::Mapsui.Layers.ILayer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using MapsuiFeature = global::Mapsui.IFeature;
using IStyle = global::Mapsui.Styles.IStyle;
using SphericalMercator = global::Mapsui.Projections.SphericalMercator;
using NtsFeature = NetTopologySuite.Features.Feature;
using NtsPoint = NetTopologySuite.Geometries.Point;
using Coordinate = NetTopologySuite.Geometries.Coordinate;

namespace VL.Mapsui;

// PLAN-NODES 2.12, moving points: vehicles, people, anything whose position arrives again and
// again. Mapsui 4.1.9 has AnimatedPointLayer for it, and it is NOT used here (the maintainer's
// call, 2026-12-05, after AnimatedPointFacts measured it): a point not drawn within one duration
// never arrives, a retarget mid-move jumps back to the old target, DistanceThreshold freezes a
// point instead of jumping it, a point gone from the data is never removed, points without an ID
// pile up, and the clock is the system's. Only its idea is kept: match by an ID attribute, slide
// from where the point is to where it is now said to be.
//
// What is ours instead:
// - The clock is vvvv's frame clock (Clocks.FrameClock), so a paused or offline-rendered
//   patch moves its points with everything else in it. Tests hand in their own clock.
// - A move starts from where the point IS, so a new position mid-move bends the path, not a jump.
// - Progress is clamped: a late frame lands the point on its target, never short of it.
// - Linear by default, not Mapsui's CubicOut: positions from a feed arrive at a steady interval,
//   and with Duration equal to that interval a linear slide is continuous motion; an ease-out
//   stops at every update. Other curves are optional pins (the maintainer, 2026-12-06: "插值是不是
//   可以选"), typed with vvvv's own TweenerTransition and TweenerMode and computed by vvvv's
//   TweenerFloat32.Tween, so the choice reads as it does on a Tweener.
// - A point missing from the input is gone from the layer the same frame.
// - Positions are written into the features the layer already holds; the layer and its feature
//   list are rebuilt only when points come or go, so a frame of movement builds nothing.
//
// The features are GeometryFeatures holding an NTS Point of their own (never the patch's), so Pick
// hands them back as it does FeatureLayer's.
//
// Why a node at all (the maintainer asked, 2026-12-11; NOTES): vvvv animates by Damper or Tweener on
// the data, and for one point or a list that never changes that is enough - FeatureLayer takes a
// new set every frame cheaply (1000 points 1.2 ms a frame, layer kept). What a Damper cannot do is
// follow a point by WHO it is: its state is per slot, so a feed where trackers come and go or reorder
// swaps them (vvvv forum, "a spread of animation slots"). Matching by Key is this node's job, and its
// help shows exactly that: trains on a loop, one taken off the middle of the list.

/// <summary>
/// Draws points that slide to their new position each time it changes.
/// </summary>
/// <remarks>
/// For feeds where points come, go and change places in the list: each is matched by its Key attribute.
/// For one point, or a list that never changes, a Damper on the position does as well.
/// </remarks>
[ProcessNode(Name = "MovingPoints", Category = "Mapsui.Layers")]
public class MovingPointsNode : IDisposable
{
    readonly Func<double> _now;
    readonly Dictionary<object, Mover> _movers = new();
    MemoryLayer? _layer;
    IStyle? _style;
    string _name = string.Empty;
    int _mapSrid = MapCrs.WebMercator;

    /// <summary>Layers built by this node. It should settle at 1 and stay there.</summary>
    internal int LayersBuilt { get; private set; }

    /// <summary>How often the layer's feature list was replaced: only when points come or go.</summary>
    internal int FeatureSetsBuilt { get; private set; }

    /// <summary>Creates the node on vvvv's frame clock.</summary>
    public MovingPointsNode(NodeContext nodeContext)
    {
        var clock = Clocks.FrameClock;
        _now = () => clock.Time.Seconds;
    }

    // For tests: no vvvv, a clock they turn by hand.
    internal MovingPointsNode(Func<double> now) => _now = now;

    sealed class Mover
    {
        public required GeometryFeature Feature;
        public required NtsPoint Point;
        public double StartX, StartY, EndX, EndY;
        public double StartTime, Duration;
        public bool Moving;
    }

    /// <summary>
    /// Configures the layer of moving points.
    /// </summary>
    /// <param name="success">False while some points are not drawn or jump instead of moving.</param>
    /// <param name="errorMessage">Which points are not drawn or jump, and why; empty when all move.</param>
    /// <param name="features">The points, in longitude and latitude, each with its Key attribute.</param>
    /// <param name="key">The attribute that says which point is which from one update to the next.</param>
    /// <param name="style">How to draw them. Unconnected gives a default style.</param>
    /// <param name="duration">Seconds a point takes to reach a new position. 0 jumps.</param>
    /// <param name="transition">The curve of a move, as on a Tweener. Linear keeps a steady speed.</param>
    /// <param name="mode">Where the curve eases: at the start (In), the end (Out) or both.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as Pick and LayerInfo report it.</param>
    /// <param name="enabled">Hides the layer while off, without rebuilding it.</param>
    /// <returns>The layer, for a Map's Layers, or nothing while there are no points.</returns>
    public ILayer? Update(
        out bool success,
        out string errorMessage,
        IEnumerable<NtsFeature>? features = null,
        string key = "ID",
        IStyle? style = null,
        float duration = 1f,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] TweenerTransition transition = TweenerTransition.Linear,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] TweenerMode mode = TweenerMode.InOut,
        float opacity = 1f,
        string name = "Moving Points",
        bool enabled = true)
    {
        var now = _now();
        var incoming = features?.Where(f => f?.Geometry is not null && !f.Geometry.IsEmpty).ToArray() ?? Array.Empty<NtsFeature>();

        // On a map with another SRID (MapCrs, one frame late) points in that SRID are drawn as they
        // are. A new SRID starts every point afresh: the old positions are another CRS's numbers.
        var mapSrid = MapCrs.Of(_layer);
        if (mapSrid != _mapSrid)
        {
            _movers.Clear();
            _mapSrid = mapSrid;
        }

        int notPoints = 0, foreign = 0, unkeyed = 0, shared = 0;
        var seen = new HashSet<object>();
        var order = new List<Mover>(incoming.Length);
        var membershipChanged = false;

        for (var i = 0; i < incoming.Length; i++)
        {
            var f = incoming[i];
            if (f.Geometry is not NtsPoint p) { notPoints++; continue; }
            if (!GeometryLayerNode.CanDraw(p, mapSrid)) { foreign++; continue; }

            var (x, y) = !MapCrs.IsWebMercator(mapSrid) || GeometryLayerNode.IsWebMercator(p.SRID) ? (p.X, p.Y) : SphericalMercator.FromLonLat(p.X, p.Y);

            // No key, or a key already taken this frame: the point still draws, matched by its
            // place in the input, and jumps rather than slides - sliding it would be a guess.
            var id = KeyOf(f, key);
            var jumps = false;
            if (id is null) { unkeyed++; id = new Unkeyed(i); jumps = true; }
            else if (seen.Contains(id)) { shared++; id = new Unkeyed(i); jumps = true; }
            seen.Add(id);

            if (!_movers.TryGetValue(id, out var m))
            {
                var point = new NtsPoint(x, y) { SRID = mapSrid };
                m = new Mover { Feature = new GeometryFeature(point), Point = point, StartX = x, StartY = y, EndX = x, EndY = y };
                _movers.Add(id, m);
                membershipChanged = true;
            }
            else if (x != m.EndX || y != m.EndY)
            {
                m.StartX = m.Point.X;
                m.StartY = m.Point.Y;
                m.EndX = x;
                m.EndY = y;
                m.StartTime = now;
                m.Duration = jumps ? 0 : Math.Max(0, duration);
                m.Moving = true;
            }

            CopyAttributes(f, m.Feature);
            order.Add(m);
        }

        // Points gone from the input are gone from the layer, this frame.
        if (_movers.Count != seen.Count)
        {
            foreach (var gone in _movers.Keys.Where(k => !seen.Contains(k)).ToList())
                _movers.Remove(gone);
            membershipChanged = true;
        }

        Outcome.Set(Problem(order.Count, notPoints, foreign, unkeyed, shared, key, mapSrid), out success, out errorMessage);

        // Kept, empty, while points wait for the map's SRID: no layer would never hear it (MapCrs).
        if (order.Count == 0 && foreign == 0)
        {
            Release();
            return null;
        }

        if (_layer is null)
        {
            // Pickable, as FeatureLayer's: a vehicle on a map is there to be clicked.
            _layer = new MemoryLayer(name) { IsMapInfoLayer = true };
            _name = name;
            LayersBuilt++;
            membershipChanged = true;
        }
        else if (name != _name)
        {
            _layer.Name = name;
            _name = name;
        }

        foreach (var m in order)
            Advance(m, now, transition, mode);

        if (membershipChanged || !SameOrder(order))
        {
            _layer.Features = order.Select(m => (MapsuiFeature)m.Feature).ToArray();
            _layer.DataHasChanged();
            FeatureSetsBuilt++;
        }
        // Movement itself needs no DataHasChanged: ToSkiaLayer draws every frame and reads the
        // positions written above. Raising it per frame would make the Map refresh per frame.

        var wanted = style ?? Styles.Default;
        if (!ReferenceEquals(wanted, _style))
        {
            _layer.Style = wanted;
            _style = wanted;
        }

        _layer.Enabled = enabled;
        _layer.Opacity = Math.Clamp(opacity, 0f, 1f);
        MapCrs.MarkBuilt(_layer, mapSrid);
        return _layer;
    }

    static void Advance(Mover m, double now, TweenerTransition transition, TweenerMode mode)
    {
        if (!m.Moving) return;

        var t = m.Duration <= 0 ? 1 : (now - m.StartTime) / m.Duration;
        if (t >= 1)
        {
            t = 1;
            m.Moving = false;
        }
        else if (t < 0) t = 0;
        else if (transition != TweenerTransition.Linear) t = TweenerFloat32.Tween((float)t, transition, mode);

        m.Point.X = m.StartX + (m.EndX - m.StartX) * t;
        m.Point.Y = m.StartY + (m.EndY - m.StartY) * t;
        m.Point.GeometryChanged();   // the envelope behind the feature's Extent is cached
    }

    bool SameOrder(List<Mover> order)
    {
        if (_layer?.Features is not MapsuiFeature[] held || held.Length != order.Count) return false;
        for (var i = 0; i < held.Length; i++)
            if (!ReferenceEquals(held[i], order[i].Feature)) return false;
        return true;
    }

    static object? KeyOf(NtsFeature f, string key)
    {
        if (string.IsNullOrEmpty(key) || f.Attributes is null || !f.Attributes.Exists(key)) return null;
        return f.Attributes[key];
    }

    static void CopyAttributes(NtsFeature from, GeometryFeature to)
    {
        if (from.Attributes is null) return;
        foreach (var n in from.Attributes.GetNames())
            to[n] = from.Attributes[n];
    }

    // A point with no key of its own is known by its place in the input.
    sealed record Unkeyed(int Index);

    // A point that jumps instead of moving is a failure too: the node did not do what it is for.
    // Each kind is one short fact; several are joined, so none hides behind another.
    static string? Problem(int drawn, int notPoints, int foreign, int unkeyed, int shared, string key, int mapSrid)
    {
        var all = drawn + notPoints + foreign;
        var parts = new List<string>();
        if (notPoints > 0)
            parts.Add(Outcome.NotDrawn(notPoints, all, "not points"));
        if (foreign > 0)
            parts.Add(Outcome.NotDrawn(foreign, all, MapCrs.IsWebMercator(mapSrid)
                ? "SRID not 4326 or 3857"
                : $"SRID not the map's {MapCrs.Code(mapSrid)}"));
        if (unkeyed > 0)
            parts.Add($"{unkeyed} of {all} jump: no '{key}' attribute");
        if (shared > 0)
            parts.Add($"{shared} of {all} jump: '{key}' used twice");
        return parts.Count == 0 ? null : string.Join("; ", parts);
    }

    void Release()
    {
        _layer?.Dispose();
        _layer = null;
        _style = null;
        _name = string.Empty;
        _mapSrid = MapCrs.WebMercator;
    }

    /// <summary>Releases the layer.</summary>
    public void Dispose() => Release();
}
