using System;
using System.Collections.Generic;
using System.Linq;
using VL.Core.Import;

using ILayer = global::Mapsui.Layers.ILayer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using MapsuiFeature = global::Mapsui.IFeature;
using IStyle = global::Mapsui.Styles.IStyle;
using NtsFeature = NetTopologySuite.Features.Feature;
using NtsGeometry = NetTopologySuite.Geometries.Geometry;
using IAttributesTable = NetTopologySuite.Features.IAttributesTable;
using MapsuiSymbolStyle = global::Mapsui.Styles.SymbolStyle;
using MapsuiVectorStyle = global::Mapsui.Styles.VectorStyle;
using StyleCollection = global::Mapsui.Styles.StyleCollection;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// This is the adapter between NetTopologySuite and Mapsui. The conversion lives here, on the
// consuming side, and only here. A feature arrives as NetTopologySuite's neutral Feature - geometry
// plus attributes, knowing nothing about rendering - and leaves as something Mapsui draws. Putting
// the adapter in this package rather than teaching NTS about Mapsui is what keeps the dependency
// pointing one way: whatever produced the geometry never has to know which engine ends up drawing
// it.
//
// Coordinates are WGS84 longitude and latitude, x first, which is what every GeoJSON file carries
// and what VL.GIS produces. Mapsui works in spherical mercator, so this projects on the way in - on
// a copy, so the geometry the patch still holds is not silently turned into metres.
//
// The geometry's SRID decides what happens to it (2026-11-15, see GeometryLayerNode): 0 and 4326
// are projected, 3857 is copied, anything else is left off the layer and named in Error Message.
// On a map with another SRID (phase 3, 2026-12-06) only geometry in that SRID is drawn, as it is.
// The map's SRID arrives through MapCrs, one frame late; so the layer is kept, empty, while there
// are features and none suits the map - returning no layer would take it off the map, where it would
// never hear the map's SRID again (MapCrs says why).
//
// A process node, because a layer is a resource: rebuilding one every frame re-styles and
// re-renders everything on it.

/// <summary>
/// Draws features on the map with a style.
/// </summary>
/// <remarks>
/// Geometry is in longitude and latitude (WGS84), x first.
/// A geometry whose SRID is 3857 is drawn as it is; any other SRID but 0 and 4326 is not drawn.
/// On a map with another SRID, only geometry in that SRID is drawn.
/// Success is false while some features are not drawn; Error Message says which and why.
/// </remarks>
[ProcessNode(Name = "FeatureLayer", Category = "Mapsui.Layers")]
public class FeatureLayerNode : IDisposable
{
    MemoryLayer? _layer;
    NtsFeature[] _features = Array.Empty<NtsFeature>();
    int[] _srids = Array.Empty<int>();
    int _mapSrid = MapCrs.WebMercator;
    IStyle? _style;
    string _name = string.Empty;

    /// <summary>Layers built by this node. It should settle at 1 and stay there.</summary>
    internal int LayersBuilt { get; private set; }

    /// <summary>
    /// How often the features on the layer were replaced. Separate from LayersBuilt because they
    /// answer different questions: whether the layer's identity churned, and whether its contents
    /// did.
    /// </summary>
    internal int FeatureSetsBuilt { get; private set; }

    // No features gives no layer rather than an empty one, so a Map can be wired up before there is
    // anything to draw.
    //
    // Layers Built should reach 1 and stay, and it now can: features are compared by value, not by
    // reference. That is not a refinement, it is the difference between a map and a flickering map.
    // Feature is a static node, so VL evaluates it every frame and it returns a new object every
    // frame; comparing those by reference meant the layer was rebuilt sixty times a second, the Map
    // saw a new layer each time and rebuilt in turn, and the whole thing flickered. Seen on screen
    // before any test caught it.
    //
    // Error Message exists for what will NOT be drawn: this node is the only place that sees the
    // features and the style together (see Problem below).

