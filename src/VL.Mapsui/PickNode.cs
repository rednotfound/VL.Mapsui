using Stride.Core.Mathematics;
using System.Collections.Generic;
using System.Linq;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Projections;
using VL.Core.Import;
using VL.Lib.Collections;

using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using MapsuiFeature = global::Mapsui.IFeature;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using NtsFeature = NetTopologySuite.Features.Feature;
using AttributesTable = NetTopologySuite.Features.AttributesTable;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// The other direction of the whole package: geometry has been going in, and this is the first node
// that hands something back.
//
// It answers about a position, not about a click. There is no Pressed pin here and that is
// deliberate: what counts as a click belongs to the patch, exactly as it does for Drag and Click.
// Wire the mouse position in and it reports continuously; put a Sample and Hold after it, gated on
// a button, and it reports on click. Deciding here would take that choice away from every patch,
// and the same instinct - swallowing the mouse inside a node - is what this package was rebuilt to
// undo.
//
// A layer has to opt in, and nothing says so when it has not. Mapsui only hit-tests layers whose
// IsMapInfoLayer is true, and it defaults to false - measured: with it off, a click on the dead
// centre of a square returns no feature and no error. FeatureLayer therefore switches it on for
// every layer it builds. Tile layers stay off, which is right: there is no feature under a tile.
//
// What comes back is NetTopologySuite's Feature, in WGS84 - the same type that went in, in the same
// coordinates. It is a new object rather than the one the patch is holding: Mapsui was handed a
// projected copy, so this projects back. Compare it by value, not by reference.
//
// A process node because it owns a MapRenderer, which is what performs the hit test, and building
// one per frame is the mistake this repository is named after.

// Features and Layers (2026-12-05, PLAN-NODES 2.9) are everything under the point, topmost first -
// Mapsui's MapInfoRecords, which it already builds for the topmost (PickAllFacts). A feature drawn by
// two styles (a shape and its label) is one record per style there, so it is kept once here.
//
// The outputs stay the same objects while the same features are under the point: VL compares by
// identity, and a new spread every frame would tell every node downstream that something changed.

/// <summary>
/// Finds the features under a point on the map.
/// </summary>
/// <remarks>
/// Reports continuously; to report on click, put a Sample and Hold after it, gated on a button.
/// The feature comes back in longitude/latitude as a new object, so compare it by value.
/// </remarks>
[ProcessNode(Name = "Pick", Category = "Mapsui")]
public class PickNode
{
    // The renderer is the hit test. It needs no canvas and nothing to have been drawn - measured:
    // a fresh MapRenderer over a layer that has never been rendered returns hits.
    readonly MapRenderer _renderer = new();

    MapsuiFeature[] _under = System.Array.Empty<MapsuiFeature>();
    string[] _underLayers = System.Array.Empty<string>();
    NtsFeature? _result;
    string _resultLayer = string.Empty;
    Spread<NtsFeature> _features = Spread<NtsFeature>.Empty;
    Spread<string> _layers = Spread<string>.Empty;

    /// <summary>How many times the outputs were rebuilt.</summary>
    internal int ResultsBuilt { get; private set; }

    // Position is pixels from the top-left of the view, the same ones Drag and Click take and the
    // same ones ToSkiaLayer draws in - Mouse's Position, as it comes (one Vector2 since 2026-12-05).
    //
    // The hit is exact, with no tolerance. Measured on a square spanning screen x 100..300: x 300
    // hits and 301 misses. Mapsui's margin parameter does not widen it for geometry - 0, 4, 8 and 32
    // all miss five pixels outside the edge - so it is not offered here rather than offered and
    // useless. A patch wanting a fat finger has to grow the geometry, not the query.
    //
    // When features overlap, the topmost wins: last layer first, and within a layer the last
    // feature. That is the same order they were drawn in, the only answer matching what the eye picked.

