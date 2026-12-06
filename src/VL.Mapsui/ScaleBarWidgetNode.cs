using System;
using System.Linq;
using VL.Core.Import;

// global:: throughout: our own namespace is VL.Mapsui, so a bare "Mapsui.Widgets" would bind to
// VL.Mapsui.Widgets and not exist.
using Map = global::Mapsui.Map;
using IWidget = global::Mapsui.Widgets.IWidget;
using HAlign = global::Mapsui.Widgets.HorizontalAlignment;
using VAlign = global::Mapsui.Widgets.VerticalAlignment;
using ScaleBarWidget = global::Mapsui.Widgets.ScaleBar.ScaleBarWidget;
using ZoomInOutWidget = global::Mapsui.Widgets.Zoom.ZoomInOutWidget;

namespace VL.Mapsui;

/// <summary>Which units a scale bar counts in.</summary>
public enum ScaleBarUnits
{
    /// <summary>Metres and kilometres.</summary>
    Metric,
    /// <summary>Feet and miles.</summary>
    Imperial,
    /// <summary>Nautical miles.</summary>
    Nautical,
}

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// Mapsui's Skia renderer already knows how to draw this - measured, not assumed: a fresh
// MapRenderer arrives with 9 widget renderers registered, ScaleBarWidget among them - so the widget
// draws the moment it is on the map.
//
// A process node because Map.Widgets can only be appended to; see WidgetSlot<T>.
//
// On a map with another SRID (phase 3): Mapsui's widget needs a projection from the map's CRS to
// degrees, only to multiply the resolution by cos(latitude) - Web Mercator's stretch, wrong in a
// national grid or a UTM zone, where a map metre is a ground metre to 1 part in 10,000
// (CrsMapFacts: 100 m drawn as 123 px in Tokyo). So the widget is handed MapScale: Mapsui's own
// projection on a 3857 map, latitude 0 on any other - cos(0) = 1, the resolution as it is.

/// <summary>
/// Shows a scale bar on the map.
/// </summary>
[ProcessNode(Name = "ScaleBar", Category = "Mapsui.Widgets")]
public class ScaleBarWidgetNode
{
    readonly WidgetSlot<ScaleBarWidget> _slot = new();

    /// <summary>Widgets this node has added. It should reach 1 and stay there.</summary>
    internal int WidgetsAdded => _slot.Added;

    /// <summary>
    /// Configures the scale bar on the map.
    /// </summary>
    /// <param name="map">The map to put it on.</param>
    /// <param name="units">Metric, imperial or nautical.</param>
    /// <param name="corner">The corner of the map it sits in.</param>
    /// <param name="enabled">Nothing is drawn while off.</param>
    /// <returns>The same map, for the chain between Map and ToSkiaLayer.</returns>
    public Map? Update(
        Map? map,
        ScaleBarUnits units = ScaleBarUnits.Metric,
        WidgetCorner corner = WidgetCorner.BottomLeft,
        bool enabled = true)
    {
        if (map is null) return null;

        var widget = _slot.Ensure(map, m => new ScaleBarWidget(m, MapScale.Instance));

        widget.Enabled = enabled;
        widget.UnitConverter = units switch
        {
            ScaleBarUnits.Imperial => global::Mapsui.Widgets.ScaleBar.ImperialUnitConverter.Instance,
            ScaleBarUnits.Nautical => global::Mapsui.Widgets.ScaleBar.NauticalUnitConverter.Instance,
            _                      => global::Mapsui.Widgets.ScaleBar.MetricUnitConverter.Instance,
        };
        WidgetSlot<ScaleBarWidget>.Place(widget, corner);

        return map;
    }
}

// The projection ScaleBarWidget asks for one number only: the latitude of the view's centre.
sealed class MapScale : global::Mapsui.Projections.IProjection
{
    internal static readonly MapScale Instance = new();
    static global::Mapsui.Projections.IProjection Mapsui => global::Mapsui.Projections.ProjectionDefaults.Projection;

    static bool IsMercator(string crs) => string.Equals(crs, MapCrs.Code(MapCrs.WebMercator), System.StringComparison.OrdinalIgnoreCase);

    public (double X, double Y) Project(string fromCRS, string toCRS, double x, double y)
        => IsMercator(fromCRS) ? Mapsui.Project(fromCRS, toCRS, x, y) : (0, 0);

    public bool IsProjectionSupported(string? fromCRS, string? toCRS)
        => fromCRS is not null && toCRS is not null && (!IsMercator(fromCRS) || Mapsui.IsProjectionSupported(fromCRS, toCRS));

    public void Project(string fromCRS, string toCRS, global::Mapsui.MPoint point) => Mapsui.Project(fromCRS, toCRS, point);
    public void Project(string fromCRS, string toCRS, global::Mapsui.MRect rect) => Mapsui.Project(fromCRS, toCRS, rect);
    public void Project(string fromCRS, string toCRS, global::Mapsui.IFeature feature) => Mapsui.Project(fromCRS, toCRS, feature);
    public void Project(string fromCRS, string toCRS, System.Collections.Generic.IEnumerable<global::Mapsui.IFeature> features) => Mapsui.Project(fromCRS, toCRS, features);
}
