using System;
using System.Collections.Generic;
using System.Linq;
using Mapsui;

using GlobalSphericalMercator = BruTile.Predefined.GlobalSphericalMercator;

namespace VL.Mapsui;

/// <summary>
/// What a slippy-map zoom level means as a resolution, whether or not a tile layer is present.
/// </summary>
/// <remarks>
/// Mapsui's <c>Navigator.ZoomToLevel</c> looks the level up in a resolutions list that only a tile
/// schema fills. On a map with no tile layer the list is empty, and Mapsui logs a warning and does
/// not zoom - silently, from the patch's point of view. That hit twice: <c>Map</c>'s Initial Zoom
/// Level on 2026-08-23 (fixed in Home only), and <c>ZoomToLevel</c> on 2026-09-25, found by the user
/// turning its Zoom Level in HowTo Draw a graticule and seeing nothing happen. One helper now, so
/// the two cannot drift apart again.
///
/// ZoomIn, ZoomOut and the wheel were measured the same day and do NOT need this: with an empty
/// list Mapsui falls back to halving or doubling the current resolution.
/// </remarks>
internal static class ZoomLadder
{
    /// <summary>
    /// Map units per pixel at level 0. Taken from BruTile's own <c>GlobalSphericalMercator</c> - the
    /// library that decides which tile a level means - rather than from the widely copied
    /// 156543.03392804 literal. Same number, checked.
    /// </summary>
    internal static readonly double TopResolution = new GlobalSphericalMercator().Resolutions[0].UnitsPerPixel;

    /// <summary>
    /// Map units per pixel at a zoom level. Halving from level 0 does not stop where a tile schema's
    /// table does (19): a data layer has no reason to stop there.
    /// </summary>
    internal static double Resolution(int zoomLevel) => TopResolution / Math.Pow(2, Math.Max(0, zoomLevel));

    /// <summary>
    /// The deepest level a map goes to when its Max Zoom Level is unset: about a centimetre per pixel.
    /// </summary>
    // MapLibre's default maxZoom is 22 (map.ts defaultMaxZoom); Leaflet's map has none, its TileLayer's is 18.
    // 24 leaves room past every tile service's last level
    // (overzoom) without letting a wheel run into floating-point nonsense.
    internal const int DeepestLevel = 24;

    /// <summary>
    /// Levels 0 to DeepestLevel as resolutions: the steps every map zooms through, whatever its layers.
    /// </summary>
    // Set as the navigator's OverrideResolutions by Map (2026-12-11, the maintainer: a layer must not
    // limit the camera). Mapsui's default list is the union of the ENABLED tile layers' schemas, so a
    // folder of tiles 14-16 locked the zoom to 14-17 and switching a layer off changed the range
    // (LayerZoomRangeFacts).
    internal static readonly IReadOnlyList<double> Levels =
        Enumerable.Range(0, DeepestLevel + 1).Select(Resolution).ToArray();

    /// <summary>
    /// Zoom to a level: through the navigator's own list when it has that level, otherwise to the
    /// number the list would have held.
    /// </summary>
    internal static void ZoomToLevel(Navigator navigator, int zoomLevel)
    {
        if (zoomLevel >= 0 && navigator.Resolutions.Count > zoomLevel)
            navigator.ZoomToLevel(zoomLevel);
        else
            navigator.ZoomTo(Resolution(zoomLevel));
    }

    /// <summary>The resolution ZoomToLevel goes to, for a move that eases there.</summary>
    internal static double ResolutionOf(Navigator navigator, int zoomLevel)
        => zoomLevel >= 0 && navigator.Resolutions.Count > zoomLevel ? navigator.Resolutions[zoomLevel] : Resolution(zoomLevel);
}
