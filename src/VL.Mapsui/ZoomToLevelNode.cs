using System;
using Mapsui;
using VL.Core.Import;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line. The reasoning lives here.
//
// A process node with a Trigger since 2026-12-05, for the reason CenterOnNode gives: applied every
// frame, a zoom wired to an IOBox holds the view and the wheel cannot change it.
//
// Not map.Navigator.ZoomToLevel: on a map with no tile layer that is a silent no-op
// (2026-09-25, HowTo Draw a graticule). See ZoomLadder.

/// <summary>
/// Zooms to a map zoom level each time Trigger turns on: 0 is the whole world, 19 is a building.
/// </summary>
[ProcessNode(Name = "ZoomToLevel", Category = "Mapsui.Navigate")]
public class ZoomToLevelNode
{
    readonly ViewTrigger _trigger = new();

    /// <param name="map">The map to zoom.</param>
    /// <param name="zoomLevel">The zoom level, 0 to 22.</param>
    /// <param name="trigger">Zooms once when this turns on.</param>
    /// <returns>The same map.</returns>
    [return: Pin(Name = "Output")]
    public Map Update(Map map, int zoomLevel = 12, bool trigger = false)
    {
        if (!_trigger.Fire(map, trigger)) return map!;

        ZoomLadder.ZoomToLevel(map.Navigator, Math.Clamp(zoomLevel, 0, 22));
        NavigateNodes.Refresh(map, continuous: false);
        return map;
    }
}
