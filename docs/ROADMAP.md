# VL.Mapsui — roadmap to 0.1.0

Written 2026-12-05 from a session with the maintainer that went through every feature Mapsui shows
and decided, one by one, what this package is for. **When everything below is done, 0.1.0 is
released** (the maintainer: "这些做完之后就考虑发0.1的正式版本了"). Until then the 0.0.x-alpha line
continues as before.

How each item is built is in [PLAN-NODES.md](PLAN-NODES.md) (the item numbers are its own); what
Mapsui offers and what is wrapped in [MAPSUI-SURFACE.md](MAPSUI-SURFACE.md); what failed in
[../NOTES.md](../NOTES.md).

## The goal

**VL.Mapsui draws maps in vvvv, the way vvvv's own packs work, and does nothing else.**

- **It draws**: tile layers, the user's geometry and features, pictures; styles; navigation; picking.
- **It does not read data.** Files and services that deliver data (Shapefile, GeoTIFF, WFS) belong to
  reader packages that output NetTopologySuite features, as VL.NetTopologySuite.GeoJSON already does.
- **It does not project.** Coordinates move between systems with VL.PROJ, in the patch where the user
  sees it. VL.Mapsui does not depend on VL.PROJ.
- **It does not build UI.** Buttons, text, boxes over the map are vvvv's own (ImGui, Skia); the help
  teaches how to put them there.
- **It backs open formats and services.** Mapbox's MBTiles, Esri's ArcGIS services and Bing are not
  supported (the maintainer: Mapbox is not open source, and the others are commercial services under
  their owners' keys and terms).

## The measure

Against Mapsui 4.1.9's own sample app, 98 samples in 13 categories, of which 65 are within the goal
above (the other 34 and why: [MAPSUI-SURFACE.md](MAPSUI-SURFACE.md), top).

| | samples within the goal |
|---|---|
| when this was written (2026-12-05) | 33 of 64 (52%), 43 with the partial ones |
| planned with everything below | 55 of 64 (86%) |
| **done, 2026-12-06** (every item below built; 2.17 dropped, so 52, not 55) | **52 of 64 (81%)**, 62 with the partial ones |
| still out after it | 9: centre-only limits and a pan lock (partly: `Max Bounds` keeps the whole view, `ToSkiaLayer`'s Interactive stops all of the mouse), SVG (3, blocked by vvvv's bundled ExCSS 4.0.5; Mapsui needs 4.2), an image atlas, animated symbols, a geometry-simplifying provider, a theme over a Shapefile |

Judged from each sample's code, not run. Re-measure when an item lands.

## What 0.1.0 needs

Phase 1 (every node's shape) and phase 2 items 2.1-2.6, 2.8 and 2.9 are done and on `main`; 2.10
(limits; rotation dropped) too.

| # | item | what the user gets | samples |
|---|---|---|---|
| 2.12 | moving points | vehicles, trails, things that move between updates | 2 |
| 2.14 | view animation | `CenterOn` and `ZoomToLevel` glide over a `Duration` instead of jumping | 5 |
| 2.15 | rasterizing | many features drawn once into a picture, for speed | 9 |
| 2.16 | `TileFolder` | tiles from a folder: maps offline, a big picture cut into tiles | 1 |
| phase 3 | a map in another CRS | national grids (Japan's plane rectangular zones), the poles; the patch projects with VL.PROJ, the map draws | 2 |

Order: as listed. 2.12 is next. Each item goes: Mapsui fact test -> node with frame-loop tests ->
help patch -> compile -> a look in vvvv -> NOTES -> commit. Phase 3 starts by measuring Mapsui on a
non-3857 map before any node changes.

Also before 0.1.0:

- **The maintainer reviews phase 2 as a whole** (agreed when the plan was written).
- **VL.Overworld moves to the new pins** (`Position`, the Trigger on `CenterOn` / `ZoomToLevel`,
  `Status` become `Success` + `Error Message` in phase 4); put aside for now by the maintainer, but its patches open red against 0.1.0 otherwise.
- ~~A label's clearance above an image marker~~ - settled 2026-12-09 by the maintainer: the 32 px
  default stays, `LabelStyle`'s `Offset` adjusts it.
- VL.Overworld's migration stays put aside (the maintainer, 2026-12-09).
- The release only after the maintainer has tested everything (2026-12-09).
- **The release itself** follows the `vvvv-package-release` skill and [RELEASE.md](RELEASE.md): the
  gate, the install-back from nuget.org, the maintainer's upload. Whether 0.1.0 drops the `-alpha`
  suffix is the maintainer's call at release time (the family has been prerelease-only so far;
  VL.Globe's 0.1 went out as `0.1.0-alpha`).

## Decided not to do (2026-12-05)

| what | why |
|---|---|
| Editing geometry on the map | VL.NetTopologySuite's `GeometryEditor` edits at authoring time; run-time editing waits for a program that needs its user to draw |
| More widgets (2.11): button, text box, mouse coordinates, hyperlink, performance | vvvv draws UI over the map itself (`HowTo Put UI over the map`) |
| My location (2.13) | where a position comes from is not a map's business; a point and a circle are a `FeatureLayer` |
| A callout node | standing boxes are `LabelStyle`'s background and offset; one box for the clicked feature is vvvv's to draw |
| Highlight + info box in `HowTo Pick what you clicked` (2.17, dropped 2026-12-06) | too roundabout with the nodes there are (a FrameDelay, a layer kept under the data, a dozen Skia nodes); `Pick` already hands back the feature. If asked for: a style node `StyleByKey`, as Mapsui's SelectionStyle sample |
| Stacked labels | Mapsui's only answer to crowded labels needs a provider-backed layer; `VisibleRange` covers the usual case |
| WMTS | few ask; most Web Mercator WMTS services are already an `XYZ` template |
| Shapefile, GeoTIFF, WFS | reading data: a reader package's (WFS answering GeoJSON already works through `HTTPGet` -> `FromGeoJSON`) |
| MBTiles, ArcGIS, Bing | not open (above) |
| Custom styles and widgets | renderer internals |

A decision here can be reopened; adding a node later breaks no saved patch.
