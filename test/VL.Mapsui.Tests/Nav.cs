using Mapsui;
using Coordinate = global::NetTopologySuite.Geometries.Coordinate;

namespace VL.Mapsui.Tests;

/// <summary>
/// CenterOn and ZoomToLevel as one-shot calls, for tests that set a view before asserting on something else.
/// </summary>
/// <remarks>
/// They were static methods applied every frame until 2026-12-05; now they are process nodes that act on
/// Trigger's rising edge. A fresh node with Trigger on is exactly one such edge. NavigateTests checks
/// the trigger behaviour itself.
/// </remarks>
static class Nav
{
    public static Map CenterOn(Map map, double longitude, double latitude)
        => new CenterOnNode(() => 0).Update(Drawn(map), new Coordinate(longitude, latitude), trigger: true);

    public static Map ZoomToLevel(Map map, int zoomLevel)
        => new ZoomToLevelNode(() => 0).Update(Drawn(map), zoomLevel, trigger: true);

    /// <summary>
    /// What MapsuiLayer.Render does the first time a map with a size is drawn: Home, once.
    /// </summary>
    /// <remarks>
    /// The Navigate nodes act only after that (ViewTrigger), as they do in vvvv, where nothing reaches
    /// them before the first frame is drawn. A map with no size gets the flag alone.
    /// </remarks>
    public static Map Drawn(Map map)
    {
        if (map.HomeIsCalledOnce) return map;
        if (map.Navigator.Viewport.Width > 0) map.Home?.Invoke(map.Navigator);
        map.HomeIsCalledOnce = true;
        return map;
    }

    /// <summary>A bare map that has been through its first draw.</summary>
    public static Map DrawnMap() => Drawn(new Map());
}
