using Stride.Core.Mathematics;
using System.Collections.Generic;
using System.Linq;
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Projections;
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
    // Longitude first, as everywhere else here. Both are 0 until the map has been drawn once, because a
    // viewport with no size has no coordinates to convert into - the same reason Home cannot run
    // before the first frame.

    /// <summary>
    /// Returns the longitude and latitude under a view pixel.
    /// </summary>
    /// <remarks>
    /// Both are 0 until the map has been drawn once, and NaN on a map with another SRID.
    /// </remarks>
    /// <param name="map">The map whose view is used.</param>
    /// <param name="longitude">Degrees east, WGS84.</param>
    /// <param name="latitude">Degrees north, WGS84.</param>
    /// <param name="position">Pixels from the top-left of the view, as Mouse gives them.</param>
    public static void ScreenToWorld(Map? map, out double longitude, out double latitude, Vector2 position = default)
    {
        longitude = 0;
        latitude = 0;

        if (map is null) return;

        var viewport = map.Navigator.Viewport;
        if (!viewport.HasSize()) return;

        // Degrees from another CRS need PROJ (phase 3's small version): NaN, not a wrong number.
        if (!MapCrs.IsWebMercator(MapCrs.Of(map))) { longitude = latitude = double.NaN; return; }

        var world = viewport.ScreenToWorld(position.X, position.Y);
        (longitude, latitude) = SphericalMercator.ToLonLat(world.X, world.Y);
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
    /// <param name="longitude">Degrees east, WGS84.</param>
    /// <param name="latitude">Degrees north, WGS84.</param>
    public static void WorldToScreen(Map? map, out Vector2 position, double longitude = 0, double latitude = 0)
    {
        position = default;

        if (map is null) return;

        var viewport = map.Navigator.Viewport;
        if (!viewport.HasSize()) return;

        if (!MapCrs.IsWebMercator(MapCrs.Of(map))) { position = new Vector2(float.NaN, float.NaN); return; }

        var (mercatorX, mercatorY) = SphericalMercator.FromLonLat(longitude, latitude);
        var screen = viewport.WorldToScreen(mercatorX, mercatorY);
        position = new Vector2((float)screen.X, (float)screen.Y);
    }
}
