using Mapsui;
using Mapsui.Projections;
using VL.Core.Import;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line. The reasoning lives here.
//
// A process node with a Trigger since 2026-12-05 (docs/PLAN-NODES.md 1.6). It was a static method
// that centred the map every frame, so wired to an IOBox it held the view and the mouse could not
// move the map - the failure ZoomToLayer's comment already recorded for a help patch. VL.Globe's
// CenterOn has the same shape. The map's starting view is Map's Initial pins; this node moves it
// afterwards. The output keeps the name the static node had, so chains of Navigate nodes keep
// their links.

/// <summary>
/// Puts a longitude and latitude at the centre of the view each time Trigger turns on.
/// </summary>
[ProcessNode(Name = "CenterOn", Category = "Mapsui.Navigate")]
public class CenterOnNode
{
    readonly ViewTrigger _trigger = new();

    /// <param name="map">The map to move.</param>
    /// <param name="longitude">Degrees east, WGS84.</param>
    /// <param name="latitude">Degrees north, WGS84.</param>
    /// <param name="trigger">Moves once when this turns on.</param>
    /// <returns>The same map.</returns>
    [return: Pin(Name = "Output")]
    public Map Update(Map map, double longitude = 0, double latitude = 0, bool trigger = false)
    {
        if (!_trigger.Fire(map, trigger)) return map!;

        var center = SphericalMercator.FromLonLat(longitude, latitude);
        map.Navigator.CenterOn(center.x, center.y);
        NavigateNodes.Refresh(map, continuous: false);
        return map;
    }
}
