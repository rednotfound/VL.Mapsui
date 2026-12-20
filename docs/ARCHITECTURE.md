# How VL.Mapsui is put together

What this package is responsible for, what it deliberately is not, and the one boundary that keeps
it from becoming isolated. Measurements and dates live in [NOTES.md](../NOTES.md); the rules for
writing a node live in [RULES.md](RULES.md); what is wrapped and what is not lives in
[MAPSUI-SURFACE.md](MAPSUI-SURFACE.md). This file is the shape.

---

## The pipeline

```
        TileCache ──────────┐
                            ▼
                    OpenStreetMap ─────┐
                                       │
NTS Geometry ──► Feature ──┐           ├──► Map ──► ToSkiaLayer ──► VL.Skia Renderer
                           ├──► FeatureLayer                              ▲
            VectorStyle ───┘                                              │
                                                                          │
   the mouse: the map answers it itself (left drag, wheel, widgets) ──────┘
   or, with Interactive off: Console ──► MouseState ──► Drag · ZoomByWheel · Click · ZoomIn
```

`Geometry` still exists as the shortcut for "some shapes, one colour, on the map"; inside, it is a
`VectorStyle` and a `FeatureLayer` composed. It is a convenience, not a fourth implementation.

---

## Draw order: two stacks, both ordered, neither indexed

A 2D map is a stack, so what covers what is the medium rather than an edge case. There are **two
stacking levels here and they are different things**, which the word "layer" hides by meaning both:

```
Renderer
  └─ Group                     VL.Skia layers — the whole map is ONE of them
       ├─ ToSkiaLayer(Map)
       │    └─ Map.Layers      Mapsui layers — a second stack, inside the map
       │         ├─ [0] tiles        bottom, drawn first
       │         └─ [n] data         top, drawn last
       └─ your own Skia drawing      above the map: legends, readouts, UI
```

**Neither level has a z-index.** `Mapsui.Layers.ILayer` has thirteen properties and none of them is
ordering; the string `ZIndex` occurs zero times in `VL.Skia.dll`. Order is position — the index in
`Map.Layers` inside, the spread or pin order in `Group` outside. Mapsui's layer *groups* are a v5
feature; 4.1.9 offers `Add`, `Insert(index, …)` and `Move(index, layer)` and nothing more.

**`Cons` is this chain's group node**, which is why there is no `Mapsui.Group`:

```
VL.Skia:  Group(layers…) ───────────────→ ILayer → Renderer
here:     Cons(layers…) → Spread<ILayer> → Map   → ToSkiaLayer → ILayer → Group → Renderer
```

`Group` exists to composite — it has `Debug` and `Enabled` pins and returns a *single* layer so
groups nest. On this chain the compositor is `Map` itself, and `Cons` supplies the pin group. A
Mapsui-flavoured `Group` would add nothing; folding the pin group into `Map` would cost the spread,
and a spread is what lets layers be generated, concatenated in bands, and sorted with `OrderBy`
when there are many of them.

**The conventional order, bottom to top:** raster → polygon → line → point → labels and
decoration. Build the spread in those bands and concatenate them; that is the v5 layer group done
by hand, and it makes the order legible instead of accidental.

**Two things order alone will not do**, both measured on 2026-08-16 (`NOTES.md`):

- **Labels do not float to the top.** A label belongs to a feature's style *inside* a layer, so an
  upper layer's fill covers a lower layer's labels — label ink went from 28 pixels to 0 with a
  polygon layer above it. The fix is the one Mapbox uses: a **label-only layer, same features,
  last in the spread**.
- **Order does not reduce anything.** Twenty layers all draw whatever the order. `VisibleRange`
  does — it gives a layer the zoom levels it belongs to, and outside them Mapsui skips it entirely
  (a hard cut, measured: 91204 pixels inside the range, 0 outside).

---

## The boundary that matters

**Geometry crosses package lines as NetTopologySuite, never as ours and never as Mapsui's.**

```
whatever computes geometry              VL.Mapsui                Mapsui
(VL.NetTopologySuite, VL.NetTopologySuite.GeoJSON)  ──►  adapter  ──►  GeometryFeature
      NTS Geometry / Feature            (FeatureLayer)           MemoryLayer
```

