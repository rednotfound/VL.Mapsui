# VL.Mapsui — the guide

The long read: how the package thinks, what will bite you, what is verified and how, and how it is
built. The short one is the [README](../README.md).

[Mapsui](https://mapsui.com) — a real map engine — as nodes for [vvvv gamma](https://vvvv.org):
tile layers, your own geometry and features on top, styles, labels, picking, widgets, and a node
that draws the map into VL.Skia.

## ⚠️ Status: 0.0.5-alpha on nuget.org since 2026-11-18, an early preview

> **EARLY — not ready for real work yet.** Node names, pins and behaviour may change between
> prereleases without a migration path, so do not build a project you have to deliver on it yet.
> The MIT licence lets you use it for anything, commercial work included; it comes as is, with no
> warranty and no support promise.

`0.1.0-alpha` (on nuget.org since 2026-12-20) has everything [the roadmap](ROADMAP.md) set for 0.1, and is still a **prerelease**, like
every version before it. It requires vvvv gamma 8.0 and VL.NetTopologySuite `0.0.11-alpha`. How a release gets to nuget.org, and what
each check before and after that proves, is in [docs/RELEASE.md](RELEASE.md). It works — a map renders in vvvv
gamma 8.0, pans, zooms, draws geometry from any NetTopologySuite source and tells you which feature is
under the mouse — but the node surface can still change between versions, and Mapsui is far larger
than what is wrapped (51 of its 306 public types, measured 2026-12-05; see
[docs/MAPSUI-SURFACE.md](MAPSUI-SURFACE.md)).

| | |
|---|---|
| ✅ | 41 nodes: a map in one node with its window (`MapWindow`), tile layers (OpenStreetMap, XYZ, TMS, WMS, a folder of tiles), a disk cache, geometry and feature layers, moving points, a picture over a place (`ImageLayer`), rasterizing a heavy layer, a lat/lon graticule, six styles (picture markers among them), navigation with glides and flights, zoom and area limits, picking (the topmost feature or all under the point), pixel↔degree conversion, widgets; every layer has Opacity, Name and Enabled |
| ✅ | 29 help patches (an overview and 28 HowTos), every node opens one on F1 |
| ✅ | Three test suites (see *Testing* below): 650 C# tests with a test for every input pin; every help patch compiled and run in vvvv 8's own runtime; every help patch photographed in vvvv and compared with a reference picture |
| ⚠️ | Requires vvvv gamma 8.0 (.NET 10) from 0.1.0-alpha on; 0.0.5-alpha and older are for 7.x |
| ⚠️ | Mapsui 4.1.9, not 5.x: Mapsui 5 needs SkiaSharp 3 and vvvv 8.0 still ships 2.88 |
| 🧭 | What 0.1 set out to do and what it will not do: [ROADMAP.md](ROADMAP.md) |
| ❌ | Not wrapped yet: editing geometry on the map, WFS, rotation, most widgets. A map in another projected CRS takes geometry in that CRS only; reprojection is VL.PROJ's |

## Install and your first map

VL.Mapsui is listed at [vvvv.org/packs](https://vvvv.org/packs) and on
[nuget.org](https://www.nuget.org/packages/VL.Mapsui). Requires vvvv gamma **8.0** or newer
(0.1.0-alpha on; for vvvv 7.x stay on 0.0.5-alpha).

**1. Install.** With **Packman** (Ctrl+F3: Browse → the pack → Add, which installs and references
it in one step), or on the command line: Quad menu → **Manage Nugets → Commandline**, then

```
nuget install VL.Mapsui -pre
```

`-pre` is needed because every version so far is a prerelease. It brings
[VL.NetTopologySuite](https://github.com/rednotfound/VL.NetTopologySuite) along, which is what
*makes* the geometry this package draws. Packman has not yet been tried with this package, and its
announcement does not say whether prereleases are listed — if VL.Mapsui does not show up there,
use the command line above.

**2. See it work.** Press **F1** with nothing selected to open the Help Browser, go to **Learn**
and find VL.Mapsui. Start with `Explanation Overview of available nodes`, then open
`HowTo Open a map window` and switch **Enabled** on: OpenStreetMap tiles appear, with their credit
bottom right, and the mouse moves the map. Every node opens its own help patch with **F1**.

**3. Use it in your own patch.** Installing does not reference a package by itself. In your
document: **Document menu → Dependencies → NuGets**, right-click **VL.Mapsui** to reference it
(add **VL.NetTopologySuite** the same way if you want to make geometry, as most HowTos do). Then
double-click the canvas and type a node name — they are in the `Mapsui` categories below. The
smallest map is three nodes:

```
OpenStreetMap  →  Cons  →  MapWindow
```

Left drag pans and the wheel zooms, with nothing wired (since 0.0.4-alpha). `MapWindow` is `Map` →
`ToSkiaLayer` → `Renderer` in one node; take those three instead when the map shares its window
with something else (`HowTo Put UI over the map`) or when the patch drives it with the Navigate
nodes. `HowTo Draw your own shapes` puts your own geometry on top.

**If you ever installed VL.GIS 0.2.0-alpha**, delete `%LOCALAPPDATA%\vvvv\gamma\nugets\BruTile.6.0.0`
by hand. VL.GIS declared BruTile 6, Mapsui needs 5, the folder is shared by everything vvvv loads,
and uninstalling VL.GIS does not remove it. The symptom is a `TypeLoadException` naming
`BruTile.Attribution`.

## Not one map node

```
Mapsui              MapWindow  Map  ViewportInfo  LayerInfo  Pick
Mapsui.Layers       OpenStreetMap  XYZ  TMS  WMS  TileFolder  TileCache  Geometry  FeatureLayer
                    ImageLayer  MovingPoints  Rasterize  Graticule  VisibleRange
Mapsui.Styles       VectorStyle  SymbolStyle  SymbolStyle (Image)  LabelStyle  StyleByGeometry  StyleByValue
Mapsui.Navigate     CenterOn  ZoomToLevel  FlyTo  ZoomByWheel  DragBetween  Drag  ZoomIn  ZoomOut
                    ZoomToLayer  ZoomToLayers
Mapsui.Project      ScreenToWorld  WorldToScreen
Mapsui.Widgets      ScaleBar  ZoomButtons  Click
Mapsui.Skia         ToSkiaLayer
Mapsui.Debug        DiagnosticsLayer
```

A single all-in-one map node would have been less to wire, and it is deliberately not what this
is. **The mouse works out of the box since 0.0.4-alpha, and it is still yours to take:** switch
`Interactive` off (on `MapWindow` or `ToSkiaLayer`, the one switch for the built-in mouse) and drive the
map with `Drag`, `ZoomByWheel`, `ZoomIn`/`ZoomOut` and `Click` (`HowTo Drive the map with the mouse`). Read the mouse with VL.Skia's `MouseState`, or drive the map from an LFO, an OSC message, a keyboard
or a timeline instead. Composing that is the reason to reach for a patching environment.

`Explanation Overview of available nodes` is the front door; `HowTo Open a map window` is the
smallest complete map, `HowTo Show a map` the parts it is made of, and each HowTo after it is one topic. Beginners start from a help patch, not from a
fatter node.

**Geometry crosses the boundary as NetTopologySuite.** `Feature` is a geometry plus attributes,
VL.NetTopologySuite's own type, and a `FeatureLayer` draws a spread of them — so whatever produced
them (a file, a service, your own `ForEach` over a record) never has to know that Mapsui will draw
them. `HowTo Draw many features` builds two hundred from a record of your own.

## Manners

`Enabled` is **off** by default on every layer that fetches (`OpenStreetMap`, `XYZ`, `TMS`, `WMS`), as
vvvv's own fetching nodes are; layers that fetch nothing are on. The help patches ship with the toggle
wired and off, an arrow beside it, so browsing the help fetches nothing until you switch it on.

Tiles that were drawn are cached under `%LOCALAPPDATA%\VL.Mapsui\tiles` for 7 days — a session
over one city at zoom 12 measured 16 tiles, 736 KB; delete the folder to reset. That is what
[OpenStreetMap's tile policy](https://operations.osmfoundation.org/policies/tiles/) asks for when a
cache cannot read the server's caching headers. What it forbids is the opposite: fetching tiles
nobody is looking at, and offline use. Requests carry a User-Agent naming this package, as the
policy requires.

**The credit is on the map by itself.** The policy asks for "© OpenStreetMap contributors"
clearly on the map, not hidden behind a toggle, and Mapsui's renderer prints every layer's
attribution bottom right without being asked — there is no node to add and none that can hide it.
A tile layer carries its credit: `OpenStreetMap` has OSM's built in, and `XYZ` prints whatever its
`Attribution` pin says, so fill that pin in. Other services set their own terms — OpenTopoMap, used
in `HowTo Use any tile service`, is CC-BY-SA and asks for its own credit line.

`TileCache` is the one node that decides where tiles go. Hand its output to a layer's `Cache` pin,
or leave that pin unconnected for the default above. **Leave its `Folder` pin unconnected for the
default; never connect an empty Path IOBox** — VL resolves an empty Path against the document and
hands the node your patch's own folder.

`Layers Built` should reach 1 and stay. A number that climbs frame after frame means a layer is
rebuilt every frame, and every rebuild starts a fresh round of tile requests — which once exhausted
a machine's ephemeral ports and took a home network down. Close vvvv if you see it climb; the
diagnostics overlay's first line turns red for exactly that.

## The family

VL.Mapsui draws maps and nothing else. Its siblings compose with it through NetTopologySuite, a
library they share rather than a dependency on each other:

| package | what it does |
|---|---|
| [VL.NetTopologySuite](https://github.com/rednotfound/VL.NetTopologySuite) | geometry: points, lines, polygons, operations |
| [VL.NetTopologySuite.GeoJSON](https://github.com/rednotfound/VL.NetTopologySuite.GeoJSON) | reads and writes the format data arrives in |
| [VL.PROJ](https://github.com/rednotfound/VL.PROJ) | moves coordinates from one coordinate system to another |
| [VL.Overworld](https://github.com/rednotfound/VL.Overworld) | the course: no nodes, every patch that needs more than one package |

[VL.GIS](https://github.com/rednotfound/vvvv-gis) was the first attempt at all of this in one
package and is retired.

## Building

```powershell
dotnet test test\VL.Mapsui.Tests\VL.Mapsui.Tests.csproj   # 650 tests, ~14 s, no network
.\build.ps1                                                # build + stage dist\
.\tools\Test-Patches.ps1                                   # every help patch run one frame in vvvv 8's runtime, ~1 min
.\tools\Test-HelpPictures.ps1                              # every help patch photographed and compared, ~30 min
.\pack.ps1                                                 # + a .nupkg in dist\feed
.\tools\Test-VLPackage.ps1                                 # static package checks
.\tools\Test-VLPatch.ps1                                   # every help patch, and F1 for every node
.\tools\Compile-HelpPatches.ps1                            # vvvvc over every help patch, reads the C#
.\tools\Test-Install.ps1 -FromNuGetOrg                     # install like a user, compile the help from it
.\tools\Open-HelpPatch.ps1 "Show a map"                    # the only way to launch vvvv here
```

vvvv must be closed while building: a running one holds the staged assemblies open. Launch through
`Open-HelpPatch.ps1` (or double-click `Open-HelpPatch.cmd`), never by hand — it needs three package
repository folders, and a missing one fails with an error naming something else.

The tools expect the sibling repositories checked out beside this one, in one parent folder:
`..\vl-nettopologysuite` (Open-HelpPatch, Compile-HelpPatches and Test-Install; or pass `-NtsRepo`)
and `..\vvvv-dev` (Test-HelpPictures uses its `tools\Shoot-Patch.ps1`).

## Testing

Four layers, each catching what the one before cannot (2026-12-09; NOTES.md has the measurements):

| | what it proves | how |
|---|---|---|
| `dotnet test` | a node computes the right thing, builds once, and **every input pin is wired** | xunit, frame loops, no vvvv. `PinCoverageTests` reads every input pin from the assembly and fails for one without a case; `PinSensitivityTests` changes each from its default and requires the picture (Mapsui's renderer, offscreen), the view, an Error Message or an output to change |
| `Test-Patches.ps1` | every help patch **starts** in vvvv 8 without an error | VL.TestFramework (vvvv's own NUnit harness): its compiler, then one frame of its runtime. Three negative tests must fail with their own message |
| `Test-HelpPictures.ps1` | every help patch **draws** what it drew before | vvvv opened, map window and editor photographed, compared with reference pictures kept on this machine only (fail above 0.2 % of pixels) |
| a person in vvvv | the mouse, live tiles, how it feels | the help patches, with Enabled switched on |

Every check was negative-tested: something broken on purpose, and the check went red for it. A
change meant to show on screen updates its picture: `Test-HelpPictures.ps1 -Name <patch> -Update`,
then look at it. The pictures stay out of the repository (`.gitignore`): they are screenshots of one
machine, so a new machine makes its own with `-Update` first.

## Reading

- [NOTES.md](../NOTES.md) — what was measured, with dates
- [docs/RULES.md](RULES.md) — what earns a node, and when a node runs
- [docs/ARCHITECTURE.md](ARCHITECTURE.md) — the pipeline and the NetTopologySuite boundary
- [docs/MAPSUI-SURFACE.md](MAPSUI-SURFACE.md) — what Mapsui offers, what is wrapped, what will not be
- [docs/HELP-PATCH-STYLE.md](HELP-PATCH-STYLE.md) — the help style, measured across 60 community packs
- [docs/RELEASE.md](RELEASE.md) — the release checklist, what each step proves
- [docs/READING-GUIDE.zh.md](READING-GUIDE.zh.md) — 读懂指南（中文）: the project for a reader who knows some JavaScript and no C#
- [docs/NODE-READING.zh.html](NODE-READING.zh.html) — 节点逐行精读（中文）: seven nodes read line by line, the sequel to the guide above; open the file in a browser

## Licence

VL.Mapsui is MIT — see [LICENSE](../LICENSE). The package contains only its own assembly, help
patches and docs; everything else arrives as a NuGet dependency under its own licence:
[Mapsui](https://github.com/Mapsui/Mapsui) (MIT), [BruTile](https://github.com/BruTile/BruTile)
(Apache-2.0), [NetTopologySuite](https://github.com/NetTopologySuite/NetTopologySuite) and
NetTopologySuite.Features (BSD-3-Clause), SkiaSharp (MIT, supplied by vvvv).

Map data from OpenStreetMap is © OpenStreetMap contributors, available under the
[ODbL](https://www.openstreetmap.org/copyright). OpenTopoMap tiles are CC-BY-SA.