    /// <summary>
    /// Configures the feature layer.
    /// </summary>
    /// <param name="layersBuilt">How many times the layer was built. It should settle at 1.</param>
    /// <param name="success">False while some features are not drawn.</param>
    /// <param name="errorMessage">Which features are not drawn and why; empty when all are. Reproject other SRIDs with VL.PROJ.</param>
    /// <param name="features">The features to draw, in longitude and latitude.</param>
    /// <param name="style">How to draw them. Unconnected gives a default style.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as Pick and LayerInfo report it.</param>
    /// <param name="enabled">Hides the layer while off, without rebuilding it.</param>
    /// <returns>The layer, for a Map's Layers, or nothing while there are no features.</returns>
    public ILayer? Update(
        out int layersBuilt,
        out bool success,
        out string errorMessage,
        IEnumerable<NtsFeature>? features = null,
        IStyle? style = null,
        float opacity = 1f,
        string name = "Features",
        bool enabled = true)
    {
        // Empty geometries are skipped as nulls are: see GeometryLayerNode (an empty one stretches the
        // layer's extent to the mercator origin in Mapsui 4.1.9, measured 2026-11-14).
        var incoming = features?.Where(f => f?.Geometry is not null && !f.Geometry.IsEmpty).ToArray() ?? Array.Empty<NtsFeature>();
        var wanted = style ?? Styles.Default;
        var mapSrid = MapCrs.Of(_layer);

        Outcome.Set(Problem(incoming, wanted, mapSrid), out success, out errorMessage);

        // Only what the map can take goes on the layer. The rest is in Error Message; drawing
        // Dutch grid metres as degrees puts nothing on screen and says nothing about why.
        var drawable = incoming;
        if (Array.Exists(incoming, f => !GeometryLayerNode.CanDraw(f.Geometry, mapSrid)))
            drawable = Array.FindAll(incoming, f => GeometryLayerNode.CanDraw(f.Geometry, mapSrid));

        if (incoming.Length == 0)
        {
            Release();
            layersBuilt = LayersBuilt;
            return null;
        }

        // The layer object is built once and kept. Everything else is set on it, because its
        // identity is what a Map compares - handing out a new layer is what makes a map rebuild.
        if (_layer is null)
        {
            _layer = new MemoryLayer(name)
            {
                // Mapsui hit-tests only layers that opted in, and the default is FALSE - measured
                // 2026-08-14: with it off, Pick over the dead centre of a square returns no
                // feature and no error anywhere. A data layer exists to be asked about, so it is
                // switched on here rather than left as a pin nobody would know to look for.
                IsMapInfoLayer = true,
            };
            _name = name;
            LayersBuilt++;
        }
        else if (name != _name)
        {
            _layer.Name = name;
            _name = name;
        }

        if (!SameFeatures(drawable, _features) || !SameSrids(drawable, _srids) || mapSrid != _mapSrid)
        {
            _layer.Features = drawable.Select(f => ToMapsui(f, mapSrid)).ToArray();
            _features = drawable;
            _srids = Array.ConvertAll(drawable, f => f.Geometry.SRID);
            _mapSrid = mapSrid;
            _layer.DataHasChanged();
            FeatureSetsBuilt++;
        }
        MapCrs.MarkBuilt(_layer, _mapSrid);

        if (!ReferenceEquals(wanted, _style))
        {
            _layer.Style = wanted;
            _style = wanted;
        }

        // Enabled is Mapsui's own visibility flag, set rather than rebuilt: switching a layer off
        // and on again keeps its features, its style and everything the renderer has cached about
        // them. It is also why this is a pin at all - a patch should be able to hide a layer
        // without dismantling it.
        _layer.Enabled = enabled;
        _layer.Opacity = Math.Clamp(opacity, 0f, 1f);

        layersBuilt = LayersBuilt;
        return _layer;
    }

    /// <summary>
    /// Whether two feature sets say the same thing, rather than whether they are the same objects.
    /// </summary>
    /// <remarks>
    /// Reference equality is the wrong question here and asking it cost a flickering map: in a
    /// patch every one of these is a fresh object every frame. <c>EqualsExact</c> is NTS's own
    /// structural comparison — same type, same coordinates, same order — and walking the
    /// coordinates is far cheaper than reprojecting them and rebuilding Mapsui's features, which is
    /// what the alternative does.
    /// </remarks>
    static bool SameFeatures(NtsFeature[] a, NtsFeature[] b)
    {
        if (a.Length != b.Length) return false;

        for (var i = 0; i < a.Length; i++)
        {
            if (ReferenceEquals(a[i], b[i])) continue;
            if (a[i].Geometry is not { } left || b[i].Geometry is not { } right) return false;
            if (!left.EqualsExact(right)) return false;
            if (!SameAttributes(a[i].Attributes, b[i].Attributes)) return false;
        }

        return true;
    }