    /// <summary>
    /// Returns the feature under the given view pixel, or nothing when there is none.
    /// </summary>
    /// <remarks>
    /// The hit is exact, with no tolerance; when features overlap, the topmost wins.
    /// </remarks>
    /// <param name="map">The map to look in.</param>
    /// <param name="hit">True when a feature is under the point.</param>
    /// <param name="layer">The name of the layer the feature is on, or why nothing was found.</param>
    /// <param name="features">Every feature under the point, topmost first.</param>
    /// <param name="layers">The layer of each of Features.</param>
    /// <param name="position">Pixels from the top-left of the view, as Mouse gives them.</param>
    /// <returns>The topmost feature, in longitude/latitude.</returns>
    public NtsFeature? Update(Map? map, out bool hit, out string layer,
        out Spread<NtsFeature> features, out Spread<string> layers, Vector2 position = default)
    {
        hit = false;
        layer = string.Empty;
        features = Spread<NtsFeature>.Empty;
        layers = Spread<string>.Empty;

        if (map is null) { Hold(System.Array.Empty<global::Mapsui.Rendering.MapInfoRecord>()); return null; }

        var viewport = map.Navigator.Viewport;

        // Before the first frame the viewport has no size, so every query would silently miss.
        // Saying so beats answering "nothing is there".
        if (!viewport.HasSize())
        {
            layer = "the map has not been drawn yet";
            Hold(System.Array.Empty<global::Mapsui.Rendering.MapInfoRecord>());
            return null;
        }

        var info = _renderer.GetMapInfo(position.X, position.Y, viewport, map.Layers, margin: 0);
        Hold(info?.MapInfoRecords ?? new List<global::Mapsui.Rendering.MapInfoRecord>());

        features = _features;
        layers = _layers;
        if (_result is null) return null;

        hit = true;
        layer = _resultLayer;
        return _result;
    }

    // Converts the records only when the features under the point are not the ones of last frame.
    void Hold(IReadOnlyList<global::Mapsui.Rendering.MapInfoRecord> records)
    {
        var under = new List<MapsuiFeature>();
        var names = new List<string>();
        foreach (var r in records)
        {
            if (r.Feature is null || under.Any(f => ReferenceEquals(f, r.Feature))) continue;
            under.Add(r.Feature);
            names.Add(r.Layer?.Name ?? string.Empty);
        }

        if (under.Count == _under.Length && under.Zip(_under).All(p => ReferenceEquals(p.First, p.Second))
            && names.SequenceEqual(_underLayers))
            return;

        _under = under.ToArray();
        _underLayers = names.ToArray();

        // A record whose feature has no NTS geometry (a raster) is left out of both spreads, so they
        // stay in step; Result is the first that converts. _under keeps every record, for the
        // comparison above.
        var nts = new List<NtsFeature>();
        var kept = new List<string>();
        for (int i = 0; i < _under.Length; i++)
            if (ToNts(_under[i]) is { } f) { nts.Add(f); kept.Add(_underLayers[i]); }

        _result = nts.FirstOrDefault();
        _resultLayer = kept.FirstOrDefault() ?? string.Empty;
        _features = nts.ToSpread();
        _layers = kept.ToSpread();
        ResultsBuilt++;
    }

    /// <summary>
    /// A Mapsui feature as NetTopologySuite's neutral one: geometry unprojected, attributes copied.
    /// </summary>
    /// <remarks>
    /// The exact inverse of <c>FeatureLayer.ToMapsui</c>, and it lives here for the same reason that
    /// one lives there — the conversion belongs to whichever side is crossing the boundary.
    ///
    /// A feature Mapsui built from something other than geometry (a raster tile, a widget) has no
    /// NTS geometry to give back, so it gives back nothing rather than an empty shape.
    /// </remarks>
    internal static NtsFeature? ToNts(MapsuiFeature feature)
    {
        if (feature is not GeometryFeature { Geometry: { } geometry }) return null;

        var attributes = new AttributesTable();
        foreach (var name in feature.Fields)
            attributes.Add(name, feature[name]);

        // Our layers label what they hold: 3857 on a Web Mercator map, the map's own SRID on another
        // (FeatureLayer, Map's SRID). A feature from there goes back in that SRID; there is no way
        // to degrees without PROJ. An unlabelled one is Web Mercator, as everything was before.
        var srid = geometry.SRID > 0 ? geometry.SRID : MapCrs.WebMercator;
        return new NtsFeature(GeometryLayerNode.FromMap(geometry, srid), attributes);
    }
}