- There is no `VLPoint`, no `VLPolygon`, no `MapsuiPolygonWrapper`. NTS is the shared vocabulary.
- A **feature** is `NetTopologySuite.Features.Feature` — geometry plus an attributes table, and
  nothing about styles, layers or renderers. It already existed and is mature; inventing one here
  would have made this package the definition of the whole domain.
- **The adapter lives on the consuming side.** `FeatureLayerNode.ToMapsui` knows about both worlds
  because Mapsui is what it draws with. Nothing was added to NTS to make this work, and nothing
  ever should be.

Dependency direction, which is the same statement read downwards:

```
VL.Mapsui ──► VL.NetTopologySuite ──► NetTopologySuite     ✅ rendering above processing
VL.Mapsui ──► Mapsui              ──► NetTopologySuite     ✅
VL.NetTopologySuite ──► Mapsui                             ✗ must never happen
VL.NetTopologySuite.GeoJSON ──► Mapsui                     ✗ must never happen either
```

**VL.NetTopologySuite is the package that makes geometry**; this one draws it. The dependency is
declared in the nuspec so `HowTo Draw your own shapes` opens working rather than red — vvvv does not
fetch a missing document dependency by itself. That direction is allowed and the reverse never is:
nothing that computes geometry may learn about a renderer.

The siblings compose **through NTS**. The only arrows between them point at VL.NetTopologySuite —
this package's, and since 2026-10-18 VL.NetTopologySuite.GeoJSON's — and none between this package and the GeoJSON
one; VL.GIS composed the same way while it lived. A patch needing two packages cannot ship inside one whose dependencies do not guarantee the
other, so every such patch lives in VL.Overworld, the course, which declares the whole family and
compiles them all as a standing integration test.

**Coordinates crossing in are WGS84 longitude and latitude, x first** — what GeoJSON carries and
what VL.NetTopologySuite and VL.NetTopologySuite.GeoJSON produce. Mapsui draws in spherical mercator, so the adapter projects on the way in, on
a copy - unless `Map`'s optional `SRID` puts the map in another projected CRS; then only geometry in
that SRID is drawn. Which projection an engine happens to draw in is not a decision anyone wants to take.

