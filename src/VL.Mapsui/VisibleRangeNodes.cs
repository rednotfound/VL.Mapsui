using System;
using VL.Core.Import;

using ILayer = global::Mapsui.Layers.ILayer;
using BaseLayer = global::Mapsui.Layers.BaseLayer;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// This is what keeps a map with many layers readable, and it is the only thing that does. Draw
// order decides what covers what; it does not reduce anything. A city-block layer at country zoom
// is a grey smear, a country-boundary layer at street zoom is a line off the edge of the screen,
// and both are still being drawn. Every GIS answers this the same way: a layer declares the scales
// it belongs to, and outside them it is skipped.
//
// Measured, because the property reads like a dead one: get_MinVisible occurs zero times in
// Mapsui.Rendering.Skia.dll - the same reading as LabelColumn, which works, and as UnitType, which
// does nothing. Rendered: a layer with MinVisible 0.5 and MaxVisible 2.0 draws 91204 pixels at
// resolution 1 and 0 at both 0.25 and 4.0. It is a hard cut, and it is honoured.
//
// It also answers the dense-label problem from earlier the same day: two hundred labels are noise
// at zoom 2 and useful at zoom 14, and this is how a patch says so.

/// <summary>
/// Sets which zoom levels a layer is drawn at.
/// </summary>
[SkipCategory]
public static class VisibleRangeNodes
{
    // The same instance comes back, deliberately. A layer's identity is what Map compares, so
    // returning a copy would rebuild the map every frame - this sets two properties on the layer it
    // was handed and returns it, which chains as FeatureLayer -> VisibleRange -> Cons and costs
    // nothing.
    //
    // Zoom levels, not resolutions, and the two run in opposite directions. Mapsui stores MinVisible
    // and MaxVisible as resolutions - map units per pixel - where a higher zoom level is a SMALLER
    // number. So From Zoom sets MaxVisible and To Zoom sets MinVisible, which reads backwards and is
    // exactly the sort of inversion that should live inside a node rather than in everyone's patch.
    //
    // Both named levels are inside the range: each end is widened by half a zoom level, so a layer
    // asked for 10 to 14 is visible at 10 and at 14 and gone at 9 and 15. Without that a level would
    // sit exactly on the boundary, and whether the comparison is inclusive is not something a patch
    // author should have to know.
    //
    // A layer that is not a BaseLayer cannot be ranged - MinVisible and MaxVisible are read-only on
    // the ILayer interface and settable only on the base class. Every layer this package makes is
    // one; a foreign one might not be, and Error Message says so rather than the range quietly doing
    // nothing.

    /// <summary>
    /// Draws the layer only between two zoom levels.
    /// </summary>
    /// <remarks>
    /// Both levels are included: 10 to 14 is visible at 10 and at 14, gone at 9 and 15.
    /// The same layer comes back, so it chains straight into a Map's Layers.
    /// </remarks>
    /// <param name="layer">Any layer this package makes.</param>
    /// <param name="success">False when the range could not be set.</param>
    /// <param name="errorMessage">Why the range was not set; empty when it was.</param>
    /// <param name="fromZoom">The most zoomed-out level the layer is drawn at.</param>
    /// <param name="toZoom">The most zoomed-in level the layer is drawn at.</param>
    /// <returns>The same layer, now limited to the range.</returns>
    [Name("VisibleRange")]
    public static ILayer? VisibleRange(
        ILayer? layer,
        out bool success,
        out string errorMessage,
        int fromZoom = 0,
        int toZoom = 30)
    {
        if (layer is null)
        {
            Outcome.Set(null, out success, out errorMessage);
            return null;
        }

        // Both failures leave the layer drawing at every zoom, as it did before.
        if (layer is not BaseLayer basic)
        {
            Outcome.Set($"{layer.GetType().Name} cannot be ranged", out success, out errorMessage);
            return layer;
        }

        if (fromZoom > toZoom)
        {
            Outcome.Set($"From Zoom {fromZoom} is past To Zoom {toZoom}", out success, out errorMessage);
            return layer;
        }

        // Half a level of slack at each end, so both named levels are inside the band.
        basic.MaxVisible = Resolution(fromZoom) * HalfLevel;
        basic.MinVisible = Resolution(toZoom) / HalfLevel;

        Outcome.Set(null, out success, out errorMessage);
        return layer;
    }

    /// <summary>One half of a zoom level, as a resolution factor. Each level halves the number.</summary>
    static readonly double HalfLevel = Math.Sqrt(2);

    /// <summary>
    /// Map units per pixel at a zoom level, on the same ladder the tile layers use.
    /// </summary>
    /// <remarks>
    /// Derived from BruTile's own <c>GlobalSphericalMercator</c> rather than from the widely-copied
    /// 156543.03392804 literal — same number, checked, but taken from the library that also decides
    /// which tile a zoom level means. The schema's own dictionary stops at 19; halving from level 0
    /// does not, and a data layer has no reason to stop where a tile source does.
    /// </remarks>
    static double Resolution(int zoomLevel) => ZoomLadder.Resolution(zoomLevel);
}
