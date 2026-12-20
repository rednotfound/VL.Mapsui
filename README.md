# VL.Mapsui

Maps for vvvv gamma, built on [Mapsui](https://mapsui.com):

* Tile layers: OpenStreetMap, any XYZ or TMS tile service, or a WMS service, cached on disk
* A picture laid over a place: a scanned plan, an old map, a drone photo
* Your own geometry and features on top of the map, with a lat/lon graticule
* Styles by geometry type or by a value, colour ramps, dashed lines, picture markers, labels with a halo, layers shown only at some zooms
* Navigation: center, zoom, fly, drag and wheel, framing your data, limits on zoom and area
* Points that slide to each new position, a heavy layer drawn once into tiles, tiles from a folder on disk, a map in another projected coordinate system
* Picking what is under the mouse - the topmost feature or all of them - and converting between screen pixels and degrees
* Widgets: scale bar, zoom buttons
* A map in one node, `MapWindow`, that answers the mouse; or the map as a VL.Skia layer, to draw with your own

For use with vvvv, the visual live-programming environment for .NET: http://vvvv.org

## Getting started
- Requires vvvv gamma 8.0 or newer.
- Install with vvvv's [package manager](https://thegraybook.vvvv.org/reference/hde/packman.html), or as [described here](https://thegraybook.vvvv.org/reference/hde/managing-nugets.html) via commandline:

    `nuget install VL.Mapsui -pre`

- Usage examples and more information are included in the pack and can be found via the [Help Browser](https://thegraybook.vvvv.org/reference/hde/findinghelp.html). Start with *Explanation Overview of available nodes*, then *HowTo Open a map window*; every node opens its own example with **F1**.
- What changed in each version: [Releases](https://github.com/rednotfound/VL.Mapsui/releases)
- What comes next, and what this package will not do: [the roadmap](https://github.com/rednotfound/VL.Mapsui/blob/main/docs/ROADMAP.md)

## Map tiles
- A tile layer (OpenStreetMap, XYZ, TMS, WMS) fetches nothing until its **Enabled** is switched on: it is off by default, and the help patches ship with it off.
- Drawn tiles are cached under `%LOCALAPPDATA%\VL.Mapsui\tiles` for 7 days; delete the folder to reset.
- Each tile service sets its own terms. The credit prints on the map by itself; for an `XYZ`, `TMS` or `WMS` layer, fill in its `Attribution` pin.

## Related packages
- [VL.NetTopologySuite](https://github.com/rednotfound/VL.NetTopologySuite): make the geometry drawn on the map
- [VL.NetTopologySuite.GeoJSON](https://github.com/rednotfound/VL.NetTopologySuite.GeoJSON): read and write GeoJSON
- [VL.PROJ](https://github.com/rednotfound/VL.PROJ): move coordinates from one coordinate system to another

## Contributing
- Report issues on [GitHub](https://github.com/rednotfound/VL.Mapsui/issues)
- How the package is built, tested and released, and why it is shaped the way it is: [the guide](https://github.com/rednotfound/VL.Mapsui/blob/main/docs/GUIDE.md)
- When making a pull-request, please make sure to read the general [guidelines on contributing to vvvv libraries](https://thegraybook.vvvv.org/reference/extending/contributing.html)

## Credits
Based on [Mapsui](https://github.com/Mapsui/Mapsui) (MIT) and [BruTile](https://github.com/BruTile/BruTile) (Apache-2.0), with [NetTopologySuite](https://github.com/NetTopologySuite/NetTopologySuite) (BSD-3-Clause) for geometry. Map data from OpenStreetMap is © OpenStreetMap contributors, available under the [ODbL](https://www.openstreetmap.org/copyright).

## License
[MIT](https://github.com/rednotfound/VL.Mapsui/blob/main/LICENSE)