**The CRS travels on the geometry, as its SRID, and the layers read it** (since 2026-11-15; the
family's rule, set by `SetSRID` in VL.NetTopologySuite and `Reproject` in VL.PROJ):

| SRID | what `Geometry` and `FeatureLayer` do |
|---|---|
| 0 (unset) or 4326 | longitude and latitude: projected, as always |
| 3857 | already the map's own system: copied as it is |
| anything else | **not drawn**, and `Error Message` names the code (`not drawn: EPSG:28992`); the help says to `Reproject` to 4326 |
| the map's own SRID, on a map whose `SRID` is not 3857 | drawn as it is; everything else on that map is not drawn |

Nothing is reprojected here. That takes PROJ, which is VL.PROJ's, one node upstream; this package
does not depend on it and will not, because a map engine has no business requiring a native
library. What is handed back out (`Pick`) is longitude and latitude, labelled 4326, on a Web Mercator map;
on a map in another SRID it is in that SRID.

No universal CRS object is invented here: an SRID is an integer, and Mapsui's own identifier is the
string `"EPSG:3857"`.

---

## What decides whether a node holds state

Three reasons, and the first is the expensive one:

1. **It holds a resource.** Connections, file handles, caches, layers, maps. A `public static`
   method is evaluated *every frame* — written that way, the map node opened 17,085 TCP
   connections in 13 minutes and took a home network down. `OpenStreetMap`, `TileCache`, `Map`,
   `FeatureLayer`, `ToSkiaLayer`, every widget.
2. **Its identity is compared downstream.** `VectorStyle` holds nothing, and is still a process
   node: a layer treats a new style object as a change and rebuilds, and Mapsui keys its
   rendered-geometry cache on the style object itself.
3. **It needs the previous frame.** `Drag`, `Click`, `ZoomIn`, `ZoomOut` — a gesture is a
   difference, and making every patch wire a `FrameDelay` for it would be noise.

Everything else is a plain operation: `ViewportInfo`, `LayerInfo`, `ScreenToWorld`, `DragBetween`.

**Every layer node reports how often it has rebuilt** — `Layers Built` (`Graticule`: `Lines Built`);
styles count theirs internally, for the tests. Those pins are not decoration: a number that climbs frame after frame is the
signature of the failure above, and it is the first thing to look at when a map misbehaves.

### A rebuild is not all-or-nothing

Holding state decides *when* a node rebuilds. It does not settle **what a rebuild is entitled to
throw away**, and that turned out to be a second, separate question.

Inside a tile layer node there are two objects with very different economics:

| | cost to remake | who frees it |
|---|---|---|
| `TileLayer` | cheap — `new TileLayer(existingSource)` is legal, and one source may back several layers | `Dispose`, which we call |
| `HttpTileSource` | owns an `HttpClient` and therefore a connection pool | **nobody.** It is not `IDisposable` and BruTile offers no release path |

So the layer nodes rebuild the layer and **keep the source**, keyed by URL. Before that, changing a
basemap leaked a pool per switch — the 17,000-connection incident again, running at one-per-user-
action instead of one-per-frame, which is precisely why it survived a demo.

The general form, worth asking of anything a rebuild constructs: **if a thousand of these exist, who
frees them?** "A finalizer, eventually" and "nobody" are the same answer, and both mean cache it.

Two consequences that are easy to get wrong, and did ship wrong before tests caught them:

- **Settings that live on the reused object must be re-applied every rebuild.** `PersistentCache`
  sits on the source, so a reused source arrives carrying the last one — an early return on "the
  cache is off" left the old `FileCache` attached, giving a pin that reported off while still
  writing.
- **The cache key must cover everything baked in at construction.** BruTile freezes the attribution
  into the source, so a key of URL alone would hand back a source carrying the previous provider's
  credit. Reuse must never change an object's identity behind the caller's back.

---

## Where each node lives

**vvvv never reads a file name.** A node's name and category come from code: `[ProcessNode(Name,
Category)]` on a class, or for a static method its own name under the category its static class
names with `[Name("...")]` (or skips with `[SkipCategory]`), below the `Mapsui` that
`[assembly: ImportAsIs(Namespace = "VL")]` derives from the namespace. So the name in the
NodeBrowser, the C# type and the file are three separate names, and only the convention below ties
the last two together.

**One top-level type per file, and the file is named after the type** — since 2026-10-17. Before
that, files were named after whatever they first held: `LayerNodes.cs` was the only layer node on
2026-08-13 and still held only `OpenStreetMap` when six other layer nodes had their own files, and
`MapNodes.cs` was the all-in-one map spike long after the map moved out of it. The rule is the one
C# tooling enforces and vvvv's own packages follow:

- StyleCop [SA1649](https://github.com/DotNetAnalyzers/StyleCopAnalyzers/blob/master/documentation/SA1649.md)
  (file name matches the first type) and [SA1402](https://github.com/DotNetAnalyzers/StyleCopAnalyzers/blob/master/documentation/SA1402.md)
  (one type per file; enums may sit beside the class they serve, as `SymbolShape`, `WidgetCorner`
  and `ScaleBarUnits` do here). Visual Studio ships *Move type to matching file* and *Sync type and
  filename* for the same reason ([Microsoft Learn](https://learn.microsoft.com/en-us/visualstudio/ide/reference/move-type-to-matching-file)).
- [VL.StandardLibs](https://github.com/vvvv/VL.StandardLibs): `VL.TPL.Dataflow` puts node
  `BufferBlock` in class `BufferBlockNode` in `BufferBlockNode.cs`; `VL.Video` puts `VideoPlayer` in
  `VideoPlayerFileNode.cs` — a class name longer than the node's is normal there too.
- The family: VL.NetTopologySuite groups static nodes in one static class per category
  (`[Name("Operation")] OperationNodes` in `OperationNodes.cs`). Ours do the same: `NavigateNodes`,
  `ProjectNodes`, `MapInfoNodes`, `VisibleRangeNodes`, `DebugNodes`.

**No folders.** VL.ImGui has them, but its namespaces follow its folders. Here the namespace *is*
the category, so a folder would either break .NET's namespace-matches-folder convention (IDE0130)
or move every node to a new category and break every help patch.

Class names were left as they were — no `.vl` names a class, but `tools\Compile-HelpPatches.ps1`
and the tests do — except `MapNodes`, which became `DebugNodes` to match its category.

| node | category | kind | class | file |
|---|---|---|---|---|
| MapWindow | Mapsui | **patched** process | a definition in `VL.Mapsui.vl` wrapping `Map`, `ToSkiaLayer` and Skia's `Renderer` | `VL.Mapsui.vl` |
| Map | Mapsui | process | `MapNode` | `MapNode.cs` |
| ViewportInfo, LayerInfo | Mapsui | static | `MapInfoNodes` | `MapInfoNodes.cs` |
| Pick | Mapsui | process | `PickNode` | `PickNode.cs` |
| OpenStreetMap | Mapsui.Layers | process | `OpenStreetMapLayerNode` | `OpenStreetMapLayerNode.cs` |
| XYZ | Mapsui.Layers | process | `XyzTileLayerNode` | `XyzTileLayerNode.cs` (its lifetime: `UrlTileLayer.cs`) |
| TMS | Mapsui.Layers | process | `TmsTileLayerNode` | `TmsTileLayerNode.cs` (the same `UrlTileLayer`, rows from the bottom) |
| WMS | Mapsui.Layers | process | `WmsLayerNode` | `WmsLayerNode.cs` (the same `UrlTileLayer`, a GetMap per tile) |
| ImageLayer | Mapsui.Layers | process | `ImageLayerNode` | `ImageLayerNode.cs` (a `RasterFeature` in a `MemoryLayer`) |
| MovingPoints | Mapsui.Layers | process | `MovingPointsNode` | `MovingPointsNode.cs` (our own, not Mapsui's `AnimatedPointLayer`; vvvv's frame clock) |
| Rasterize | Mapsui.Layers | process | `RasterizeNode` | `RasterizeNode.cs` (Mapsui's `RasterizingTileLayer` over any layer) |
| TileFolder | Mapsui.Layers | process | `TileFolderNode` | `TileFolderNode.cs` (BruTile's `FileCache`, the folder checked first) |
| TileCache | Mapsui.Layers | process | `TileCacheNode` | `TileCacheNode.cs` |
| Geometry | Mapsui.Layers | process | `GeometryLayerNode` | `GeometryLayerNode.cs` |
| FeatureLayer | Mapsui.Layers | process | `FeatureLayerNode` | `FeatureLayerNode.cs` |
| Graticule | Mapsui.Layers | process | `GraticuleNode` | `GraticuleNode.cs` |
| VisibleRange | Mapsui.Layers | static | `VisibleRangeNodes` | `VisibleRangeNodes.cs` |
| VectorStyle | Mapsui.Styles | process | `VectorStyleNode` | `VectorStyleNode.cs` |
| SymbolStyle | Mapsui.Styles | process | `SymbolStyleNode` | `SymbolStyleNode.cs` |
| SymbolStyle (Image) | Mapsui.Styles | process | `ImageSymbolStyleNode` | `ImageSymbolStyleNode.cs` |
| LabelStyle | Mapsui.Styles | process | `LabelStyleNode` | `LabelStyleNode.cs` |
| StyleByGeometry | Mapsui.Styles | process | `StyleByGeometryNode` | `StyleByGeometryNode.cs` |
| StyleByValue | Mapsui.Styles | process | `StyleByValueNode` | `StyleByValueNode.cs` |
| CenterOn | Mapsui.Navigate | process | `CenterOnNode` | `CenterOnNode.cs` (its glide: `ViewMove.cs`) |
| ZoomToLevel | Mapsui.Navigate | process | `ZoomToLevelNode` | `ZoomToLevelNode.cs` (its glide: `ViewMove.cs`) |
| FlyTo | Mapsui.Navigate | process | `FlyToNode` | `FlyToNode.cs` (van Wijk's path, as VL.Globe's FlyTo) |
| ZoomByWheel, DragBetween | Mapsui.Navigate | static | `NavigateNodes` | `NavigateNodes.cs` |
| Drag | Mapsui.Navigate | process | `DragNode` | `DragNode.cs` |
| ZoomIn | Mapsui.Navigate | process | `ZoomInNode` | `ZoomInNode.cs` |
| ZoomOut | Mapsui.Navigate | process | `ZoomOutNode` | `ZoomOutNode.cs` |
| ZoomToLayer | Mapsui.Navigate | process | `ZoomToLayerNode` | `ZoomToLayerNode.cs` |
| ZoomToLayers | Mapsui.Navigate | process | `ZoomToLayersNode` | `ZoomToLayersNode.cs` |
| ScreenToWorld, WorldToScreen | Mapsui.Project | static | `ProjectNodes` | `ProjectNodes.cs` |
| ScaleBar | Mapsui.Widgets | process | `ScaleBarWidgetNode` | `ScaleBarWidgetNode.cs` |
| ZoomButtons | Mapsui.Widgets | process | `ZoomButtonsWidgetNode` | `ZoomButtonsWidgetNode.cs` |
| Click | Mapsui.Widgets | process | `WidgetClickNode` | `WidgetClickNode.cs` |
| ToSkiaLayer | Mapsui.Skia | process | `ToSkiaLayerNode` | `ToSkiaLayerNode.cs` |
| DiagnosticsLayer | Mapsui.Debug | static | `DebugNodes` | `DebugNodes.cs` |

32 process nodes, 8 static ones, and `MapWindow`, patched in `VL.Mapsui.vl`: 41. The other files hold what the nodes hand out or use:
`TileDiskCache` (the cache value), `TileCache` (its helpers), `GeometryTheme` and `ValueTheme`
(the styles the two theme nodes build), `GraticuleLayer`, `Styles` and `Colors`, `WidgetSlot` and
`WidgetInput`, `MapsuiLayer` (what `ToSkiaLayer` hands the renderer), `DiagnosticsLayer`,
`PixelSpace`, `ZoomLadder`, `FeatureHelper`; `MapCrs` and `CrsTileLayer` (a map in another SRID),
`UrlTileLayer` (what XYZ, TMS and WMS share), `MapInteraction` (the built-in mouse), `ViewMove`,
`ViewLedger` and `ViewTrigger` (glides, flights and triggers on the frame clock), `Outcome`
(`Success` + `Error Message`), `OsmBasemap` and `Initializer` (OpenStreetMap under VL.NetTopologySuite's GeometryEditor).

---

## What this package does not own

| | belongs to |
|---|---|
| geometry processing — buffer, intersect | NTS, and VL.NetTopologySuite wrapping it |
| moving geometry between coordinate reference systems | **VL.PROJ** (`Reproject`, `CRS`). The layers here read the SRID and refuse what they cannot take; they never transform it |
| file formats — GeoJSON, GeoParquet, Shapefile | focused packages of their own |
| the UI host | **vvvv itself.** `Mapsui.UI.*` — the WPF, Avalonia, MAUI and Blazor MapControls — are not wrapped and will not be. `ToSkiaLayer` plus VL.Skia's `Renderer` is the whole of that bridge, and it is what "MapControl" means here |
| what the mouse means | **a default, then the patch** (2026-11-15). The map answers left drag, wheel and widget presses itself (`MapInteraction`, reached through the Skia layer's `Notify`); `Interactive` on `ToSkiaLayer` and `MapWindow` is the one switch (since 2026-12-12 a wired node no longer takes a gesture over by itself); with it off, `Drag` / `ZoomByWheel` / `ZoomIn` / `ZoomOut` / `Click` drive the map. Every interaction node still takes a position and a gate |

---

## Escape hatches

`Map`, `ILayer` and `IStyle` cross node boundaries as Mapsui's own types on purpose. A friendly
wrapper that hides the engine becomes a ceiling; anything Mapsui can do that no node here exposes
is still reachable by a patch that holds the `Map`.
