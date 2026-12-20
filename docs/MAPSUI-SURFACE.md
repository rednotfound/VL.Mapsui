# What Mapsui offers, and how much of it is wrapped

Measured 2026-08-14 by reflecting over the assemblies in `deps\` with an assembly resolver
attached, because loading them without one silently drops every type that mentions
NetTopologySuite — which is most of the interesting ones.

| assembly | public types |
|---|---|
| `Mapsui` | 191 |
| `Mapsui.Nts` | 58 |
| `Mapsui.Rendering.Skia` | 40 |
| `Mapsui.Tiling` | 17 |
| **total** | **306** |

**Measured 2026-12-05: 51 of Mapsui's 306 public types are used by `src\` (17%); 48 of the
222 left after the three kinds this package will never wrap (UI hosts, renderer internals, WFS XML
plumbing - 84 types) (22%).** Read from the assemblies' metadata, a type counting when `src\` names
it; five same-name matches were removed by hand and two used without being named
(`ViewportExtensions`, `MapInfo`) added.

**By feature, against Mapsui's own sample app (4.1.9, 98 samples in 13 categories), judged
2026-12-05: 33 can be done with this package (three of them with a sibling: GeoJSON, VL.PROJ), 13
partly (a patch can get there with vvvv's own nodes, or a nearby service works), 52 not; 35 and 50
since 2.12, 2026-12-06; 40 and 55 since 2.14 the same day; 49 and 64 since 2.15; 50 and 65 since 2.16; 52 and 67 with phase 3's small version (the two WMS
projection samples: a map in the WMS's CRS, `Map`'s `SRID`; judged from code, not run against a real
WMS in a national grid).** By
category: Geometries 5/5, Demo 4/5, MapView 6/8, Projection 2/3, Data Formats 5/18, Styles 4/11,
Navigation 4/7 (since 2.10's limits), Widgets 2/8, Special 1/3; Animations 7/9 (2.12's two animated-point samples by our own `MovingPoints`, and 2.14's centre,
centre and zoom, fly to, zoom and zoom around a point - `CenterOn` / `ZoomToLevel` with a Duration,
`FlyTo`, and the wheel - 2026-12-06); Performance 9/10 (rasterizing, by `Rasterize`, 2.15,
2026-12-06); nothing yet of Editing (9), Info - callouts (2). Judged from each sample's code, not run.
Without the 33 this package has said it will not do (Editing, "Not planned" in PLAN-NODES; a
custom style and a custom widget, which are renderer internals; the WMS sample reprojecting through
DotSpatial, which is VL.PROJ's work; the four whose point is reading a file - Shapefile with labels,
Filtering on shapefile, Shapefile with projection, GeoTiff; the two MBTiles samples; the five
widgets of PLAN-NODES 2.11 and the three my-location samples of 2.13, both dropped 2026-12-05;
ArcGIS image and Bing; WMTS (2), stacked labels and WFS (2), dropped the same day; the viewport
rotation animation, with rotation, after 2.10): 52 of 64 (81%), 62 of 64 (97%) with the partial ones (the two callouts count as partial: vvvv draws them).
**With the plan built** - 2.12 moving points (2, done), 2.14 view animation (5, done), 2.15
rasterizing (9, done), 2.16 tile folder (1, done), phase 3 (the two WMS
projection samples, done in its small version) - **52 of 64 (81%)**; 50 without phase 3 (55 until 2.17, selection and callouts, was dropped on 2026-12-06). What stays out: centre-only limits
and a pan lock (partly done: `KeepCenterInMap`, `PanLock`), SVG (3, vvvv's
ExCSS), an image atlas, animated symbols, a geometry-simplifying provider, a theme over a Shapefile.

This document exists so "what is missing" is a list rather than a feeling. It is also how the
boundary with VL.GIS gets decided: twice already, something we planned to build in VL.GIS turned
out to be sitting in a Mapsui dependency we already ship.

---

## Wrapped

| node | category | what it is |
|---|---|---|
| `OpenStreetMap` | `Mapsui.Layers` | `TileLayer` over the OSM tile source, taking a cache |
| `XYZ` | `Mapsui.Layers` | any slippy-map URL template — the package stops being about one basemap |
| `TMS` | `Mapsui.Layers` | the same, rows counted from the bottom (BruTile's `YAxis.TMS`); `{-y}` is read as `{y}` |
| `WMS` | `Mapsui.Layers` | a WMS service, one GetMap per 256 px tile (BruTile's `WmscRequest`), as Leaflet's `tileLayer.wms` |
| `ImageLayer` | `Mapsui.Layers` | a PNG or JPG stretched over the bounding box of a geometry, as Leaflet's `imageOverlay` |
| `FeatureLayer` | `Mapsui.Layers` | features + a style → `MemoryLayer`. **The NTS → Mapsui adapter lives here** |
| `VectorStyle` | `Mapsui.Styles` | fill, outline, width. Stateful on purpose — see below |
| `LabelStyle` | `Mapsui.Styles` | writes an attribute of each feature. `LabelColumn` names an attribute, so one style labels a thousand features differently |
| `Geometry` | `Mapsui.Layers` | the shortcut: shapes and one colour, composed from the three above |
| `TileCache` | `Mapsui.Layers` | the disk cache itself: where tiles go and how much is there |
| `MapWindow` | `Mapsui` | nothing of Mapsui's: `Map` + `ToSkiaLayer` + VL.Skia's `Renderer` in one patched node, with `Map`'s optional limits. Mapsui's own equivalent, `MapControl`, is a UI-framework control and is not wrapped |
| `Map` | `Mapsui` | the `Map` and its layer collection; optional `Min Zoom Level`, `Max Zoom Level`, `Max Bounds` set the Navigator's `OverrideZoomBounds`, `OverridePanBounds` and `ViewportLimiterKeepWithinExtent` |
| `ViewportInfo`, `LayerInfo` | `Mapsui` | readers — centre, resolution, size; layer count and busy |
| `CenterOn`, `ZoomToLevel`, `ZoomByWheel`, `DragBetween` | `Mapsui.Navigate` | the navigator |
| `ZoomToLayer`, `ZoomToLayers` | `Mapsui.Navigate` | put the view where the data is, on a trigger. Framing every frame would pin the view and the map could not be moved |
| `Drag`, `ZoomIn`, `ZoomOut` | `Mapsui.Navigate` | stateful gestures — they remember the previous frame |
| `ScaleBar`, `ZoomButtons` | `Mapsui.Widgets` | Mapsui's own furniture, added to a map once each |
| `SymbolStyle`, `StyleByGeometry` | `Mapsui.Styles` | what a point looks like, and one style per geometry type |
| `VisibleRange` | `Mapsui.Layers` | the zoom levels a layer is drawn at — the only thing that reduces a busy map |
| `Pick`, `ScreenToWorld`, `WorldToScreen` | `Mapsui` | asking the map what is under a coordinate, and back |
| `ToSkiaLayer` | `Mapsui.Skia` | the bridge into VL.Skia's scene graph, including the press a widget gets |
| `TileFolder` | `Mapsui.Layers` | tiles from a folder on disk, `{z}/{x}/{y}` through BruTile's `FileCache`, with a provider of our own that answers a missing tile with nothing (`FileTileProvider` throws); TMS rows for gdal2tiles |
| `MovingPoints` | `Mapsui.Layers` | points that slide to each new position over a Duration on vvvv's frame clock, matched by an ID - ours, not Mapsui's `AnimatedPointLayer` |
| `Rasterize` | `Mapsui.Layers` | any layer drawn once into tiles, Mapsui's `RasterizingTileLayer` |
| `Graticule` | `Mapsui.Layers` | a longitude/latitude grid, ours (see below) |
| `SymbolStyle (Image)`, `StyleByValue` | `Mapsui.Styles` | a PNG or JPG marker; one style per value between two ends (the choropleth) |
| `FlyTo` | `Mapsui.Navigate` | the view flies out and back in (van Wijk's path), on a trigger |
| `Click` | `Mapsui.Widgets` | hands a press to the widgets, for a map whose `Interactive` is off |
| `DiagnosticsLayer` | `Mapsui.Debug` | an overlay: viewport, layers, cache, last press, and the rebuild alarm |

**`ToFeatures` was removed on 2026-09-25**, before anything was published. It read a patch's own
record by reflection - one property of type `Geometry` became the shape, every other property an
attribute - and the user questioned it while reviewing `HowTo Draw many features`: the record is the
user's, so the node imposed a convention nobody could see until `Status` complained. It also broke
the bundling rule in `docs/RULES.md` - the `Feature` it hid is a concept a patch meets anyway
(`Pick` returns one, `Split` takes one apart, labels and themes read its attributes) - and it
depended on how the editor stores a record, which had already broken it once (NOTES.md,
2026-08-15). Its one real saving, attributes without an `Add` chain, did not justify that. The
performance argument it carried belonged to building the data once, which a `Spread<Feature>` built
in `Create` or a `Cache` region gets equally. The shape now taught: records for the data, a
`ForEach` that `Split`s each and builds a `Feature [NTS.Feature]`, `FeatureLayer` takes the spread.
No sibling patch used it.

**ZoomAt and Refresh were removed the same day**, after the user found both inert in `HowTo Set the view`. `ZoomAt` only works with a one-frame pulse - measured: Steps held at 1 for 120 frames moved level 5 from 4892 to 4882 m/px, because each call restarts Mapsui's wheel animation, while one frame of 1 lands exactly on level 6 - so an IOBox showed nothing, and the nodes that need it (`ZoomByWheel`, `ZoomIn`, `ZoomOut`) already make the pulse. `Refresh` is called by every node that moves the map and by `Map` when its layers change, so no patch of this package's nodes ever needs it. Both stay as internal methods.

**`Feature` and `Split` are no longer here.** They moved to VL.NetTopologySuite's `NTS.Feature`
category on 2026-08-22, because a feature is a data-model object that must be constructible
without a map engine — this package only draws and picks them, converting into Mapsui's own
`GeometryFeature` at the `FeatureLayer` boundary, exactly as Mapsui itself converts in its
`GeoJsonProvider`. The evidence is in vl-nettopologysuite's `docs/ARCHITECTURE.md`, "Where a
feature lives". Internally this package keeps `FeatureHelper` (not a node) for its own plumbing.

### The layer philosophy — what the surface above stands on (recorded 2026-09-24)

Written down after the user asked the three questions in order, because the answers ARE the
package's design and were living only in commit messages.

**Feature is neither library's concept.** It is the field's shared data model — OGC Simple
Features / ISO 19125: *an abstraction of a real-world phenomenon*, in data a **geometry plus an
attributes table**. GeoJSON (RFC 7946) carries the same model to everyone; NTS implements it in
its companion package `NetTopologySuite.Features` (data model, below rendering); Mapsui defines
its own render-side `IFeature` and converts at the layer boundary. That layering is why our
`Feature` node lives in VL.NetTopologySuite, not here (the paragraph above).

**A layer is a per-view feature provider, plus the how and the whether.** `ILayer` is three
things: `GetFeatures(box, resolution)` — *"what do you have in THIS view?"* — a `Style`, and the
switches (`Enabled`, `MinVisible`/`MaxVisible`, `Opacity`). The word comes from acetate-overlay
cartography, but the abstraction is the question. Everything on a map is a layer, and they differ
only in **where the features come from**: `FeatureLayer` holds them in memory; a tile layer
fetches bitmap squares per view; `Graticule` computes its lines per view. (That is also why the
graticule's 2026-09-24 rebuild from a world-sized feature set to view-driven was the *correct*
fix and not a workaround — it returned to the question the abstraction asks.)

**The dividing line between the layer nodes is attributes**, one sentence:
*geometry answers "where, what shape"; a feature answers "what is this".*

| rung | node | when |
|---|---|---|
| shapes only | `Geometry` | you have a geometry (a WKT) and want to see it — one colour, no fake empty attribute table |
| geometry + attributes | `FeatureLayer` | anything that asks "what is this": `Pick`/hover, `StyleByValue`, `LabelStyle` all read attributes |
| computed / fetched per view | `Graticule`, tile layers | the features are a function of the view, not a set in memory |

vl-overworld's teaching ladder is deliberately isomorphic to this: chapter 1 is pure geometry,
2.1 introduces the feature (your shapes gain names), picking and choropleths come later. The
concept layering and the node layering are the same decision, made once (2026-08-22) and
consulted since.

---

### Graticule — ours, not Mapsui's (added 2026-09-23)

Mapsui ships no lat/lon grid at all (verified: no `Graticule` in Mapsui 4.1.9's assembly), so
`Graticule [Mapsui.Layers]` is generated here — and since 2026-09-24 it is **view-driven**, the
way every desktop GIS grid is (defect nine, NOTES.md: the first, world-sized version built 24.5
million label features at one fine spacing). `GraticuleLayer : BaseLayer` computes only the
meridians/parallels crossing the view `GetFeatures` asks for, memoised per (view, spacing,
labels); every line is two vertices (both straight in WebMercator). `Degrees Spacing 0` (the
default) is **automatic**: a 1/2/5-ladder value giving ~6 lines across, following the zoom; a
positive value is honoured until a view would hold over 100 lines, then coarsens up the ladder;
negative = no layer. `Show Labels` puts each crossing's own coordinates beside it (point features
through `StyleByGeometry` → `LabelStyle`, the mixed-features fix reused) while the view's
crossings stay ≤ 400. Requested by vl-overworld Tutorial 01, whose tile-less map window had no
bearings. 10 tests incl. two pixel; help patch `HowTo Draw a graticule` (offline on purpose).

## Not wrapped

Ordered by what a map patch actually needs.

### Widgets — 2 of 10

Wrapped: `ScaleBar` (metric / imperial / nautical) and `ZoomButtons` (`ZoomInOutWidget`), both
confirmed on screen 2026-08-14, buttons included.

**`Attribution` was removed on 2026-09-26, before anything was published.** It put a `Hyperlink`
fed from the layers bottom right, and the credit seen there on 2026-08-14 was taken as its work.
It was not: **Mapsui 4.1.9's `MapRenderer` prints every layer's `Attribution` bottom right by
itself, with no widget on the map.** Measured offscreen (`AttributionRenderingFacts`): a layer with
a credit and an empty widget list puts 631 pixels in the bottom-right quadrant and none elsewhere;
the same layer without a credit puts none. The node's widget drew the same text in the same place,
so switching it off changed nothing and moving it only added a second copy — the user found both in
the GUI. The credit therefore comes from the layer, which is why `XYZ`'s `Attribution` pin matters
and a node cannot hide it.

**Corrected here, because this document said otherwise and it was wrong:** not every widget has a
renderer registered. Measured by constructing a `MapRenderer` and reading `WidgetRenders` — a thing
PowerShell cannot do, since it needs SkiaSharp's native library — **9 are registered**:
`BoxWidget`, `ButtonWidget`, `EditingWidget`, `Hyperlink`, `MapInfoWidget`,
`MouseCoordinatesWidget`, `ScaleBarWidget`, `TextBox`, `ZoomInOutWidget`. **`PerformanceWidget` is
not**, so wrapping it means registering a renderer by hand as well.

Not wrapped, with the reason each is not merely "next":

- **`MouseCoordinatesWidget`** needs the host to feed the map a mouse position. The map does read
  the mouse itself (`Interactive`), but a coordinates readout is the patch's: `ScreenToWorld` and a
  text, as `HowTo Convert screen and world` shows.
- **`PerformanceWidget`** needs the renderer registered by hand *and* render timings fed in from
  `MapsuiLayer` — the only one of the ten that touches the render loop.
- `TextBox`, `ButtonWidget`, `BoxWidget`, `MapInfoWidget`, `EditingWidget`. `MapInfoWidget` is the
  interesting one: it belongs with `Map.OnInfo` and "what did I click on", not with furniture.

**`Map.Widgets` is a `ConcurrentQueue<IWidget>` — append only, no removal.** So a widget node has
to be a `[ProcessNode]`: enqueue once, then drive it through `Enabled` and its properties. A static
method would enqueue a fresh widget sixty times a second, and nothing could ever take them out.

**Clicks are wired, not swallowed.** With `Interactive` on, the map presses its own widgets (since
0.0.4-alpha). With it off, `Click [Mapsui.Widgets]` takes `Map, Position, Pressed` — the same
shape as `Drag` — and reports `Handled`, so the patch can gate dragging with `Left Pressed AND NOT
Handled` and pressing a button does not also start a pan. A first version did this inside
`MapsuiLayer.Notify`, which quietly decided that a left press is what clicking a widget means; see
NOTES.md, 2026-08-14. vvvv's own statement of the idiom is in `VL.Skia`'s *Explanation Mouse and
Keyboard*: the Mouse node is connected to the Renderer it interacts with, and its position is wired
onward.

### Layers — draw order and visibility

**`LayerCollection` is an ordered list and nothing else.** `Add`, `Insert(index, …)`,
`Move(index, layer)`. No `MoveToTop`, no priority, no groups — Mapsui's layer **groups are a v5
feature** and 4.1.9 does not have them. `ILayer` carries thirteen properties and not one of them is
ordering. Index 0 is the bottom.

So order is position, which in a patch means the spread handed to `Map`. See
`docs/ARCHITECTURE.md` for why that is right and why no `Mapsui.Group` node exists: `Cons` is
already the group node on this chain.

**`MinVisible` / `MaxVisible` are wrapped as `VisibleRange`**, and they were worth checking before
wrapping: `get_MinVisible` occurs **zero times** in `Mapsui.Rendering.Skia.dll`, the same reading as
`LabelColumn` (works) and `UnitType` (dead). Rendered, they are a hard cut — 91204 pixels inside the
range, **0** outside. Two facts the node exists to hide: they are **read-only on the `ILayer`
interface** and settable only on `BaseLayer`, and they are **resolutions**, so a higher zoom level
is a smaller number and the two ends swap over.

**`Enabled` is checked in the Skia renderer itself** (`get_Enabled` appears there), so a disabled
layer costs nothing and draws nothing.

**`Enabled` is also the zero-cost way to switch basemaps, and the only one.** `TileLayer.RefreshData`
short-circuits on `if (Enabled …)` (`TileLayer.cs:105`), so a disabled layer in the collection issues
no requests **and keeps its 200–300 tile memory cache** (`MemoryCache<IFeature?>(200, 300)`, created
per layer in the `TileLayer` constructor). Switching back is then instant and touches neither disk
nor network.

Three things make this worth writing down rather than leaving to instinct:

- **Removing a layer from the collection does *not* preserve it.** `LayerCollection.cs:175-179`
  calls `AbortFetch()` **and `ClearCache()`** on everything it removes, and `Clear()` does the same.
  So "swap which layer is in the map" throws the memory cache away exactly as rebuilding does.
- **There is no `SetSource`.** `TileLayer.TileSource` is a get-only property over a `private
  readonly` field, and the schema, extent and attribution are all baked in at construction. Changing
  the source means a new layer, full stop.
- It is what everyone else does where they can: OpenLayers `setVisible(false)` keeps its 512-tile
  LRU, MapLibre's `visibility: none` retires tiles into `SourceCache._cache`, and Mapsui's own WPF
  `LayerList` sample toggles `Enabled` and `Opacity` and never touches the source. Leaflet cannot do
  it at all and destroys its tiles on `removeLayer` — which is a useful reminder that rebuilding is
  acceptable, not that keeping is unnecessary.

**But reuse the tile SOURCE either way.** Every `HttpTileSource` owns an `HttpClient`, is not
`IDisposable`, and is never released; one per rebuild is a leaked connection pool per rebuild. Both
layer nodes cache their sources for this reason — see NOTES.md, 2026-08-17.

**`Layer.Opacity` is wrapped since 2026-12-05**, as the `Opacity` pin of every layer node, beside
`Name` and `Enabled` (docs/PLAN-NODES.md 1.1). Rendered first (`OpacityRenderingFacts`): a black
square's centre over white reads red 0 at 1, 128 at 0.5 and 255 at 0.

**Labels do not rise to the top, and no ordering will make them.** A label is part of a feature's
style inside a layer, so a layer above covers the labels of a layer below — measured 2026-08-16,
label ink 28 pixels alone and 0 under a polygon layer. Cartography says labels go last; Mapsui says
layers go in order. The way to have both is a **label-only layer placed last**, which is what
Mapbox GL does with its symbol layers.

### Styles — 6 of 28

`VectorStyle`, `LabelStyle`, `SymbolStyle`, `StyleByGeometry` and `StyleByValue` are their own
nodes, which was the fix for the geometry layer's pin count and the Mapsui-idiomatic shape. Mapsui
also has `CalloutStyle`, `RasterStyle` (used inside `ImageLayer` since 2026-12-05, not a node), plus `Pen`, `Brush`, `Font`, `Offset`, `Sprite`,
`SymbolType`, `PenStyle`, `PenStrokeCap`, `StrokeJoin`, `UnitType` - the last three's useful part is
wrapped since 2026-12-05 as `VectorStyle`'s `Line Dash` (`PenStyle.UserDefined` + `DashArray`, in
LINE WIDTHS: Mapsui multiplies by the width), `Line Cap` and `Line Join` (SkiaSharp's enums, as
VL.Skia's Stroke shows them; Mapsui's `Pen` defaults to a Round join). `StyleCollection` is used but
not exposed: it is how `LabelStyle` carries an upstream style through, since a layer takes one style
and two were needed.

**`StyleByGeometry` is `Mapsui.Styles.Thematics.ThemeStyle`** — one style per geometry type, chosen
per feature as it is drawn. It exists because `SymbolStyle` draws points and **nothing else**, which
makes every map read from a real file a mixed-geometry problem. Three pins: Point, Line, Polygon.
See "styling mixed geometry" below; it is the one design decision in this package that was taken
twice.

**`StyleByValue` is `Mapsui.Styles.Thematics.GradientTheme`** — the value-driven sibling, wrapped
2026-08-23: a numeric attribute's `[Min, Max]` mapped onto the range between two styles, which is
what a choropleth is. Five pins mirroring Mapsui's own constructor. Three raw behaviours were
deliberately not shipped (a missing attribute styled as 0, mid-render exceptions, an
all-transparent `Min == Max`), and the interpolated styles are quantized to 64 cached steps so
their identities stay bounded — see NOTES.md, 2026-08-23. `ColorBlend` multi-stop ramps are wrapped
since 2026-12-05 as the `Colors` pin (a spread, evenly spaced from Min to Max; rendered in
`ColorRampTests`); Mapsui's named presets (Rainbow7 and friends) are not, since a spread IOBox holds
any of them.

**A style node is stateful, and the reason is worth carrying to the next one.** It holds no
resource, but its *identity* is compared downstream twice: a layer treats a new style object as a
change and rebuilds, and Mapsui keys its rendered-geometry cache on the style object
(`IFeature.RenderedGeometry` is an `IDictionary<IStyle, object>`). Handing out a fresh style per
frame therefore rebuilds every layer holding it. Reverting the cache to prove it turns 7 tests red.

`LabelStyle` is the difference between shapes on a map and data you can read, and what unblocked it
was not the style but the **attributes**: a label names a column, so it needed a patch to be able to
build a feature's attribute dictionary at all (via `Feature [NTS.Feature]`, in VL.NetTopologySuite
since 2026-08-22). `Collections.Dictionary`'s `Add` does it, with an
unconnected `Input` for the empty one to start from — measured 2026-08-14, and
`HowTo Label your data.vl` is the example.

`SymbolStyle` is wrapped now: `Shape` (our own `SymbolShape` — Ellipse, Rectangle, Triangle),
`Scale`, `Fill Color`, `Outline Color`. It is the style **for points** and takes `VectorStyle`'s
place in the chain rather than sitting beside it, because Mapsui's `SymbolStyle` *derives from*
`VectorStyle`.

What it buys is not visibility but *choosing* — and the measurement behind that sentence was
sharpened on 2026-08-16. A point with no symbol style is drawn as a **ring**: the fallback covers
**180 pixels** where a filled marker covers **952**, which is a 32-pixel disc plus its outline. So
"a point is already drawn" was true and misleading; against a busy basemap a ring is close to
invisible, and this node is five times the ink before anyone picks a colour. `Scale` multiplies
`SymbolStyle.DefaultWidth`, which is **32** — doubling it quadruples the area, asserted as a ratio
in `SymbolStyleTests` because antialiasing moves the exact count.

`SymbolType.Image` is deliberately absent from our enum: it needs a `BitmapId` from Mapsui's
`BitmapRegistry`, so loading, ownership and disposal of an image come with it, and none of that is a
style decision. A marker made from a file is its own node when it exists - and since 2026-12-05 it
does: `SymbolStyle (Image)` (`ImageSymbolStyleNode.cs`) takes an `SKImage` - since 2026-12-12, from Skia's
`ImageReader`, as `DrawImage` does (NOTES.md 2026-12-12; it took a Path until then) - holds one
`BitmapRegistry` id at a time, giving the old one back when the image changes, and maps VL's
`RectangleAnchor` onto a relative `SymbolOffset` (y up, measured). Rotation is in cycles. Mapsui's own
SVG reader stays unused: it needs ExCSS 4.2 and vvvv loads 4.0.5 (NOTES.md 2026-12-05).

**`UnitType` is in the list above but will not be wrapped, and the reason is measured rather than
chosen.** It offers `Pixel` and `WorldUnit`, which is exactly the marker-versus-measurement switch a
map wants, and `SymbolStyle.UnitType` selects between them. The Skia renderer never reads it: a
rectangle at scale 1 draws **1156 pixels under both settings at both zoom levels**, and the string
`UnitType` appears **zero times** in `Mapsui.Rendering.Skia.dll`. The pin was written, measured and
removed — a pin that does nothing is worse than no pin. `SymbolStyleTests` keeps the finding as an
assertion that goes red if a future Mapsui implements it.

The way to get a shape whose size means something is to **buffer the point into a polygon** and
style it with `VectorStyle`. That is not a workaround so much as the better answer: it scales with
the map because it is on the map, and it is pickable, intersectable and measurable, which a symbol
never is. Spherical mercator stretches with latitude, so a "unit" is a metre only at the equator and
about 0.82 of one at Kyoto — buffer in a metric projection when the number has to be metres.

**`LabelStyle.BackColor` defaults to opaque white**, which is the one Mapsui default we override
without exposing. Left alone it paints a solid box behind every label, centred on the feature being
labelled — it hid two hundred markers on 2026-08-16 and cut the drawn pixels by 71%. A halo and a
box do the same job and we already ship the halo.

**`Offset`, `HorizontalAlignment` and `VerticalAlignment` are used but not exposed either**, and
they are how a label gets out of its marker's way. Mapsui centres a label on its feature —
`Offset (0,0)`, both alignments `Center` — which is right for a polygon and wrong for a point with
a symbol on it. `LabelStyleNode` looks for a `SymbolStyle` on its `Style` input (recursively, since
`StyleCollection` nests), reads `SymbolScale`, and lifts the label by `16 × scale + outline/2 + 4`
pixels. **No pin, because nothing needs to be asked** — the node is already holding the symbol whose
size is the answer, and a patch that adds nothing gets the cartographically correct result. No
symbol upstream and nothing moves, which keeps a polygon's label at its centroid where it belongs.

`VerticalAlignment.Bottom` is what makes the arithmetic simple: measured 2026-08-16, it pins the
text's *bottom edge* to the offset point, so a 10-point and a 30-point label both end at y 199 and
the clearance never has to include half a text height.

**`CollisionDetection` is not set, and that absence is a measurement.** Eight labels three pixels
apart draw 763 pixels with it `true` and 763 with it `false` — inert on our render path, like
`UnitType`. Nothing here declutters labels; the answer for dense ones is not to draw them, which is
what `IStyle.MinVisible` / `MaxVisible` are for and is not wrapped yet.

**Before wrapping any Mapsui property, render it.** Three have now turned out to be inert
(`SymbolStyle.UnitType`, `LabelStyle.CollisionDetection`) or to behave differently from their name.
And the cheap check is only a hint: `LabelColumn` appears **zero times** in
`Mapsui.Rendering.Skia.dll` and works perfectly, because the read happens inside `Mapsui.dll`. A
zero in a metadata scan is a reason to measure, never a verdict — `ThemeStyle` also scores zero and
also works, which is exactly the pair that makes the scan useless on its own.

### Styling mixed geometry — the decision taken twice

**`SymbolStyle` draws points and erases everything else**, measured 2026-08-16: a polygon under one
covers **0 pixels**, where a `VectorStyle` covers 14884 and *no style at all* still manages 956. A
raw `Mapsui.Styles.SymbolStyle` behaves the same, so the renderer dispatches on the style's runtime
type and `SymbolStyle : VectorStyle` buys nothing. Any file with more than one geometry kind — which
is any real file — loses half its contents to this, silently.

**The first fix was wrong and shipped for an afternoon.** A `Style` pin on `SymbolStyle` stacked a
`VectorStyle` underneath so the polygon renderer would find one. Polygons returned; every point
gained a second concentric circle, because a `VectorStyle` draws its own 32-pixel marker there too,
and `Scale` below 1 stopped doing anything — 0.6 measured 22 pixels across alone and 34 stacked,
which is simply the default. **A fix that adds an artifact is not a fix.**

**The right answer already existed in Mapsui and in every other mapping library**: dispatch by
geometry type. OpenLayers takes a style function returning
`styles[feature.getGeometry().getType()]`; Mapbox GL splits `circle` / `line` / `fill` / `symbol`
into layer types; Leaflet has `pointToLayer` beside `style`; a QGIS layer is single-geometry-type
with its own renderer. Mapsui's version is `ThemeStyle`, and `StyleByGeometry` wraps it. Each
feature is drawn once, by the style meant for it — every geometry type through the node puts down
exactly the pixels its style puts down alone.

Two facts about `ThemeStyle` worth knowing before touching it:

- **`GetStyle` cannot be overridden.** Reflection reports it virtual, which is only how an interface
  implementation looks; the compiler answers `CS0506`. Pass the dispatch to the base constructor as
  a function over the constructor's *parameters* — C# forbids `this` there.
- **A `null` from `GetStyle` draws nothing and throws nothing.** So an unwired geometry pin is a
  silent disappearance, and `FeatureLayer`'s `Error Message` names it: *"not drawn: StyleByGeometry's
  Polygon pin is not wired"*.

### `FeatureLayer.Status` (since phase 4, 2026-12-10: `Success` and `Error Message`)

An output pin, added because this node is **the only one that sees the features and the style at the
same time**. Everything else in a patch can be truthful while the screen is empty: `Parses` reads 1,
`Layers Built` reads 1, and a polygon is missing because the style cannot draw it. It said the
count normally, and otherwise which features will not be drawn and what to wire; since phase 4 it
gives `Success` and one short `Error Message` (*"1 of 5 not drawn: no numeric 'v' attribute"*), the
advice in the tooltip and the help.

The claim it replaces was written from memory about how Mapsui divides work between its renderers,
in a document whose whole purpose is to be trusted about exactly that. Left as a marker: plausible
and wrong is the failure mode this file is most exposed to.

### Layers — 2 of ~10

Wrapped: `MemoryLayer`, `TileLayer`; a `MemoryLayer` holding one `RasterFeature` is the `ImageLayer`
node (2026-12-05) - a picture over an extent, which Mapsui's own `ImageLayer` (an image fetched
per view from a provider) is not. `RasterizingTileLayer` is wrapped by `Rasterize` (2.15). Not: `ImageLayer`, `RasterizingLayer`,
`WritableLayer`, `MyLocationLayer`, `ObservableMemoryLayer<T>`, `GenericCollectionLayer<T>`,
`VertexOnlyLayer`, `AnimatedPointLayer` (measured and replaced by our own `MovingPoints`, 2026-12-06: AnimatedPointFacts).

`WritableLayer` matters for interaction: it is the one the editing tools mutate.

### Data sources — 0

- **`Mapsui.Nts.Providers.Shapefile.ShapeFile`** — reads Shapefiles, with a quadtree index. **Will
  not be wrapped** (below): it queries the file per view and hands out no features, so a patch never
  holds the data.
- **`Mapsui.Providers.Wms.WmsProvider`** — WMS servers, the standard way public authorities publish
  raster layers. Not used: the `WMS` node asks per tile instead (below).
- **`Mapsui.Providers.Wfs`** — WFS, the vector equivalent (22 types of query-building machinery).
- `MemoryProvider`, `ProjectingProvider`, `FilteringProvider`, `StackedLabelProvider`.

Five tile sources are wrapped now — `OpenStreetMap`, the general `XYZ` template, which covers
most public raster services, `TMS` (2026-12-05), the same template with the Y axis flipped, `WMS`,
and `TileFolder`, tiles from disk.
`TMS` does not use `TmsTileSourceBuilder`, which reads the service's TileMap document first: a
second request and a wait for an extent and zoom range a Web Mercator map does not need. And `WMS`
(2026-12-05), a WMS service asked per tile through BruTile's `WmscRequest`, so it shares the cache
and the lifetime of the others; not `WmsProvider`, which asks for one image per view, re-requested
on every pan, with no disk cache.

**Editing is now the largest gap.** Picking is done; drawing and editing geometry on the map is not.

### Interaction — 1 of 2

`Pick` wraps the hit test, through `IRenderInfo.GetMapInfo` rather than through `Map.Info` — the
event route is what a UI control uses, and an event is the wrong shape for a patch that wants a
value per frame. `ScreenToWorld` / `WorldToScreen` sit beside it on `ViewportExtensions`.

Four things had to be measured first, and each is asserted in `MapsuiHitTestFacts`: a layer must set
`IsMapInfoLayer` (default **false**, silent when off), the hit edge is exact, `margin` does not widen
a geometry hit, and a miss still carries a world position. Details and dates in `NOTES.md`,
2026-08-15.

`MapInfo.MapInfoRecords`, the full stack of everything under the point, is `Pick`'s `Features` and
`Layers` since 2026-12-05 (PLAN-NODES 2.9): topmost first, each feature once, though Mapsui gives
one record per style (`PickAllFacts`). Not wrapped: `MapInfoWidget` (Mapsui's own on-map readout -
a patch that has `Pick` can draw its own, and better).

- `Mapsui.Nts.Editing` — `EditManager`, `EditMode`, `Geomorpher`, `AddInfo`, `DragInfo`,
  `RotateInfo`: drawing and editing geometry on the map with the mouse. Nine types, and it is the
  most patch-shaped feature Mapsui has.

### Projection — used internally, not exposed

`SphericalMercator`, `Projection`, `ProjectionDefaults`, `CrsHelper`, `CrsIdentifier`, `Mercator`.
We call `SphericalMercator.FromLonLat` / `ToLonLat` wherever degrees meet the map, and that is the
whole of it. **None of this becomes nodes: reprojection belongs to VL.PROJ** (`Reproject`, `CRS`;
PROJ 9.5 with the EPSG database, on nuget.org since 2026-11-14), which replaced the retired
VL.GIS and its ProjNet wrapper. Mapsui's own `Projection` knows spherical mercator and nothing
else, so wrapping it would give a second, weaker `Reproject`.

What this package does with a CRS is read it: `Geometry` and `FeatureLayer` look at each
geometry's SRID, project 0 and 4326, take 3857 as it is, and leave anything else off the layer
with `Success` false and `Error Message` naming the code. On a map whose optional `SRID` is
another projected CRS, only geometry in that SRID is drawn. See `docs/ARCHITECTURE.md`, "The CRS travels on
the geometry".

### Animation, fetching, rendering internals

`Mapsui.Animations` (9), `Mapsui.Fetcher` (7), `Mapsui.Rendering` (12) and the Skia render stack.
Mostly machinery a patch should not see. `MouseWheelAnimation` is the exception already met once:
its `Duration` is why a wheel zoom eases rather than jumps, and its `GetResolution` reads only the
*sign* of the delta.

---

## Will not be wrapped

- **The UI hosts.** `Mapsui.UI.*` for MAUI, WPF, Avalonia, Blazor and so on. vvvv is the host here,
  and `ToSkiaLayer` is the whole of that bridge.
- **Renderer internals.** `Mapsui.Rendering.Skia`'s style renderers and caches are how Mapsui draws;
  a patch has no business there.
- **The WFS XML plumbing.** 22 filter and XPath types exist to build one request. If WFS is wrapped
  it gets a node that takes a URL and a layer name, not a filter builder.
- **Reading data files: Shapefile, GeoTIFF** (the maintainer, 2026-12-05). A map engine draws; reading
  a format is a reader package's job, the same rule that keeps GeoJSON in VL.NetTopologySuite.GeoJSON.
  What such a reader should look like, measured in Mapsui 4.1.9's source the same day:
  - Shapefile: NetTopologySuite's own `NetTopologySuite.IO.Esri.Shapefile` reading to `Feature`s, which
    `FeatureLayer` draws. Mapsui's `ShapeFile` provider would hand the patch nothing. The work is in the
    `.dbf` encoding (`.cpg`; Japanese data is often Shift-JIS) and the `.prj` CRS, set as the SRID.
  - GeoTIFF: Mapsui's `GeoTiffProvider` (in `Mapsui.Extensions`, which brings LibTiff, SQLite, DotSpatial
    and Brotli) throws without a `.tfw` world file beside the image and ignores the GeoTIFF's own
    georeferencing and CRS, so most real files fail. A reader would take both from the file, leave
    the CRS to VL.PROJ, and hand a picture and its bounds to `ImageLayer`. VL.Globe's terrain would use it.
- **MBTiles** (a whole tile set in one SQLite file, for maps offline; Mapbox's format). The maintainer,
  2026-12-05: Mapbox is not open source and this family does not want to back it. Also spares the
  SQLite native library.
- **ArcGIS services and Bing** (the maintainer, 2026-12-05): commercial services under their owners'
  keys and terms, the same reason as MBTiles. A service that speaks open WMS or XYZ is reached by
  those nodes anyway.
- **WFS** (the maintainer, 2026-12-05): data, the reader side. A server answering GeoJSON already
  reaches `FeatureLayer` through `HTTPGet` and VL.NetTopologySuite.GeoJSON's `FromGeoJSON`.
- **WMTS, stacked labels, a callout node** (the same day): not now; reasons in PLAN-NODES, "Not planned".

---

## How this list gets used

Work through it in batches, verifying each in the GUI before starting the next, and update the
tables above as things move from one section to the other. When a batch reveals that Mapsui
already does something VL.GIS planned to build, record it in both repositories — that has happened
twice now and it is the main reason this document exists.
