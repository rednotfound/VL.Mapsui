# Node plan, 2026-12: fix the existing nodes, then add features

Written 2026-12-05 after reviewing all 33 nodes against the `vvvv-node-design` skill
(`~/.claude/skills/vvvv-node-design/SKILL.md`) and against VL.Globe, the sibling that was brought in
line with it on 2026-11-23..28. The trigger was the maintainer's own find: **`Graticule` is a layer
and has no `Enabled` pin.**

**The goal and the items that make 0.1.0 are in [ROADMAP.md](ROADMAP.md)** (2026-12-05); this file is
how each item is built.

Order of work: **phase 1 changes no feature, only the shape of nodes that exist; phase 2 adds
features.** Each item lands with its help patches fixed (`Compile-HelpPatches`), the shape test
below green, and a look in vvvv.

## Status

| phase | state |
|---|---|
| 0 - shape test | **done 2026-12-05**: `NodeShapeTests` (39 findings on the old code, 0 now) |
| 1.1 - 1.5 | **done 2026-12-05**, branch `feature/node-shape`, merged into `main` the same day (PR), not published |
| 1.6 - decisions | **all three taken by the maintainer 2026-12-05 and done**: Position (Vector2), CenterOn / ZoomToLevel on a Trigger; ZoomByWheel's five inputs left as they are |
| 1.x - VL.Overworld | **open**: its patches use the old pins and depend on published 0.0.2-alpha; migrate when it moves to the next VL.Mapsui. Dry run: 6 patches migrate as they are; `Tutorial 1.1` has a Y pin with a value on it, which the script does not handle yet |
| 2.1 - colour ramps | **done 2026-12-05**: `StyleByValue` gained `Colors` (Mapsui's `FillColorBlend`), help wired, seen in vvvv |
| 2.2 - dash, caps, joins | **done 2026-12-05**: `VectorStyle` gained `Line Dash` (in line widths), `Line Cap`, `Line Join` (SkiaSharp enums, defaults Mapsui's: Butt, Round); help wired, seen in vvvv |
| 2.3 - image marker | **done 2026-12-05**: new node `SymbolStyle (Image)` (Image, Scale, Rotation, Anchor - since 2026-12-12 an SKImage from ImageReader, Rotation in cycles, no Status), help `HowTo Mark places with a picture`, seen in vvvv. PNG/JPG only: SVG is refused because vvvv 7.4's ExCSS 4.0.5 breaks Mapsui's SVG reader |
| 2.4 - label halo, box, offset | **done 2026-12-05**: `LabelStyle` gained `Halo Color`, `Halo Width` (0 = none), `Background Color` (alpha 0 = none), `Offset` (pixels, y down, added to the marker clearance); defaults unchanged; help wired, seen in vvvv. Known gap: the clearance above a `SymbolStyle (Image)` marker uses the 32 px default, not the picture's height - accepted by the maintainer 2026-12-09, `Offset` adjusts it |
| 2.5 - TMS | **done 2026-12-05**: new node `TMS` (XYZ's pins; `{y}` counts from the bottom, `{-y}` read the same; XYZ refuses `{-y}` and names TMS). A node of its own by the maintainer's choice over `{-y}` in XYZ (OpenLayers/QGIS/JOSM) or a flag (Leaflet `tms`, MapLibre `scheme`). XYZ and TMS share `UrlTileLayer`; a TMS cache folder is keyed apart from XYZ's. Help `HowTo Use a TMS service` (IGN Argentina; merged into `HowTo Use any tile service` 2026-12-09), seen in vvvv. Not `TmsTileSourceBuilder` (a TileMap document fetch first) |
| 2.6 - WMS | **done 2026-12-05**: new node `WMS` (URL, Layers, Styles, Transparent + the layer switches), one GetMap per 256 px tile as Leaflet's `tileLayer.wms` (the maintainer's choice over Mapsui's one-image-per-view `WmsProvider`); WMS 1.1.1, EPSG:3857, PNG fixed; `STYLES=` always sent (terrestris refuses a GetMap without it); parameters it writes are taken out of a pasted URL. Help `HowTo Use a WMS service` (terrestris), seen in vvvv |
| 2.8 - ImageLayer | **done 2026-12-05**: new node `ImageLayer` (Image - an SKImage since 2026-12-12 -, Bounds, Opacity, Name, Enabled; Status), a PNG/JPG stretched over the bounding box of a geometry - Leaflet's `imageOverlay`, OpenLayers' `ImageStatic`. Bounds read as `Geometry` reads SRIDs (0/4326 lon/lat, 3857 metres, others refused by name). Drawn as a Mapsui `RasterFeature` with a `RasterStyle`; Enabled ON (fetches nothing). Each new placement empties the style's bitmap cache, which otherwise keeps up to 32 decoded copies (measured: 100 kept after 100 moves). Help `HowTo Lay a picture over the map` (`plan.png`, drawn for it), seen in vvvv over Kyoto. Not offered: four corners (rotation), as MapLibre's image source |
| 2.9 - everything under the pointer | **done 2026-12-05**: `Pick` gained `Features` (every feature under the point, topmost first, each once though Mapsui reports one record per style) and `Layers` (the layer of each), from Mapsui's `MapInfoRecords`; `Result`, `Hit`, `Layer` unchanged, so saved links hold. The outputs keep their identity while the same features are under the point. Help `HowTo Pick everything under the pointer` (new; merged into `HowTo Pick what you clicked` 2026-12-09), seen in vvvv. **VL.Globe's `Pick` returns the topmost only**: the family now differs there until it gains the same two outputs ([VL.Globe#1](https://github.com/rednotfound/VL.Globe/issues/1)) |
| 2.10 - navigation limits | **done 2026-12-05**: `Map` gained three optional pins (shown from its menu), `Min Zoom Level`, `Max Zoom Level` (0 = as far as the layers go) and `Max Bounds` (a geometry's box, read as `ImageLayer` reads Bounds; the whole view stays inside, Mapsui's `ViewportLimiterKeepWithinExtent`, MapLibre's and Leaflet's `maxBounds`), and a `Status` output. Pins on `Map` over a `Limit` node by the maintainer's choice, as MapLibre's map options and VL.Globe's GlobeCamera. `Max Bounds`, not `Bounds`: `MapWindow`'s Bounds is its window. Min = Max locks the zoom (Mapsui's ZoomLock sample). `MapWindow` has the same three optional pins and `Status` (the maintainer, the same day: "mapwindow 也加"). Help `HowTo Keep the map inside an area` (`MapWindow`; the Kanto plain, a graticule to drag offline), seen in vvvv |
| 2.10 - rotation | **not done** (the maintainer, 2026-12-05: "我们真的有旋转的需求么？毕竟是纯粹的2d地图"): no use on a 2D map yet, and Mapsui's keep-within limiter does not support it. 2.14 loses its rotate sample |
| 2.12 - moving points | **built 2026-12-06**: new node `MovingPoints` (Features, Key, Style, Duration, Opacity, Name, Enabled; Status). Not Mapsui's `AnimatedPointLayer`: `AnimatedPointFacts` measured six defects in it (a point not drawn within one duration never arrives, a retarget mid-move jumps back, DistanceThreshold freezes instead of jumping, gone points stay, unkeyed points pile up, the system clock), so the maintainer chose our own: matched by a Key attribute, linear from where the point is over Duration seconds of vvvv's frame clock, clamped, gone points removed; the curve is optional pins `Transition` and `Mode` with vvvv's own tweener enums (Linear by default, the maintainer's request 2026-12-06). Help `HowTo Move points smoothly` (a bus reported once a second by `S+H`, `FeatureLayer` ring beside the `MovingPoints` dot) |
| 2.14 - view animation | **built 2026-12-06** (branch `feature/phase2`, with 2.12): `CenterOn` and `ZoomToLevel` take `Duration` (seconds of vvvv's frame clock, 0 jumps and is the default) and optional `Transition` / `Mode` (Sine InOut when unset); the zoom eases in levels; a drag or the wheel ends a move. New node `FlyTo` (Longitude, Latitude - one `Center` Coordinate since 2026-12-12 -, Zoom Level, Duration - 0 by the distance until 2026-12-14, 0 jumps since (the maintainer: "0 就是 0") - Trigger; Output, Flying), van Wijk's path as MapLibre and VL.Globe. Not Mapsui's Navigator animation (`ViewAnimationFacts`: system clock, resolution eased linearly). Zoom around a point is the wheel's. Help `HowTo Glide the view` (merged into `HowTo Set the view` 2026-12-09) |
| 2.15 - rasterizing | **built 2026-12-06** (branch `feature/phase2`): new node `Rasterize` (Layer, Opacity, Name, Enabled; Status) - any layer drawn once into tiles by Mapsui's `RasterizingTileLayer`, with a rasterizer handed in (left out, the tiles stay empty and nothing says so). 20,000 polygons: about 160 ms a frame drawn, 0.5 ms as tiles, the same pixels (`RasterizingFacts`). A node, not a switch on `FeatureLayer` (measured, then chosen; see the review list). Pick goes through to the features. Help `HowTo Draw a heavy layer smoothly` |
| 2.16 - tiles from a folder | **built 2026-12-06** (branch `feature/phase2`): new node `TileFolder` (Folder, Format - dropped 2026-12-12, read from the first tile -, TMS, Attribution, Opacity, Name, Enabled ON; Status) over BruTile's `FileCache` - checked first, because BruTile's constructor creates a missing folder (`TileFolderFacts`); a missing tile is null, not an exception; the schema ends at the folder's deepest level, so deeper views draw those tiles larger. Help `HowTo Show tiles from a folder` with a sample: `plan.png` cut into 17 JPG tiles by `tools\Cut-Tiles.ps1`, gdal2tiles-style rows |
| 2.11 - more widgets | **not done** (the maintainer, 2026-12-05): vvvv draws UI over the map itself (ImGui, Skia in a `Group`, as `HowTo Put UI over the map`); Mapsui's button, text box, mouse coordinates, hyperlink and performance widgets add nothing a patch lacks |
| 2.13 - my location | **not done** (the maintainer, 2026-12-05): the position source is not a map's business, and a point plus an accuracy circle is a `FeatureLayer` |
| 2.7 - Shapefile | **out of this package** (the maintainer, 2026-12-05): reading data files is not VL.Mapsui's goal. A reader package would output NTS `Feature`s for `FeatureLayer`, as VL.NetTopologySuite.GeoJSON does; which package is not decided |

Found on the way and fixed with phase 1: a Trigger on the first frame was overwritten by the map's
first view (`ViewTrigger.cs`, NOTES.md 2026-12-05).

---

## Phase 0: a test that holds the shape

Before moving any pin, add `NodeShapeTests` (reflection over the built assembly, like
`NodeDocsTests`), so the order cannot drift again:

- an input named `Enabled` is the **last** input;
- an input named `Trigger` is the last input, or the last before `Enabled`;
- an output named `Status` is the **last** output;
- every node whose main output is `Mapsui.Layers.ILayer` has `Enabled`, `Opacity` and `Name`;
- `OpenStreetMap` and `XYZ` default `Enabled` to the value decided in 1.3.

It goes red on today's code: that is its negative test.

## Phase 1: the existing nodes

### 1.1 Every layer node has the same three switches (`Enabled`, `Opacity`, `Name`)

They are three properties of Mapsui's `ILayer` and of every map library's layer (MapLibre
`visibility` / `*-opacity` / `id`; OpenLayers `setVisible` / `setOpacity`). `Enabled` costs nothing
when off: the Skia renderer skips the layer, and a tile layer keeps its memory cache
(MAPSUI-SURFACE.md, "Layers - draw order and visibility"). `Opacity` was listed there as "not
wrapped yet".

| node | today's inputs | missing |
|---|---|---|
| `Graticule` | Degrees Spacing, Show Labels, Line Color, Line Width | **Enabled**, Opacity, Name, a `Status` output |
| `Geometry` | Geometries, Fill Color, Line Color, Line Width | **Enabled**, Opacity, Name |
| `FeatureLayer` | Features, Style, Enabled, Name | Opacity; Enabled is not last |
| `OpenStreetMap` | Enabled, Cache | Opacity, Name; Enabled is not last |
| `XYZ` | URL Template, Attribution, Enabled, Cache | Opacity, Name; Enabled is not last |

Target shape: `main input(s), configuration, Opacity, Name, Enabled` (VL.Globe's tile nodes:
`url, attribution, opacity, cache, enabled`). `Name` is what `Pick`'s `Layer` output and
`LayerInfo`'s `Names` print.

### 1.2 `Enabled` last everywhere else

`TileCache` (Enabled, Folder), `ScaleBar` (Map, Enabled, Units, Corner), `ZoomButtons`
(Map, Enabled, Corner). Pins link by name, so a saved patch keeps its links; only the layout of the
node changes.

### 1.3 The default of `Enabled` on the fetching layers

The skill records the maintainer's decision of 2026-11-28 ("我以为xyz什么的默认也是关的，只有render默认是开就行"):
anything that fetches is OFF by default, as vvvv's UdpClient, VideoPlayer, SerialPort are; VL.Globe
changed that day. VL.Mapsui's `OpenStreetMap` and `XYZ` are still ON (CLAUDE.md rule 2, decided
2026-11-15) and published that way. Confirmed by the maintainer 2026-12-05, and done: default OFF, `Status` says "off - switch
Enabled on to fetch", rule 2 in CLAUDE.md and docs/RULES.md rewritten, help patches unchanged
(they already ship the toggle wired and off).

### 1.4 `Trigger` last on the Navigate nodes

`ZoomToLayer` (Map, Layer, **Trigger**, Margin) and `ZoomToLayers` (Map, **Trigger**, Margin):
move Margin before Trigger, as VL.Globe's `ZoomTo (Geometry, Margin, Trigger)`.

### 1.5 `MapWindow` gets `Title` and `Enabled`

Skia's `Renderer` and `SceneWindow` have both; the skill's window shape is
`Bounds, Bound to Document, Input, Title, configuration, Enabled`. `MapWindow` has neither: the
title is fixed to "Map". Enabled ON by default (a window). Patched definition: after the change,
decompile `VL.Mapsui.vl.dll` and read `MapWindow_P.Update` (links into a patched definition can be
dropped in silence).

### 1.6 Decisions for the maintainer (each breaks saved patches' links; all agreed 2026-12-05)

- **Mouse positions as one `Position` (Vector2)** instead of `X`, `Y` floats: `Pick`, `Click`,
  `Drag`, `DragBetween`, `ZoomByWheel`, `ScreenToWorld`, `WorldToScreen`. vvvv's `Mouse` node
  outputs `Position` as a Vector2 (VL.Skia.vl), and VL.Globe's `Pick` takes `Position`. Today a
  patch needs a `Vector (Split)` before every one of these nodes. A renamed pin drops the link in a
  user's patch, so this is a one-time break, best before 0.1.
- **`CenterOn` / `ZoomToLevel` apply every frame.** Wired to an IOBox they hold the view and the
  mouse cannot move the map. VL.Globe made them process nodes with a `Trigger`. Same choice here, or
  keep the static form and teach a `Changed` in the help.
- `ZoomByWheel` has five inputs (docs/RULES.md's to-do list); `NotchSize` could become an optional
  pin.

## Phase 2: new features

Ordered by value for the effort. Each starts with rendering the Mapsui property in a test before
writing the pin (three Mapsui properties have turned out to be inert: MAPSUI-SURFACE.md).

| # | feature | node(s) | Mapsui type | note |
|---|---|---|---|---|
| 2.1 | colour ramps for choropleths | `StyleByValue` gains stops, or a `ColorRamp` | `ColorBlend` | Rainbow7 and friends; the obvious next pin |
| 2.2 | line dash, caps, joins | `VectorStyle` pins or a `Pen` node | `Pen`, `PenStyle`, `PenStrokeCap`, `StrokeJoin` | render each first |
| 2.3 | an image as a point marker | `SymbolStyle (Image)` | `SymbolType.Image`, `BitmapRegistry` | owns a bitmap: a process node, disposes it |
| 2.4 | label halo, background, offset | `LabelStyle` pins | `LabelStyle` | today the halo is fixed inside the node and the background box is switched off |
| 2.5 | TMS tiles | `TMS` layer | `TmsTileSourceBuilder` | Y axis flipped; same cache and User-Agent rules |
| 2.6 | WMS | `WMS` layer | `WmsProvider` / WMS as tiles | the public-authority raster standard |
| 2.7 | Shapefile | `Shapefile` (reads to NTS features) | `Mapsui.Nts.Providers.Shapefile` | data, not drawing: **not here** (2026-12-05), a reader package's |
| 2.8 | an image on the map | `ImageLayer` | `ImageLayer` / `RasterizingLayer` | a picture with a world extent |
| 2.9 | everything under the pointer | `Pick` gains a spread output | `MapInfo.MapInfoRecords` | `Pick` returns the topmost today |
| 2.10 | navigation limits | optional pins on `Map` (done) | `Mapsui.Limiting` | keep the map inside an area / zoom range; rotation not done |
| 2.11 | more widgets | `MouseCoordinates`, `TextBox` | widgets | MouseCoordinates conflicts with routing the mouse through the patch |
| 2.12 | moving points | `MovingPoints` (done) | `AnimatedPointLayer` (measured, not used) | vehicles, trails |
| 2.13 | "my location" | a layer taking position, heading, accuracy | `MyLocationLayer` | drawing is easy; the position source is not ours (see below) |
| 2.14 | view animation | a `Duration` pin (seconds, as `MovingPoints`, the maintainer 2026-12-06; 0 = jump) on `CenterOn` and `ZoomToLevel` | `Navigator` `duration` / `easing` arguments, `Mapsui.Animations` | added 2026-12-05 by the maintainer; five of Mapsui's samples (centre, centre and zoom, fly to, zoom, zoom around a point; the sixth, rotate, went with 2.10's rotation). Measure first whether the animation runs without a `MapControl` driving `UpdateAnimations` |
| 2.15 | rasterizing | a switch or a wrapping node over `FeatureLayer` | `RasterizingLayer`, `RasterizingTileLayer` | added 2026-12-05 by the maintainer; nine samples, one feature: many features drawn once into a picture. Measure the frame time with and without before choosing the shape |
| 2.16 | tiles from a folder | `TileFolder` layer: `Folder` (Path), `TMS` + the layer switches (`Format` dropped 2026-12-12: read from the first tile); ON by default, it fetches nothing | BruTile's file tile provider; our `UrlTileLayer` | added 2026-12-05 by the maintainer: maps offline, and a big picture cut into tiles (`gdal2tiles`, which numbers rows TMS-style by default). The open answer once MBTiles was refused. The help must say OSM's policy forbids bulk-downloading its tiles for this |
| 2.17 | ~~highlight and explain what was clicked~~ **dropped 2026-12-06 with the maintainer: built from the nodes there are, the patch needed a FrameDelay (Pick reads the map the highlight goes back into), a highlight layer kept under the data so Pick would not hit it, and either a dozen Skia nodes in pixel space or a LabelStyle on that layer - too roundabout to teach. Pick already hands back the feature and its attributes. If hover highlighting is asked for, the way in is a style node, `StyleByKey` (an attribute equal to a value -> one style, else another), as Mapsui's SelectionStyle sample does - a new node, not a help patch** - the plan was: | no node: `HowTo Pick what you clicked` gains a highlight layer (`Pick` -> `FromValue` -> a second `FeatureLayer` on top) and an info box drawn by Skia at `WorldToScreen` | `SelectionStyle` sample, `CalloutStyle` | added 2026-12-05: the maintainer wants no callout node; may re-arrange that patch afterwards |

### The services for 2.5 and 2.6 (surveyed and probed 2026-12-05; each tile/image LOOKED AT)

Chosen with the maintainer; each goes into its help patch, toggle wired and OFF (rule 2), so the
help is also the test. Public Web Mercator TMS servers are rare now: the candidates came from JOSM's
imagery index (`https://josm.openstreetmap.de/maps`, every keyless `{-y}` source).

- **TMS: IGN Argentina, Argenmap.** `https://wms.ign.gob.ar/geoserver/gwc/service/tms/1.0.0/capabaseargenmap@EPSG:3857@png/{z}/{x}/{-y}.png`.
  Zoom 10, x 345, TMS y 407 drew Tigre / San Isidro / Olivos with the city along the bottom edge -
  the area just north of Buenos Aires, so the flip is right. A TileMap document (origin bottom-left)
  sits at the same URL without the tile path, so Mapsui's `TmsTileSourceBuilder` can be tested too.
  Attribution "Instituto Geográfico Nacional de la República Argentina" (JOSM's wording; IGN states
  none). **Terms, read 2026-12-05:** no named licence. The GeoServer capabilities say Fees "none"
  and AccessConstraints "Se permite buscar, acceder, ... reutilizar y redistribuir libremente la
  información publicada por este servicio según el Artículo 2 de la Ley 27.275"; IGN's Argenmap page
  calls it "un servicio libre y gratuito" for "cualquier visualizador de mapas web". No usage limit
  stated, nothing against a published example. Second source: NLS historic maps (`geo.nls.uk`, `{-y}`).
- **WMS: terrestris OSM-WMS.** `https://ows.terrestris.de/osm/service?`, layer `OSM-WMS`, EPSG:3857.
  A 400 x 300 GetMap of Tokyo came back as a correct map. **Terms, read 2026-12-05**
  (terrestris.de/produkte/freier-osm-wms/): free, "Ideal zum Testen, Entwickeln und für den
  allgemeinen Gebrauch", no promised availability, no fixed request limit; free access up to about
  1:25,000 (closer, the free tiles carry a watermark - zoom 12 in the help is about 1:140,000);
  productive business use is "Eingeschränkt", Premium recommended. The capabilities add that using
  it accepts their privacy policy. Required credit (their OSM-WMS page): "© OpenStreetMap
  contributors, © Natural Earth Data, © GEBCO Bathymetric Compilation Group 2019, © terrestris" -
  the help's Attribution box carries it since 2026-12-05 (it had only OSM and terrestris). Alternative:
  NASA GIBS (`https://gibs.earthdata.nasa.gov/wms/epsg3857/best/wms.cgi?`, imagery, free, credit NASA).
- Dead on 2026-12-05: NYC map tiles (every tile is a "service has moved" picture - it matched
  itself as TMS and XYZ, a false proof caught by looking), mundialis WMS (404), PDOK WMS (404).

### Not planned

- **Editing geometry on the map** (`Mapsui.Nts.Editing`). VL.NetTopologySuite's `GeometryEditor`
  already edits geometry, at authoring time in an editor window, with the OSM basemap from this
  package behind it. Mapsui's editing is the other thing: editing at **run time**, inside the
  running map, by the end user of the vvvv program (add point / line / polygon, drag and insert
  vertices, rotate, scale features in a `WritableLayer`). Only worth building when a program needs
  its user to draw.
- Projection nodes: VL.PROJ's. UI hosts and renderer internals: never.
- **Decided not to do, 2026-12-05** (the maintainer, going through Mapsui's remaining samples one by one):
  - **A callout node** (`CalloutStyle`): one box for a clicked feature is drawn better by vvvv
    (2.17 was to teach it; dropped 2026-12-06); many standing boxes are `LabelStyle`'s background and offset.
  - **WMTS**: no node and no help for now, few ask for it. Most Web Mercator WMTS services are
    already an `XYZ` template (`{TileMatrix}/{TileRow}/{TileCol}` -> `{z}/{y}/{x}`).
  - **Stacked labels** (`StackedLabelProvider`, Mapsui's only answer to crowded labels: near points
    grouped per view, their labels listed in a box). Needs a provider-backed layer; `VisibleRange`
    covers the usual case. Mapsui 4.1.9 has no general label collision.
  - **WFS**: data, not drawing - the reader side, like Shapefile. Most servers answer GeoJSON
    (`outputFormat=application/json`), so `HTTPGet` -> `FromGeoJSON` -> `FeatureLayer` works today;
    a demonstration would be VL.Overworld's (two packages; NOTES: `HTTPGet` inside a Keep loop is
    disposed every frame).
  - Also: 2.11 widgets, 2.13 my location, MBTiles, ArcGIS, Bing, Shapefile and GeoTIFF reading.

## For the maintainer's review at the end of phase 2

The maintainer, 2026-12-06: "我先不看了，你继续进行下去，然后记着，我最后统一看". Everything below was
decided or left unseen without them; each line says where to look.

- **Help merged, 2026-12-09 (the maintainer: merge the clear overlaps; layouts may change)**: `Glide
  the view` now sits below `Set the view`, `Pick everything under the pointer` below `Pick what you
  clicked`, `Use a TMS service` below `Use any tile service` - pasted as blocks, the base patches'
  own nodes untouched; each merged patch opens two windows (the second 40 px offset). 33 -> 30
  patches; arranged by the maintainer during the walk (2026-12).
- **2.12 `MovingPoints`**: linear by default (not Mapsui's CubicOut); `InOut` as the default `Mode`
  (matters only once a curve is chosen); unkeyed or duplicate-key points jump instead of moving; the
  help `HowTo Move points smoothly` was laid out by script, then arranged by the maintainer during the walk.
- **2.12, seen in vvvv 2026-12-06**: the `Transition` / `Mode` pins - Elastic Out overshoots and
  settles on each report (NOTES).
- **2.14**: `Duration` 0 by default on `CenterOn` / `ZoomToLevel` (old patches unchanged); Sine InOut
  as their default curve, where `MovingPoints` has Linear; our own animation on the frame clock, not
  Mapsui's; **a new node `FlyTo`** (not in the plan's "shape", which named only the Duration pins -
  added because the "fly to" sample cannot be built from the two, and VL.Globe has the same node);
  `HowTo Glide the view` is a new patch beside your `HowTo Set the view`, which is untouched.
- **2.14, seen in vvvv 2026-12-06**: the glide (Go) and the flight (Fly) as shipped; a drag on a
  30 s scratch glide found the zoom not stopping, fixed (`ViewLedger.cs`) and re-seen: a drag now
  stops a glide and a flight entirely. Laid out by script; arranged during the walk.
- **Branch**: 2.12, 2.14 and the items after them are on one branch, `feature/phase2` (the
  maintainer, 2026-12-06: one branch is simpler to propose); `feature/moving-points` was folded in.
- **2.14, a choice**: if one move starts while another node's move is still running (FlyTo
  triggered mid-glide), both keep writing and the node downstream wins each frame. MapLibre cancels
  the older one; not done here, as a chained Go must start two moves at once.
- **Tools**: `build.ps1` and `Compile-HelpPatches.ps1` now refuse only a vvvv on THIS repository,
  not any vvvv (NOTES 2026-12-06).
- **2.15, the shape**: the plan left "a switch or a wrapping node over `FeatureLayer`" open. Chosen:
  a node `Rasterize` between a layer and the Map (works on any layer, Mapsui's own shape, no pin
  added to `FeatureLayer` / `Geometry`). Mapsui's TILE rasterizer, not the one-picture one (that one
  shows a stale picture while panning). Its `Name` defaults to "Rasterize"; `Pick` reports the
  source layer's name, `LayerInfo` this one's.
- **2.16**: `TileFolder` got an `Attribution` pin the plan did not list (tiles made from someone's
  data still owe a credit; XYZ and TMS have it) - 7 inputs. The help ships a sample folder, `plan
  tiles` (17 JPG files beside the patch, made by `tools\Cut-Tiles.ps1`), with TMS ON in the patch
  (it is how gdal2tiles numbers rows; the note says what switching it off does). JPG, not PNG, so
  the package check can still tell it from a cache that wrote into help\. `Test-VLPatch`'s guard
  against a Path box on a Folder pin now looks at TileCache only. Laid out by script; arranged during
  the walk. **Seen in vvvv 2026-12-06**: the plan drawn from the folder, Status "zooms 14 to 16
  from plan tiles".
- **Open, found while looking at 2.15 and 2.16**: after closing every window, vvvv's process stayed
  behind for both patches (not for `HowTo Draw the map in another CRS`). Cause not found - NOTES.md,
  2026-12-06. To find it: the stuck process's call stacks (`dotnet-stack report -p <pid>`), or
  closing patches one by one to see which node holds it.
- **2.15, help**: `HowTo Draw a heavy layer smoothly` - 50,000 random points, a `Rasterize` toggle
  (off: the patch opens on the slow way, so switching it on shows the difference); laid out by
  script; arranged during the walk (now 10,000 points). **Seen in vvvv 2026-12-06**: it draws; Status said "drawn into tiles"
  with the toggle off, now "off". At the opening zoom the 50,000 points merge into one red block -
  a closer Initial Zoom Level, or fewer points, would show them as points. The toggle itself was not
  switched in vvvv (your browser was in front).
- **Phase 3 (the small version you chose: "跨仓库今后再处理")**: `Map`/`MapWindow` `SRID` is an
  OPTIONAL pin, after Initial Zoom Level; refused for 0 and degrees. On such a map: layers take
  only that SRID; tile layers draw nothing (Status says so); WMS asks for that SRS; the map frames
  its layers (Initial Center unused); Graticule, CenterOn, FlyTo do nothing, the lon/lat outputs are
  NaN. **CenterOn and FlyTo say nothing about it** - they have no Status pin; adding one would be a
  new output on both. Layer nodes now return an empty layer instead of none for geometry the map
  cannot take. Help `HowTo Draw the map in another CRS`, laid out by script, arranged during the
  walk. Seen in vvvv.

## The maintainer's walk through the help, 2026-12-09 to 12-20 (finished: all 29 seen; #21 Stack several layers removed 12-14)

**2026-12-20: #25 to #30 seen, the walk is finished.** First the 20 patches rewritten to one introduction were photographed and fixed (overlaps from the longer introductions, headings all `Use ...!`, the stale VL.NetTopologySuite pin dropped; f270281). #25 `Drive the map with the mouse` rebuilt in two blocks - the map's own mouse beside a map driven by nodes with `Interactive` off (the maintainer: one Interactive toggle over a bare grid showed nothing; 198103b). #26-#28 and #30 arranged by the maintainer. #29 `Put UI over the map` rebuilt (the maintainer: the slider drove nothing): ImGui buttons fire `ZoomIn` / `ZoomOut`, two sliders set the Opacity of the grid and of a square, each through a `Channel` (05aec13). Every help picture retaken and looked at; then the pictures left git (local only, 9e0f704).

**2026-12-14/15: #22 to #24 seen; then every HowTo lost its notes.** #22 Show a layer only at some zooms: ZoomToLevel -> FlyTo back to the square. #23 Frame your data: "Navigate nodes" removed (no such node). #24 Set the view rebuilt as one map, one window, a button per node, approved ("这个help patch似乎问题不大", e03b5a3). Then the maintainer's rule "一段总介绍，尽可能不写注释，顶多保留osm的enable边上的那个" applied to all 28 other HowTos (57ddd62, bd86a7c; HELP-PATCH-STYLE.md top). The walk resumed at #25 on 2026-12-20 (above).

**2026-12-11, later: #18 seen, resume at 19.** #18's notes now sit beside their nodes and name the link to cut (the maintainer could not tell which). Then every note in 29 HowTos was trimmed (the maintainer: too detailed, does anyone write this much?): 123 / 209 characters p50 / p90 down to 87 / 147, none beside a node over 150 (HELP-PATCH-STYLE.md, 2026-12-11). Only text and box heights changed.

**2026-12-11: #14 to #17, resume at 18, `Style mixed geometry`.** #17: MovingPoints kept for matching by ID (a Damper per slot swaps points), its help now trains on the Yamanote line (NOTES 2026-12-11). #14 lost its hand-wired mouse (Drag,
ZoomByWheel and their feeders: a map moves by itself). #16 asked who limits the camera - a tile
layer did, through Mapsui; now only Map's pins do, and the patch wires TileFolder's levels into them
(NOTES 2026-12-11).

**2026-12-10, after phase 4: #9 to #13 seen, resume at 14, `Draw many features`.** Each patch the
maintainer saved was committed as they left it. What it changed: the two CRS patches point at each
other (#10: "this patch is only MapWindow's SRID" - kept as a task page); `Geometry` gained an
optional `Point Size` (#13: 50,000 points at 32 px covered Tokyo, the example did not hold); #13's
note about Pick went - **the patch had no Pick**. Then every help patch's notes were read against
the nodes, boxes and values it holds (the maintainer: look for notes about things that are not
there): no other such note. Still owed: "a rasterized layer can still be picked" as a note in
`Pick what you clicked` (#27), and #9 redone as one square written in three CRSs.

### 2026-12-09 (stopped at 9 of 30)

One patch at a time in Help.xml's order, opened by script (`Open-HelpPatch.ps1`, our pid only). Seen:
1 Overview - 8 Draw a geometry without remarks; **resume at 9, `HowTo Draw geometry in another CRS`**.
Patches 1-8 were saved from vvvv 8 during the walk (8 files modified, not committed: layouts, and
8.0 writes `<NugetDependency>` WITHOUT a Version, which `Test-VLPackage` now fails - see below).

- **#9 `Draw geometry in another CRS`**: hard to read - two squares, and the third (EPSG:28992, "in
  Norway" if read as degrees) is not drawn by design, so there is nothing to look for. Proposed: the
  same square in Kyoto written three ways (4326 drawn, 3857 drawn on top of it, a local plane CRS
  refused), the refusal shown next to it.
- **The `Status` output reads like a comment** (the maintainer, on #9's third `Geometry`: "这个更像是
  注释，而不是能是一个pin的status的output"). Decided: **phase 4 below, route B.**

## Phase 4: `Success` and `Error Message` instead of `Status` (decided 2026-12-09, route B)

**Why.** A `Status` string with a sentence in it ("1 feature, but 1 of them is in EPSG:28992 and NOT
drawn. The map takes ... Reproject to 4326 first.") is documentation in an output: nothing can be
wired to it, and the advice belongs in the tooltip and the help. Measured the same day:
- vvvv's C# packs (out parameters read from metadata): `stateOutput` 54, **`success` 31**, `error` 27,
  **`errorMessage` 12** (CoreLib's `Try...` nodes: the pair), `status` 8, `isOpen` 3 (MIDI devices).
- 498 `.vl` files (vvvv 7.4's packs + the community in the NuGet cache), output pins: **`Success`
  2984**, `Error` 431, **`Error Message` 397**, `Last Error` 236, `Failure` 171, `Status` 119 (mostly
  one pack, VL.Fuse). Nobody puts a sentence of advice in an output.

**The shape** (route A - keep `Status`, shorten it - was offered and not chosen):
- Every node that has `Status` now ends its outputs with **`Success`** (bool) and **`Error Message`**
  (string), in that order, last. `Success` = what was given was used (drawn, fetched, read);
  `Error Message` = empty when `Success`, otherwise ONE short fact, no advice: `EPSG:28992 not
  supported`, `folder not found: D:\tiles`, `no zoom folders`, `cannot read pin.svg: SVG`.
- **Off is not a failure**: `Enabled` off gives `Success` true and an empty message (the toggle shows
  that it is off; vvvv's own fetching nodes say nothing when disabled).
- **Readouts become typed outputs or go**: counts, cache size, "zooms 14 to 16 from plan tiles" are
  not errors. Kept only where a patch needs the number (`TileCache` already has typed outputs);
  the rest is the diagnostics overlay's.
- The advice moves to the pin's `///` remarks and the help patch's notes.
- Breaks every saved link to `Status`: help migrated by script, VL.Overworld's patches after,
  NodeShapeTests and PinSensitivityTests follow. The family's other packages (VL.NetTopologySuite,
  VL.Globe, ...) get the same rule when next touched (skill `vvvv-node-design`, section 6).

**Built 2026-12-10 on branch `feature/phase4`** (commits d1ad864 nodes + tests, 23a026e patches):
- Every node's `Status` is `Success` + `Error Message`, last; `Map`'s pair comes first in C#
  (`Update(out success, out errorMessage, ...)`) and so last on the pin list after `Result`.
  `src\VL.Mapsui\Outcome.cs` sets the pair and words "not drawn" / "n of m not drawn".
- **Nothing connected is not a failure either** (no Path, no URL, no Bounds, no layer): `Success`
  true, message empty. Off, busy, a cache switched off: the same.
- Typed outputs where the reading was what a patch shows: `Graticule`'s `Spacing` (0 until a view is
  drawn), `TileCache`'s `Folder In Use`, `TileFolder`'s `Min Zoom Level` / `Max Zoom Level`. Dropped:
  feature counts, the picture's size, "drawn into tiles", "waiting to frame".
- A tile layer whose cache cannot be used says so too (`cannot cache to Z:\...: ...`), the same
  message as `TileCache`'s.
- `NodeShapeTests` fails a `Status` output and checks the pair (negative-tested: a `Status` put back
  on `VisibleRange` turns it red). 650 tests.
- `MapWindow` outputs `Map`, `Success`, `Error Message` (read in the decompiled `VL.Mapsui.vl.dll`).
  The help: every box and note says `Error Message`; `Cache tiles` shows `Folder In Use`, `Show tiles
  from a folder` shows `Max Zoom Level` (both links read in the generated C#). Test-Patches 61 + 3.
- ~~The maintainer opens and checks every help patch; the help pictures are retaken after~~ - done
  2026-12-20 (the walk, above). Still later: VL.Overworld's patches and the family's other packages.

## Phase 3: a map in another CRS (agreed 2026-12-05, after phase 2)

The map is Web Mercator today. Mapsui can draw a map in any projected CRS (its `WMS Projection`
samples draw the Dutch national grid); people want it for national grids, where distance and area
are true (Japan's plane rectangular CS, JGD2011, EPSG:6669-6687), and for the poles. The shape
agreed with the maintainer: **the patch projects, the map draws.**

- `Map` gains an `SRID` pin, 3857 by default (today's behaviour).
- A geometry whose SRID is the map's is drawn as it is; any other is left off with `Status` naming
  VL.PROJ's `Reproject` and the code to project to - today's rule for unknown codes, generalised.
- Where the map itself needs degrees (`Graticule`, `ScreenToWorld`, the scale bar), it asks a
  service from `AppHost.Global`, as VL.PROJ already registers `ICrsCatalog` (defined in
  VL.NetTopologySuite) for the GeometryEditor: with VL.PROJ installed it works, without it `Status`
  says so. **VL.Mapsui still does not depend on VL.PROJ.**
- Tile layers cut in Web Mercator (`OpenStreetMap`, `XYZ`, `TMS`, `TileFolder`) refuse a non-3857
  map in `Status`; `WMS` asks for the map's CRS with a tile grid computed for it; `ZoomToLevel`
  becomes a scale.
- First, measured: Mapsui 4.1.9's drawing, picking and scale bar on a non-3857 map (its own WMS
  projection sample), and a WMS serving a Japanese plane rectangular zone as the real test.

**Measured 2026-12-06 (`CrsMapFacts`, 6 tests):** drawing and picking take a Viewport with no CRS and
work in any units; `Map.CRS` reaches the layers in `FetchInfo`, and a Web Mercator `TileLayer` ignores
it (fetches the Gulf of Guinea for Tokyo's zone IX numbers); `ScaleBarWidget` does not draw with
Mapsui's own projection and, given one, still multiplies by cos(latitude) - 100 m drawn as 123 px in
Tokyo. **And `ICrsCatalog` only describes a code; it transforms nothing**, so "ask AppHost.Global for
degrees" means a new interface in VL.NetTopologySuite, implemented by VL.PROJ, both released first.

**The small version, agreed with the maintainer 2026-12-06 ("跨仓库今后再处理"):** no new service,
no other repository. **Built the same day** (branch `feature/phase2`; NOTES.md has what was measured
and seen): as below, with `MapCrs.cs` and `CrsTileLayer.cs`; `CrsMapTests` 17.
- `Map` gains `SRID` (3857 default). 0 and 4326 are refused (a map is drawn in a projected CRS); any
  other code is taken as metres. The map tells the layers it holds (`MapCrs`); a layer node reads it
  on its next frame.
- `Geometry`, `FeatureLayer`, `MovingPoints`, `ImageLayer` and `Max Bounds`: on a 3857 map as today;
  on another map a geometry in the map's SRID is drawn as it is, anything else is left off and
  `Status` says to `Reproject` it to that code.
- Tile layers cut in Web Mercator (`OpenStreetMap`, `XYZ`, `TMS`, `TileFolder`) draw nothing on
  another map and say so. `WMS` asks for the map's code (its tile grid is only numbers; GetMap takes
  any BBOX). `Rasterize` works as it is (same reason).
- The scale bar on another map: one map unit is one metre, no cos(latitude).
- Nodes that take or give degrees (`Map`'s Initial Center, `CenterOn`, `FlyTo`, `Graticule`,
  `ScreenToWorld`/`WorldToScreen`'s Coordinate, `ViewportInfo`) say in `Error Message` or by NaN
  that they work on a 3857 map only; `Map` frames its layers instead of the Initial Center.
- Later, with VL.PROJ: the transform service, and then degrees everywhere.

### About "my location" (2.13, not done - kept for the reasoning)

`MyLocationLayer` itself only draws: a point, a heading arrow, an accuracy circle, animated between
updates. The hard part is where the position comes from, and none of it is a map's business: a
desktop has no GPS; Windows' location API needs a Windows-specific target and the user's location
permission; IP location is city-coarse. A layer that takes `Longitude`, `Latitude`, `Heading`,
`Accuracy` pins and leaves the source to the patch (a serial GPS, a phone over OSC) is small. To be
measured: whether Mapsui 4.1.9's `MyLocationLayer` animates without a `MapControl`.