    // The SRIDs the layer was built from, kept beside the features rather than read off them:
    // EqualsExact does not look at the SRID, and the same coordinates mean a different place in
    // 4326 and in 3857. Kept as numbers because a geometry is mutable - an SRID set in place on an
    // object the layer already holds would otherwise compare equal to itself.
    static bool SameSrids(NtsFeature[] features, int[] srids)
    {
        if (features.Length != srids.Length) return false;

        for (var i = 0; i < features.Length; i++)
            if (features[i].Geometry.SRID != srids[i]) return false;

        return true;
    }

    static bool SameAttributes(IAttributesTable? a, IAttributesTable? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;

        var names = a.GetNames();
        if (names.Length != b.GetNames().Length) return false;

        foreach (var name in names)
        {
            if (!b.Exists(name)) return false;
            if (!Equals(a[name], b[name])) return false;
        }

        return true;
    }

    /// <summary>
    /// One neutral feature as one Mapsui feature: geometry projected, attributes copied across.
    /// </summary>
    /// <remarks>
    /// Mapsui keeps attributes behind an indexer and lists them on <c>Fields</c>; NTS keeps them in
    /// an <c>AttributesTable</c>. Neither is the other's, so they are copied one name at a time —
    /// read off the assemblies rather than from an example, since Mapsui ships no XML docs.
    /// </remarks>
    /// <summary>
    /// <b>What of the features will not be drawn</b>, as one short fact, or null when all will.
    /// </summary>
    /// <remarks>
    /// This node is the only place that sees the features and the style at the same time, which
    /// makes it the only place that can notice a combination guaranteeing an empty screen. Mapsui's
    /// renderer dispatches on the style's runtime type: a `SymbolStyle` draws points and refuses
    /// polygons and lines outright — 0 pixels, measured, no exception and nothing in any
    /// log. A whole GeoJSON file's worth of shapes can go missing this way while every other
    /// readout in the patch says the data arrived, which is exactly what happened the first time
    /// these three packages were joined.
    ///
    /// A `SymbolStyle` with a `VectorStyle` beside it in the same collection is fine, because the
    /// polygon renderer finds the second one. So the check is not "is there a SymbolStyle" but
    /// "is there a SymbolStyle and nothing else that can draw a shape".
    /// </remarks>
    static string? Problem(NtsFeature[] features, IStyle style, int mapSrid)
    {
        // Nothing connected is not a failure: nothing was refused.
        if (features.Length == 0) return null;

        var all = features.Length;
        var shapes = features.Count(f => f.Geometry is not null && !IsPointLike(f.Geometry));

        // First, because it is the most complete way to draw nothing: a geometry in a CRS the map
        // cannot take is left off the layer whatever the style says. The map's own CRS is named
        // when it is not 3857, because then even degrees are refused and the reader needs to know why.
        var foreign = features.Count(f => !GeometryLayerNode.CanDraw(f.Geometry, mapSrid));
        if (foreign > 0)
        {
            var codes = features.Where(f => !GeometryLayerNode.CanDraw(f.Geometry, mapSrid))
                .Select(f => f.Geometry.SRID).Distinct().OrderBy(s => s)
                .Select(s => GeometryLayerNode.IsLonLat(s) ? "longitude/latitude" : $"EPSG:{s}").Distinct();
            var map = MapCrs.IsWebMercator(mapSrid) ? "" : $" on a map in {MapCrs.Code(mapSrid)}";
            return Outcome.NotDrawn(foreign, all, $"{string.Join(", ", codes)}{map}");
        }

        // A bare SymbolStyle over anything but points: the shapes are simply absent.
        if (shapes > 0 && DrawsPointsOnly(style))
            return Outcome.NotDrawn(shapes, all, "a SymbolStyle draws points only");

        // A StyleByGeometry with a pin nobody wired does the same thing one level up, and Mapsui
        // does not object to it either - measured 2026-08-16, a null from GetStyle draws 0 pixels
        // and throws nothing. Naming the empty pin is the difference between a minute and an hour.
        if (FindTheme(style) is { } theme)
        {
            var missing = features
                .Where(f => f.Geometry is not null && !theme.CanDraw(f.Geometry))
                .ToArray();

            if (missing.Length > 0)
            {
                var pins = missing.Select(f => GeometryTheme.Name(f.Geometry)).Distinct().ToArray();
                return Outcome.NotDrawn(missing.Length, all,
                    $"StyleByGeometry's {string.Join(", ", pins)} {(pins.Length == 1 ? "pin is" : "pins are")} not wired");
            }
        }

        // StyleByValue has two ways to draw nothing, and both are invisible from the map: a theme
        // that refuses outright (empty attribute, an unwired pin, mismatched style kinds), and a
        // feature whose attribute does not read as a number - which raw Mapsui would style as 0 or
        // throw for mid-render, and this package deliberately does not draw. Say so here, because
        // this is the only node that sees the features and the style together.
        if (FindValueTheme(style) is { } valueTheme)
        {
            if (valueTheme.Refusal() is { } refusal)
                return Outcome.NotDrawn(all, all, $"StyleByValue: {refusal}");

            var unreadable = features.Count(f => !valueTheme.CanStyle(f.Attributes));
            if (unreadable > 0)
                return Outcome.NotDrawn(unreadable, all, $"no numeric '{valueTheme.Attribute}' attribute");
        }

        return null;
    }

