using Stride.Core.Mathematics;
using System.Collections.Generic;
using System.Linq;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Projections;
using NetTopologySuite.Geometries;
using VL.Core.Import;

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
// Separate from Pick because it is a different question with a different answer: Pick finds
// nothing in the sea, while this still says which sea. Measured - Mapsui fills in the world
// position even when the hit test finds no feature.
//
// Pure arithmetic on the viewport, so a static node: it holds nothing and there is nothing to
// rebuild.

/// <summary>
/// Converts between view pixels and longitude/latitude, whether or not anything is drawn there.
/// </summary>
[Name("Project")]
public static class ProjectNodes
{
    // One Coordinate, X = longitude, Y = latitude (2026-12-12). (0, 0) until the map has been drawn once, because a
    // viewport with no size has no coordinates to convert into - the same reason Home cannot run
    // before the first frame.

    /// <summary>
    /// Returns the longitude/latitude under a view pixel.
    /// </summary>
    /// <remarks>
    /// (0, 0) until the map has been drawn once, and NaN on a map with another SRID.
    /// </remarks>
    /// <param name="map">The map whose view is used.</param>
    /// <param name="coordinate">Longitude (X) and latitude (Y) in degrees, WGS84.</param>
    /// <param name="position">Pixels from the top-left of the view, as Mouse gives them.</param>
    public static void ScreenToWorld(Map? map, out Coordinate coordinate, Vector2 position = default)
    {
        coordinate = new Coordinate(0, 0);

        if (map is null) return;

        var viewport = map.Navigator.Viewport;
        if (!viewport.HasSize()) return;

        // Degrees from another CRS need PROJ (phase 3's small version): NaN, not a wrong number.
        if (!MapCrs.IsWebMercator(MapCrs.Of(map))) { coordinate = new Coordinate(double.NaN, double.NaN); return; }

        var world = viewport.ScreenToWorld(position.X, position.Y);
        var (longitude, latitude) = SphericalMercator.ToLonLat(world.X, world.Y);
        coordinate = new Coordinate(longitude, latitude);
    }

    // The inverse of ScreenToWorld, for putting something of your own on top of the map.

    /// <summary>
    /// Returns the view pixel a longitude/latitude is drawn at.
    /// </summary>
    /// <remarks>
    /// Use it to draw something of your own on top of the map.
    /// NaN on a map with another SRID.
    /// </remarks>
    /// <param name="map">The map whose view is used.</param>
    /// <param name="position">Pixels from the top-left of the view.</param>
    /// <param name="coordinate">Longitude (X) and latitude (Y) in degrees, WGS84.</param>
    public static void WorldToScreen(Map? map, out Vector2 position, Coordinate? coordinate = null)
    {
        position = default;

        if (map is null || coordinate is null) return;

        var viewport = map.Navigator.Viewport;
        if (!viewport.HasSize()) return;

        if (!MapCrs.IsWebMercator(MapCrs.Of(map))) { position = new Vector2(float.NaN, float.NaN); return; }

        var (mercatorX, mercatorY) = SphericalMercator.FromLonLat(coordinate.X, coordinate.Y);
        var screen = viewport.WorldToScreen(mercatorX, mercatorY);
        position = new Vector2((float)screen.X, (float)screen.Y);
    }
}