    /// <summary>The value theme in a style, wherever it sits — alone, in a collection, or on one of StyleByGeometry's pins.</summary>
    static ValueTheme? FindValueTheme(IStyle style)
    {
        switch (style)
        {
            case ValueTheme theme:
                return theme;
            case GeometryTheme geometry:
                foreach (var inner in new[] { geometry.Point, geometry.Line, geometry.Polygon })
                    if (inner is not null && FindValueTheme(inner) is { } found) return found;
                return null;
            case StyleCollection collection:
                foreach (var inner in collection.Styles)
                    if (FindValueTheme(inner) is { } found) return found;
                return null;
            default:
                return null;
        }
    }

    /// <summary>The geometry theme in a style, however deeply a LabelStyle has wrapped it.</summary>
    static GeometryTheme? FindTheme(IStyle style)
    {
        switch (style)
        {
            case GeometryTheme theme:
                return theme;
            case StyleCollection collection:
                foreach (var inner in collection.Styles)
                    if (FindTheme(inner) is { } found) return found;
                return null;
            default:
                return null;
        }
    }

    static bool IsPointLike(NtsGeometry geometry)
        => geometry is global::NetTopologySuite.Geometries.Point or global::NetTopologySuite.Geometries.MultiPoint;

    /// <summary>A SymbolStyle somewhere, and nothing alongside it that can draw a shape.</summary>
    static bool DrawsPointsOnly(IStyle style)
    {
        var symbol = false;
        var other = false;
        Walk(style);
        return symbol && !other;

        void Walk(IStyle s)
        {
            switch (s)
            {
                case MapsuiSymbolStyle:
                    symbol = true;
                    break;
                case MapsuiVectorStyle:          // a plain one - SymbolStyle is caught above
                    other = true;
                    break;
                case StyleCollection collection:
                    foreach (var inner in collection.Styles) Walk(inner);
                    break;
            }
        }
    }

    internal static MapsuiFeature ToMapsui(NtsFeature feature) => ToMapsui(feature, MapCrs.WebMercator);

    internal static MapsuiFeature ToMapsui(NtsFeature feature, int mapSrid)
    {
        var converted = new GeometryFeature(GeometryLayerNode.ToMap(feature.Geometry, mapSrid));

        if (feature.Attributes is not null)
            foreach (var name in feature.Attributes.GetNames())
                converted[name] = feature.Attributes[name];

        return converted;
    }

    void Release()
    {
        _layer?.Dispose();
        _layer = null;
        _features = Array.Empty<NtsFeature>();
        _srids = Array.Empty<int>();
        _mapSrid = MapCrs.WebMercator;
        _style = null;
        _name = string.Empty;
    }

    /// <summary>Releases the layer.</summary>
    public void Dispose() => Release();
}
