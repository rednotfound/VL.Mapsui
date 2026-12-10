# CLAUDE.md

Guidance for Claude Code (claude.ai/code) working in this repository.

## Project overview

**VL.Mapsui** wraps [Mapsui](https://mapsui.com) — a real map engine — as nodes for
[vvvv gamma](https://vvvv.org). One package per wrapped library, so this one draws maps and does
nothing else.

**It is one of four repositories, and knowing which does what saves guessing:**

| | what it is |
|---|---|
| `vl-mapsui` (here) | draws maps: tiles, layers, styles, picking |
| `D:\2026_Projects\vl-nettopologysuite` | geometry — points, lines, polygons, operations |
| `D:\2026_Projects\vl-geojson` | `VL.NetTopologySuite.GeoJSON` (was `VL.GeoJSON` until 2026-10-18) — reads and writes the format data arrives in |
| `D:\2026_Projects\vl-overworld` | **the course.** No nodes; it declares the other three and holds every patch that needs more than one of them |

They compose through **NetTopologySuite**, a library they share rather than an agreement they made.
**Every dependency arrow points at VL.NetTopologySuite**: this package and VL.NetTopologySuite.GeoJSON each depend
on it, neither depends on the other, and VL.NetTopologySuite references nothing of ours. (Until
2026-10-18 this line said "none of them references another", which this package's own nuspec had
already made untrue.) The retired `VL.GIS` lives only on GitHub now
(`rednotfound/vvvv-gis`; the local clone is gone as of 2026-09-25). Its published `0.2.0-alpha`
still declares BruTile 6 and conflicts with this package — the README's Install section says what
a user has to delete by hand.

**THE GOAL: [docs/ROADMAP.md](docs/ROADMAP.md)** (2026-12-05, with the maintainer): what this package
is for and is not, and the items that make **0.1.0** - when they are done, 0.1.0 is released.

**`main` IS vvvv 8.0 since 2026-12-09** (`feature/vvvv8` fast-forwarded into it, pushed 2026-12-09 at the maintainer's word -
not published): net10.0, VL 2026.8.0; 0.0.6-alpha and later do not load in 7.x (0.0.5-alpha is the last for 7.x).
All four test layers pass on the official 8.0 (docs/GUIDE.md "Testing", docs/RELEASE.md "The gate from
0.0.6-alpha on"): 648 C# tests with every input pin covered, every help patch run a frame in 8.0's runtime
(`Test-Patches`), every help patch photographed and matching its picture (`Test-HelpPictures`), install-back.
Not yet checked: whether Normalize-HelpPatches is still needed under 8.0 (8.0 no longer rewrites pack versions).
**PHASE 4 (2026-12-10, merged into `main` as PR #8 and pushed, not published):** every node's `Status` output is
`Success` + `Error Message` (empty on success, one short fact, no advice; off and nothing connected
are no failure) - nodes, tests (650), `MapWindow` and the help done; the help pictures not retaken
yet - the maintainer opens every help patch first (next session: one by one). PLAN-NODES "Phase 4". The help walk (2026-12-10) reached 13 of 30 in Help.xml's order - resume at 14,
`Draw many features` (PLAN-NODES "The maintainer's walk"); #9 is still to be redone as one square written in three CRSs. **WHERE TO RESUME (2026-12-09):** every 0.1.0 feature item is built (ROADMAP: 52 of 64 samples, 81%);
phase 2 (2.12-2.16) and phase 3's small version are merged into `main` and pushed, not published.
Left: the maintainer's review (PLAN-NODES "For the maintainer's review") and their own testing, then
the release. vvvv staying behind after a patch was a save dialog waiting (the maintainer; killing
OUR pid is fine - NOTES 2026-12-09); the label clearance is settled; Overworld's migration waits. **Phase 3, the small version (the maintainer chose it,
2026-12-06: "跨仓库今后再处理")**: `Map`/`MapWindow` optional `SRID` (3857); a map in another projected CRS
takes geometry in that SRID only (layer nodes keep an EMPTY layer instead of none, so they stay on the
map to hear its SRID - `MapCrs.cs`), frames its layers, Web Mercator tile layers refuse by FetchInfo.CRS
(`CrsTileLayer.cs`), WMS asks for the map's SRS, the scale bar drops Mercator's cos(latitude); degrees
in another CRS need a transform service from VL.PROJ - not built, a cross-repository job for later.
Help `HowTo Draw the map in another CRS`, seen in vvvv. **Phase 2 was on ONE branch, `feature/phase2`, merged 2026-12-06** (the maintainer, 2026-12-06:
one branch to propose; 2.15 onwards go there too). **2.16 on it**: a node `TileFolder` (tiles from
a folder, {z}/{x}/{y}; the folder checked first - BruTile creates a missing one; TMS for gdal2tiles),
help `HowTo Show tiles from a folder` with a JPG sample cut by `tools\Cut-Tiles.ps1`, NOT yet seen in
vvvv. **2.15 on it**: a node `Rasterize` (any layer
drawn once into tiles by Mapsui's `RasterizingTileLayer`, a rasterizer handed in; 160 ms -> 0.5 ms a
frame for 20,000 polygons, `RasterizingFacts`), help `HowTo Draw a heavy layer smoothly`, NOT yet seen
in vvvv (the sibling's vl-zeroset vvvv). 2.14 on it: `CenterOn` and `ZoomToLevel` take `Duration` (seconds, 0 =
jump, the default) and optional `Transition`/`Mode` (Sine InOut), our own animation on the frame clock
(`ViewMove.cs`; Mapsui's runs here but on the system clock and eases the resolution linearly -
`ViewAnimationFacts`); a new node `FlyTo` (van Wijk's path, as VL.Globe's); help `HowTo Glide the view`;
seen in vvvv, a drag stopping a glide and a flight. **The maintainer reviews phase 2
at the end ("我最后统一看"): the list of what to show them is PLAN-NODES "For the maintainer's review".**
**2.12, on the same branch**:
a new node `MovingPoints`, our own and NOT Mapsui's `AnimatedPointLayer` (`AnimatedPointFacts` measured
six defects; the maintainer chose ours) - matched by a `Key` attribute, over `Duration` SECONDS of vvvv's
frame clock (seconds for 2.14 too, the maintainer 2026-12-06), linear by default with optional `Transition`
and `Mode` pins of vvvv's own tweener enums (src now references VL.CoreLib, runtime excluded), help
`HowTo Move points smoothly`, seen in vvvv. **2.10 is done, merged into `main` and pushed**:
`Map`'s and `MapWindow`'s optional `Min Zoom Level`, `Max Zoom Level`, `Max Bounds` and a `Status` output; rotation
dropped by the maintainer ("毕竟是纯粹的2d地图"). 2.5 TMS, 2.6 WMS, 2.8 ImageLayer and 2.9 (`Pick`'s
`Features` and `Layers`) are merged into `main` and pushed, not published - the status table says what is done. **2.7 Shapefile
is out of this package** (the maintainer, 2026-12-05: reading data files - Shapefile, GeoTIFF - is
a reader package's job, not a map engine's; MAPSUI-SURFACE "Will not be wrapped"). **The plan after
2.10, settled with the maintainer the same day:** 2.12 moving points, 2.14 view animation, 2.15
rasterizing, 2.16 `TileFolder`, 2.17 highlight + info box in `HowTo Pick what you clicked` (DROPPED
2026-12-06 with the maintainer: too roundabout with the nodes there are; a `StyleByKey` node if ever asked), then
phase 3, a map in another CRS with VL.PROJ; 2.11 and 2.13 dropped; feature coverage against
Mapsui's samples 52 of 64 now (with 2.12 to 2.16 and phase 3's small version) (MAPSUI-SURFACE, top). Each item has gone: Mapsui fact test (render it) -> node with
frame-loop tests -> help patch -> compile -> one look in vvvv -> NOTES entry -> commit. Still open,
not forgotten: a label's clearance above an
image marker uses the 32 px default; VL.Overworld's patches are not migrated to the new pins. The
maintainer reviews the whole of phase 2 at the end.

**2026-12-05: the nodes reshaped, merged into `main`, not yet published (was branch `feature/node-shape`).** The review
against the `vvvv-node-design` skill, its plan and its status are in
[docs/PLAN-NODES.md](docs/PLAN-NODES.md); phase 1 (fix what exists) is done, phase 2 (new features)
is next. In short: every layer node has `Opacity`, `Name` and `Enabled` last, plus a `Status`
output (`Graticule` and `Geometry` had no `Enabled`); `OpenStreetMap` and `XYZ` are **off by
default** again (rule 2) and their `Cache Status` output is `Status`; pointer nodes take one
`Position` (Vector2) instead of `X`, `Y`; `CenterOn` and `ZoomToLevel` are process nodes acting on
a `Trigger`, held until the map's first view (`ViewTrigger.cs`); `MapWindow` has `Title` and
`Enabled`. `NodeShapeTests` holds all of it. **These break links in saved patches** (renamed or
retyped pins, static to process): the help was migrated by script, VL.Overworld's patches are not
yet. 303 tests; 335 with phase 2's first items (`StyleByValue`'s `Colors`, `VectorStyle`'s `Line Dash`/`Cap`/`Join`, the new
`SymbolStyle (Image)` and its patch `HowTo Mark places with a picture`, `LabelStyle`'s halo/background/offset - 34 nodes,
23 help patches); 363 with `TMS` and `WMS` (36 nodes, 25 help patches; XYZ, TMS and WMS share `UrlTileLayer.cs`);
373 with `ImageLayer` (37 nodes, 26 help patches); 379 with `Pick`'s `Features`/`Layers` (27 help
patches); 404 with `Map`'s limits (28 help patches); 422 with `MovingPoints` (38 nodes, 29 help patches); 441 with view animation and `FlyTo` (39 nodes, 30 help patches); 455 with `Rasterize` (40 nodes, 31 help patches); 467 with `TileFolder` (41 nodes, 32 help patches);
490 with `Map`'s `SRID` (33 help patches; 30 since 2026-12-09, when three overlapping pairs were merged - Glide into Set the view, Pick everything into Pick what you clicked, TMS into Use any tile service). **`tools\Find-Vvvv.ps1` requires 8.x since 2026-12-09** (branch `feature/vvvv8`): the package targets
.NET 10 / VL 2026.8.0 and the family stopped releasing for 7.x (the maintainer). It prefers a release
folder over a preview build of the same version; 8.0 ships no NuGet.exe, so `-NuGet` borrows 7.4's.

**2026-11-18: `0.0.5-alpha` is on nuget.org; working version `0.0.6-alpha`** (nuspec + UserAgent).
No node changed: this package offers OpenStreetMap tiles to VL.NetTopologySuite's GeometryEditor
window (`Initializer.cs`, `OsmBasemap.cs`), and requires VL.NetTopologySuite 0.0.10-alpha for it.
290 tests.

**2026-11-15, the same evening: `0.0.4-alpha` is on nuget.org too; the working version after it was `0.0.5-alpha`**
(nuspec + UserAgent). Installed back with `Test-Install -Published -Version 0.0.4-alpha`: both
packages signed, 22 of 22 compile.

**2026-11-15: `0.0.3-alpha` is on nuget.org** (the working version after it was `0.0.4-alpha`).
**Everything below dated 2026-11-15 - SRID, the mouse, `Enabled` on, `MapWindow`, the help's new
host - is 0.0.4-alpha**: it was built on a branch cut before 0.0.3-alpha was released from a
worktree, called itself 0.0.3-alpha until the merge found the tag, and was renumbered then.
**`git fetch` and compare `main` with `origin/main` before preparing a release.**
It skips empty geometries in both layer nodes: since VL.NetTopologySuite 0.0.8-alpha a missing
input gives an empty geometry, and Mapsui 4.1.9 reads its extent as (-1, -1)-(0, 0), which
stretched a layer to the mercator origin. Built and packed in a git worktree beside this folder,
because this one held another session's uncommitted work. The README is the short vvvv-library
one; the old README is docs/GUIDE.md.

**2026-11-08: `0.0.2-alpha` is on nuget.org** (browser upload; installed back with `Test-Install
-Published -Version 0.0.2-alpha`, both packages signed, 19 of 19 compile); **working version
`0.0.3-alpha`** (nuspec + UserAgent). No node changed in it; the help follows
VL.NetTopologySuite 0.0.6-alpha's rename of `Read WKT` / `Write WKT` to `FromWKT` / `ToWKT` (19 node
references in 10 patches, and their notes), every patch pins that version, and the nuspec requires
it. The family moved together that evening: VL.NetTopologySuite 0.0.6-alpha, then
VL.NetTopologySuite.GeoJSON 0.0.2-alpha (`FromGeoJSON` / `ToGeoJSON`), then this, then VL.Overworld.
NOTES.md keeps the old name where it records what was measured then.

**Current state (2026-09-26): `0.0.1-alpha` is on nuget.org — a prerelease, an early preview, not a
stable version. The working version is `0.0.2-alpha`.** A map renders in vvvv 7.4, pans, zooms and takes geometry from
any NTS source. **33 nodes (32 in C#, `MapWindow` patched), 284 tests.** VL.NetTopologySuite, which this package depends on, went up the
same day, first. See "Releasing"
below and [docs/RELEASE.md](docs/RELEASE.md). **The help is the second test suite: 22 patches (19 until 2026-11-15) in the
community's measured style, every one of the 33 nodes opens one on F1** (`tools\Test-VLPatch.ps1`
audits the flags), all 19 compile with every process node constructed in `Create`
(`tools\Compile-HelpPatches.ps1` reads the generated C#), and every one was hand-arranged by the
user in the GUI, then opened in vvvv and photographed (last full pass 2026-09-25). The plan, the decisions and what the patches found are in
[docs/HELP-PATCH-PLAN.md](docs/HELP-PATCH-PLAN.md); the style and the survey of 60 community help
folders in [docs/HELP-PATCH-STYLE.md](docs/HELP-PATCH-STYLE.md). **Read both before touching
`help\`**, and `git status` first: the user hand-edits patches in the GUI between sessions.

**`dist\VL.Mapsui\help` is a junction to `help\VL.Mapsui`, not a copy** (2026-09-25). vvvv opens
the dist path for F1 and the Help Browser; while it was a copy, a layout arranged after F1 was saved
where the next build deleted it. If `build.ps1` ever refuses with "edited in dist\", copy the named
files back into `help\` before anything else. NOTES.md, 2026-09-25.

**Another Claude session works on `vl-nettopologysuite` on this machine at the same time.** Never
`Stop-Process vvvv`: `tools\Open-HelpPatch.ps1` writes its pid to `%TEMP%\vl-mapsui-vvvv.pid`, and
that pid is the only one this repository may close. If a vvvv you did not start is running, report
it and wait; one of theirs was killed here on 2026-09-24.

Node count is the honest measure of how far this is from finished: **Mapsui exposes 306 public
types and `src\` uses 51 of them (17%; 22% of the 222 that could ever be wrapped), measured
2026-12-05**. See [docs/MAPSUI-SURFACE.md](docs/MAPSUI-SURFACE.md) for what is
wrapped, what is not, and what will not be.

**The stray-tile bug is fixed, and its cause is worth carrying: an empty Path IOBox is not empty.**
`Value=""` in a `.vl` means *relative to this document*, and the empty relative path is the
document's own folder — so the layer was handed a perfectly good folder and wrote 444 tiles next to
two repositories while every guard reported success. Only an **unconnected** pin produces the `null`
that can mean "the default". The cache is a value now (`TileCache` produces it, `OpenStreetMap`
consumes it) and no patch here contains a Path IOBox. See NOTES.md, 2026-08-14, and rule 8 below.

**The map is an engine out of the box (2026-11-15, the maintainer's decision; 284 tests, seen in vvvv
with the real mouse - NOTES.md):** a map drawn by `ToSkiaLayer` answers the mouse - left drag pans,
the wheel zooms, a left press clicks a widget. There is no default basemap (built and withdrawn the
same day): OpenStreetMap is a layer the patch adds, and basemap and data are not separated. `ToSkiaLayer`'s `Interactive` pin switches
that off; wiring a `Drag`, `DragBetween`, `ZoomByWheel` or `Click` node takes that one gesture over
automatically, so no existing patch pans twice. The code and the reasoning are in
`src\VL.Mapsui\MapInteraction.cs`; it goes through the same Navigator calls as the Navigate nodes and
rebuilds nothing (rule 4 is untouched).

**Three ways to put a map on screen, since 2026-11-15** (Stride's shape: `SceneWindow`, then the
parts): **`MapWindow`** - one node, a window, the mouse; **`Map` → `ToSkiaLayer` → any `Renderer`** -
the same thing as a Skia layer, for a patch that draws other things in that window (ImGui, Skia, a
`Group`) or renders off screen; and the **Navigate nodes** to drive it from the patch. `MapWindow` is
this package's first PATCHED node: a process definition inside `VL.Mapsui.vl` wrapping `Map`,
`ToSkiaLayer` and Skia's `Renderer`, copied from how VL.Skia's own `Renderer` and VL.Stride's
`SceneWindow` are built. It has **no Overlay pin, on purpose** (the maintainer's call, 2026-11-15):
whoever needs UI over the map uses the layer form and Skia's `Group`; a pin can be added later
without breaking a patch, never removed. `Compile-HelpPatches` recognises it by
`MapWindow_P.Create(`. `HowTo Open a map window` is its F1 page and the first lesson; `HowTo Show a
map` is now "the parts".

**UI over the map needs one wire, and the first version of this claimed otherwise (measured in vvvv,
2026-11-15).** An ImGui slider drawn over the map in a `Group`: dragging it moved the slider AND
panned the map. In VL.Skia a layer keeps an event by returning true from `Notify` (`Group` asks the
upper input first and stops there); `Handled` is written by the Renderer only after the dispatch,
and VL.ImGui's layer never returns true. So the map cannot know, and vvvv's own idiom is the cure:
**`IsAnyItemHovered [ImGui.Queries]` → `NOT` → `ToSkiaLayer.Interactive`**. Seen with that wiring:
the slider moves, the map stays, open map still pans. `HowTo Put UI over the map` teaches it (seen
in vvvv: slider 0.000 → 0.509 with the grid still; a drag on open map moves the grid 200 px).

**The help's host is `MapWindow` since 2026-11-15.** Nine patches whose host was the bare `Map` →
`ToSkiaLayer` → `Renderer` chain were converted in place (the `Map` node became `MapWindow`, the two
others and their links went; the window keeps its bounds). **Which form a patch uses now says
something:** `MapWindow` where the map is only the stage (layers, styles, cache, CRS); the chain
where Navigate nodes sit in it (`Set the view`, `Frame your data`, `Draw a graticule`, `Show a layer
only at some zooms`) or where the patch needs the window's mouse through `Console` (`Pick`,
`Convert screen and world`, `Add widgets`, `Drive the map with the mouse`) or draws over the map
(`Put UI over the map`). `HowTo Draw many features` still wires `Drag` and `ZoomByWheel` only to
move around - redundant now, left alone because it is the maintainer's own patch. The Overview
lists `MapWindow` first under "the map itself".

**The layers read a geometry's SRID (2026-11-15, not yet published):** 0 and 4326
are projected, 3857 is drawn as it is, anything else is left off the layer and `Status` names the
code. Reprojection is VL.PROJ's (`D:\2026_Projects\vl-proj`, on nuget.org since 2026-11-14) and
this package does not depend on it. `Geometry` gained a `Status` output, wired in `HowTo Draw a
geometry`; the new `HowTo Draw geometry in another CRS` shows all three cases with `SetSRID`, which
is why the nuspec and every patch now ask for **VL.NetTopologySuite 0.0.8-alpha**. Both patches were
opened and photographed in vvvv that day; the maintainer has not arranged the new one yet.

Measurements and their dates live in [NOTES.md](NOTES.md). Claims without a measurement behind
them do not belong there or here.

## The rules that matter most here

Both of the expensive mistakes in this repository were about **when a node runs**, not about
what it computes. Read [`docs/RULES.md`](docs/RULES.md) before
writing any node; the four questions at the top of it would have prevented both.

1. **A `public static` method is evaluated every frame.** Opening a `.vl` *is* running it.
   Anything holding a connection, file handle, cache or thread must be a `[ProcessNode]` class.
   Written as a static method, the map node opened 17,000 TCP connections in 13 minutes,
   exhausted the machine's 16,384 ephemeral ports and **took down the author's home network** —
   and the same bug is why nothing was ever drawn, since tiles arrived for maps already
   discarded.
2. **`Enabled` is OFF by default on `OpenStreetMap` and `XYZ`** - again since 2026-12-05, the
   maintainer's rule for the whole family (2026-11-28: anything that fetches is off, renderers are
   on, as UdpClient, VideoPlayer or SerialPort are in vvvv's own packs). It was on from 2026-11-15
   to 12-05. Off is not a failure: `Success` true, `Error Message` empty (phase 4). What protects OSM once it is on must
   stay: one tile source per node (rule 4), only drawn tiles requested, a week's disk cache, a
   User-Agent naming this package - OpenStreetMap runs on donated hardware and its policy forbids
   bulk downloading. **Help patches ship with the toggle wired and off** (`Normalize-HelpPatches`
   forces it). There is no default basemap: OSM is a layer the patch adds.
3. **Never leave vvvv running unattended, and never start it in the background.** Launch, read
   the value, close. Leaks accumulate across sessions — this one grew over several. **Launch only
   through `tools\Open-HelpPatch.ps1`** — there are three package repository folders, and every
   one omitted produces an error naming something else entirely. Two launches were lost to that in
   one afternoon.
4. **Only a change to what the tile source *is* may rebuild the map.** Where it looks goes
   through `Navigator.CenterOn` / `ZoomToLevel`, because dragging changes the centre on every
   frame and a rebuild-on-move design becomes a per-frame rebuild the moment interaction exists.
   **And when that rebuild does happen, it must not rebuild the tile source.** `HttpTileSource`
   owns an `HttpClient`, is not `IDisposable`, and is released by nothing, so one per rebuild is
   one leaked connection pool per rebuild — rule 1's incident at a slower clock. Both layer nodes
   cache their sources; `new TileLayer(existingSource)` is legal and cheap. Ask of anything a
   rebuild creates: **if a thousand of these exist, who frees them?** See `docs/RULES.md` rule 12
   and NOTES.md, 2026-08-17.
5. **The overlay's first line is the smoke alarm.** It turns red on a rebuild across **two
   consecutive frames**, which nothing done by hand can produce. A raw count is not the alarm —
   toggling `Enabled` rebuilds, quite correctly, and an earlier version cried wolf for it. If
   the line goes red, close vvvv immediately.
6. **A machine-dependent default is a node, not a pin's initial value**, and a path pin is
   `VL.Lib.IO.Path` rather than `string`. Both are settled facts, not preferences: a C# default
   parameter value must be a compile-time constant (`CS1736`), so a folder built from
   `Environment.GetFolderPath` cannot be one — and hardcoding a literal would ship this machine's
   path inside the node, which is what `VL.Audio.vl`'s `Filename` pin does (`C:\temp\foo.wav`).
   vvvv's own answer is `SystemFolder [IO]`, a node that *yields* the path; `Mapsui.Layers.TileCache`
   copies it. Type the pin `VLPath?` with `= null` (`null` is a constant). Details in `NOTES.md`,
   2026-08-13.
7. **Adding a pin is not finished until an IOBox reaches it.** A pin with no pad connected is
   unreachable in the patch, and `vvvvc` compiles it without complaint as a literal
   (`string Cache_Folder_11 = @"";`). A compile proving the pin exists proves nothing about
   whether anyone can set it — that cost a whole test round here.
8. **An empty Path IOBox is not empty, and "off" is not `null`.** `Value=""` in a `.vl` means the
   path *relative to the document*, so VL hands the node the patch's own folder, absolute — which is
   how 444 tiles were written next to two repositories with `IsPathRooted`, `CreateDirectory` and
   the status pin all reporting success. Only an **unconnected** pin gives the `null` that can mean
   "the default", so never wire an empty Path IOBox in a shipped patch and never write "leave it
   empty" on a pin. The same ambiguity repeats one level up wherever `null` would have to mean three
   things at once — unconnected, switched off, and failed — so a thing that can be off needs a value
   saying so (`TileDiskCache.IsOn`), not an absence. Details in `NOTES.md`, 2026-08-14. **It
   recurred on 2026-09-25**: a Path box wired to `TileCache.Folder` in the GUI wrote 25 tiles into
   `help\VL.Mapsui` itself, though it was null by the time it was saved. `Test-VLPatch` now fails
   any Path IOBox feeding a `Folder` pin.

## Node design rules inherited from VL.GIS

[`docs/RULES.md`](docs/RULES.md) — what earns a node, how many
pins one may have, what may be bundled and what must never be. Read it before adding a node, and
especially before "this is confusing, let me make one node that does it all": that instinct
produced the all-in-one map node this package was rebuilt to undo. Measured summary: 94% of the
ecosystem's nodes take three inputs or fewer, and the libraries people learn from carry more help
patches than nodes.

`ZoomByWheel` (5 inputs) is this package's entry on that document's to-do list.

**Where a patch lives: one package → this repo's `help\`; two or more → `VL.Overworld`.**
Everything under `help\` is packed, so a patch needing a package this one does not depend on opens
red for anyone who installed VL.Mapsui alone — and the cure is not to add the dependency, because a
map engine has no business requiring a GeoJSON reader. `D:\2026_Projects\vl-overworld` is the
course that owns those, declares the whole family in its nuspec, and compiles them all as a
standing integration test. `Test-VLPackage.ps1` here refuses a help patch that names a foreign
`VL.*` package, and refuses an `examples\` folder coming back.

## Packaging rules inherited from VL.GIS

These apply the moment a `.nuspec` appears here. All of them are silent when broken —
see [`docs/RULES.md`](docs/RULES.md).

- Every forwarded assembly needs `[assembly: ImportAsIs(Namespace = "VL")]`; without it nodes
  are invisible with no warning anywhere. Already in `src/VL.Mapsui/AssemblyInfo.cs`.
- A `.vl` is **UTF-8 with BOM**, and every `Id` is exactly 22 characters, first `[A-V]`, rest
  `[0-9A-Za-z]`, unique in the document. `tools\New-VLId.ps1` generates them.
- **The checked-in `.vl` is the source of truth; the generators under `tools\legacy\` are
  retired.** This reverses the earlier rule "regenerate, never edit in place", which was written
  when patching in place produced thirteen duplicated nodes and six colliding IDs. Regenerating
  turned out to be the more destructive of the two once a patch was in use: it discarded a layout
  arranged by hand in the GUI. So editing in place is now the only route, and the mitigation moved
  from *avoid it* to **validate every edit**: anchor each insertion on a match that occurs exactly
  once (fail loudly otherwise), then check ID legality and uniqueness, dangling link endpoints, the
  BOM, an XML parse, `tools\Test-VLPackage.ps1`, and a `vvvvc` compile of each patch.
- `VL.Core` and `VL.Core.Skia` are referenced with `ExcludeAssets="runtime"` — they ship inside
  vvvv and our copies must never be distributed. **SkiaSharp is deliberately not pinned**:
  Mapsui.Rendering.Skia wants ≥ 2.88.9 and vvvv has 2.88.8, so pinning vvvv's version fails
  restore with NU1605. It works because the whole 2.88.x line carries assembly version
  `2.88.0.0`; the same is true of HarfBuzzSharp (`1.0.0.0` on both sides despite file versions
  7.3.0.1 vs 7.3.0.3). **Compare assembly versions, never file versions.**

## The tile cache

`%LOCALAPPDATA%\VL.Mapsui\tiles`, as `{zoom}/{x}/{y}.png`, expiring after 7 days. Delete the folder
to reset.

**One node owns it.** `Mapsui.Layers.TileCache` produces a `TileDiskCache` and `OpenStreetMap`
consumes it on a `Cache` pin; the layer node has no folder pin at all. Leave `Cache` unconnected for
the default, and leave `TileCache`'s `Folder` unconnected for the same — **unconnected is the only
thing that means "the default"**, which is why there used to be two places to set the folder and no
guarantee they agreed. `TileCache` reads the disk and never the network, so it still answers "where
do tiles go, and how much is there?" with the layer switched off.

The cache is part of the layer's **rebuild identity** (it is attached at construction) and is
compared by reference, since one node hands out one instance; the folder inside it is compared
case-insensitively and trimmed, because Windows paths differing only in case are the same folder and
refetching every tile for that would be absurd. Three failures are deliberately *not* silent: an
unusable folder, a **relative** one, and a cache that is simply switched off are each reported
rather than replaced by the default. They are also three distinct **values** rather than `null`,
because a consumer must be able to tell "nobody said anything" from "somebody said no".

**Only tiles that were drawn are stored**, which is what OSM's policy requires; the thing it
forbids is pre-emptive fetching of tiles nobody is looking at. Measured: a session over Tokyo at
zoom 12 produced **16 tiles, 736 KB**. The overlay prints the live figure so it is never taken
on trust, and the directory walk behind it is throttled to once every two seconds because doing
it per frame is the same mistake in different clothes.

## VL.GIS can now be loaded at the same time — fixed 2026-08-14

It could not before, and worse: installing VL.GIS *broke* this package. `Mapsui.Tiling` pins
BruTile to `[5.0.6, 6.0.0)` while VL.GIS used BruTile 6, and `BruTile.Attribution` changed layout
between them, so mixing threw `TypeLoadException`.

**The conflict was machine-wide.** `%LOCALAPPDATA%\vvvv\gamma\nugets\` is a flat folder with one
version of each library, shared by everything vvvv loads, and it wins over a copy sitting next to
our own assembly. **Uninstalling does not remove a package's dependencies**, nor does reinstalling
vvvv, since that folder lives in the user profile — VL.GIS's BruTile 6 outlived VL.GIS by five
months. The published `VL.GIS 0.2.0-alpha` still carries it, so anyone who installed that version
must delete `%LOCALAPPDATA%\vvvv\gamma\nugets\BruTile.6.0.0` by hand; upgrading will not.

**VL.GIS dropped BruTile entirely** (its commit `15d40f5`), which was the whole conflict. Compared
by assembly version rather than file version, every other shared library resolves to one identity:
NetTopologySuite 2.5 and 2.6 are both `2.0.0.0`, and SkiaSharp 2.88.8 and 2.88.9 are both
`2.88.0.0`. Verified in one vvvv with both packages loaded — no exception, both node sets present,
map renders, which also clears the risk that Mapsui 4.1.9 (compiled against NTS 2.5) would object
to VL.GIS's 2.6.

The two packages compose through **NetTopologySuite**, not through each other: VL.GIS computes
geometry and `Mapsui.Layers.Geometry` draws it. Neither references the other. The patch that proved
it lived in `vvvv-gis\examples\`, outside either package's `help\`, because a patch needing two
packages cannot ship inside one whose dependencies do not guarantee the other — the same rule that
now sends every cross-package patch to VL.Overworld.

## Repository layout

```
vl-mapsui/
├── NOTES.md                      # measurement log, with dates
├── docs/RULES.md                 # ⭐ the rules carried over from VL.GIS - read before any node
├── docs/ARCHITECTURE.md          # the pipeline, the NTS boundary, why a node holds state
├── docs/ROADMAP.md               # ⭐ the goal, and what 0.1.0 needs (2026-12-05)
├── docs/MAPSUI-SURFACE.md        # what Mapsui offers, what we wrap, what we will not; coverage measured
├── docs/VL-PATCH-XML.md          # ⭐ hand-authoring a .vl - read before editing one
├── docs/HELP-PATCH-STYLE.md      # ⭐ the community's help style, measured, + how 60 packs organize help
├── docs/HELP-PATCH-PLAN.md       # the 2026-09-24 help campaign: decisions, gate, what the patches found
├── docs/RELEASE.md               # the release checklist: what each step proves, where it stands
├── docs/READING-GUIDE.zh.md      # the maintainer's guide in Chinese, C# explained through JS; keep file names in it current
├── docs/NODE-READING.zh.html     # its sequel: seven nodes read line by line; quotes source WITH LINE NUMBERS as of 6e5f8b2 (FeatureLayer/Geometry moved on 2026-11-15)
├── LICENSE, .gitattributes       # MIT; .vl and Help.xml bytes pinned (-text)
├── VL.Mapsui.vl / .nuspec        # the package. .vl is hand-edited but never regenerated; it DEFINES MapWindow (a patch)
├── src/VL.Mapsui/                # 40 nodes (32 process, 8 static; MapWindow is patched), one top-level type per file, FILE NAME = TYPE NAME (2026-10-17)
│   │                             # node -> class -> file table: docs/ARCHITECTURE.md "Where each node lives"
│   ├── MapNode.cs, MapInfoNodes.cs     # [ProcessNode] Map (+ its optional limits); static ViewportInfo, LayerInfo
│   ├── MapInteraction.cs               # the built-in mouse: left drag, wheel, widget press; steps aside for wired nodes
│   ├── PickNode.cs, ProjectNodes.cs    # [ProcessNode] Pick; static ScreenToWorld, WorldToScreen - data handed BACK
│   ├── OpenStreetMapLayerNode.cs       # [ProcessNode] OpenStreetMap - tile layer, cache, UserAgent
│   ├── XyzTileLayerNode.cs             # [ProcessNode] XYZ - any slippy-map URL template
│   ├── TmsTileLayerNode.cs, UrlTileLayer.cs # [ProcessNode] TMS - rows from the bottom; the tile layer XYZ, TMS and WMS share
│   ├── WmsLayerNode.cs                 # [ProcessNode] WMS - a GetMap per tile (Leaflet's tileLayer.wms)
│   ├── ImageLayerNode.cs               # [ProcessNode] ImageLayer - a picture over a geometry's bounding box
│   ├── MovingPointsNode.cs             # [ProcessNode] MovingPoints - points sliding to each new position (frame clock)
│   ├── RasterizeNode.cs                # [ProcessNode] Rasterize - any layer drawn once into tiles (RasterizingTileLayer)
│   ├── TileFolderNode.cs               # [ProcessNode] TileFolder - tiles from a folder on disk, {z}/{x}/{y}
│   ├── MapCrs.cs, CrsTileLayer.cs      # the map's SRID told to its layers; a tile layer refusing another CRS
│   ├── TileCacheNode.cs, TileDiskCache.cs, TileCache.cs # [ProcessNode] TileCache, the value it hands out, its helpers
│   ├── GeometryLayerNode.cs            # [ProcessNode] Geometry - the shortcut: one geometry, one colour
│   ├── FeatureLayerNode.cs             # [ProcessNode] FeatureLayer - THE NTS to Mapsui adapter, compares by value
│   ├── GraticuleNode.cs, GraticuleLayer.cs # [ProcessNode] Graticule - ours, not Mapsui's
│   ├── VisibleRangeNodes.cs            # static VisibleRange - the zooms a layer is drawn at
│   ├── VectorStyleNode.cs, Styles.cs, Colors.cs # [ProcessNode] VectorStyle; Styles.Combine FLATTENS (nested draws nothing)
│   ├── SymbolStyleNode.cs, LabelStyleNode.cs    # [ProcessNode] SymbolStyle (+ SymbolShape enum), LabelStyle
│   ├── ImageSymbolStyleNode.cs         # [ProcessNode] SymbolStyle (Image) - a PNG/JPG marker; SVG refused (vvvv's ExCSS)
│   ├── StyleByGeometryNode.cs, GeometryTheme.cs # [ProcessNode] StyleByGeometry + the theme it builds
│   ├── StyleByValueNode.cs, ValueTheme.cs       # [ProcessNode] StyleByValue - the choropleth
│   ├── NavigateNodes.cs                # static ZoomByWheel, DragBetween (ZoomAt, Refresh internal)
│   ├── CenterOnNode.cs, ZoomToLevelNode.cs, ViewTrigger.cs # [ProcessNode] on a Trigger, held until the map's first view
│   ├── ViewMove.cs, FlyToNode.cs       # their Duration glide on vvvv's frame clock; [ProcessNode] FlyTo (van Wijk's path)
│   ├── DragNode.cs, ZoomInNode.cs, ZoomOutNode.cs # [ProcessNode] - they remember the previous frame
│   ├── ZoomToLayerNode.cs, ZoomToLayersNode.cs    # [ProcessNode] - frame data on a trigger
│   ├── ZoomLadder.cs                   # slippy zoom level -> resolution, for maps with no tile layer
│   ├── ScaleBarWidgetNode.cs, ZoomButtonsWidgetNode.cs, WidgetClickNode.cs # [ProcessNode] ScaleBar, ZoomButtons, Click
│   ├── WidgetSlot.cs, WidgetInput.cs   # one widget on one map (+ WidgetCorner); the hit test behind Click
│   ├── ToSkiaLayerNode.cs, MapsuiLayer.cs # [ProcessNode] ToSkiaLayer; the VL.Skia.ILayer that draws, + overlay
│   ├── DebugNodes.cs, DiagnosticsLayer.cs # static DiagnosticsLayer (category Mapsui.Debug)
│   └── PixelSpace.cs, FeatureHelper.cs, AssemblyInfo.cs # pixel/VL space bridge; NTS<->Mapsui feature helper
├── help/VL.Mapsui/               # Explanation + 29 HowTos (+ plan tiles, a sample tile folder) + Help.xml (9 domain topics); one High flag per node
├── test/VL.Mapsui.Tests/         # 284 xunit tests, no network, no vvvv
├── build.ps1, pack.ps1           # build + stage dist\, pack into dist\feed\
├── NuGet.config                  # sources pinned to nuget.org
└── tools/
    ├── Open-HelpPatch.ps1        # the ONLY way to launch vvvv here - three package repositories
    ├── Open-HelpPatch-GUI.ps1    # the picker window behind Open-HelpPatch.cmd (repo root): open, close mine, normalize, check
    ├── Test-VLPackage.ps1        # static package validator
    ├── Test-VLPatch.ps1          # per-document validator: IDs, links, label overlap, help flags (33 of 33), Help.xml pairing
    ├── HelpPatchGen.ps1          # scaffold for a new help patch (MapWindow, MouseXY, Button); the .vl is the truth afterwards
    ├── Capture-Renderer.ps1      # photographs the renderer (-Title '' the editor) - rung 4 without a person relaying
    ├── Normalize-HelpPatches.ps1 # run after any GUI session - vvvv repins deps AND saves Enabled=True
    ├── Compile-HelpPatches.ps1   # headless vvvvc over every help patch, then READS the C#; needs pack.ps1 first
    ├── New-VLId.ps1              # 22-char VL document IDs
    ├── Cut-Tiles.ps1             # a picture over a lon/lat box cut into {z}/{x}/{y} tiles (the help's plan tiles)
    ├── Test-Install.ps1          # installs the packed nupkg like a user and compiles its help; -FromNuGetOrg before a release
    └── legacy/                   # retired generators; the checked-in .vl is the truth
```

## Tests

**Two suites since 2026-12-09.** `.\build.ps1 ; .\tools\Test-Patches.ps1` is the second: every help patch
compiled by vvvv 8's own compiler and run for ONE frame by its own runtime (VL.TestFramework, NUnit,
`test\VL.Mapsui.PatchTests`), plus three negative tests that must fail with their own message - an unknown
node, a throwing patch, a real help patch with a throw injected. About a minute; NOTES 2026-12-09 has the
traps (NUnit 3.14, no assert nodes for 8.0, an STA thread with WinForms' context). It proves a patch STARTS
without an exception, not what it draws.

**The third: `.\tools\Test-HelpPictures.ps1`** (2026-12-09) opens every help patch in vvvv 8 through
`vvvv-dev\tools\Shoot-Patch.ps1`, photographs its map window(s) and editor, and compares them with the 63 pictures in
`test\VL.Mapsui.PatchTests\Pictures` (fail above 0.2 % of pixels). About 30 minutes, the screen, no other vvvv.
After a change meant to show, `-Name <patch> -Update`, LOOK at the new picture, commit it with the change.

`dotnet test test\VL.Mapsui.Tests\VL.Mapsui.Tests.csproj` — 648 tests, about 14 seconds. **Every input pin has a test**
(2026-12-09): `PinCoverageTests` reads the 177 pins from the assembly and fails for one without a case in
`LayerSwitchesTests` (Opacity/Name/Enabled) or `PinSensitivityTests` (changed, it must change the picture, view,
Error Message or output). A new pin needs a case there AND a correctness test in its node's file. No
network and no vvvv: the tile source is faked, and the geometry tests use a MemoryLayer.

They exist because the expensive bug here was a **lifetime** bug, not an arithmetic one, so
every test is shaped like a frame loop: call `Update` many times and assert on how much got
built. `A_hundred_frames_with_unchanged_inputs_build_one_map` is the regression test; under the
old code that number was 100.

**Negative-tested**, per the rule that a check which has never failed on known-bad input is not
a check: reverting the guard in `OpenStreetMapNode.Update` to rebuild unconditionally fails 6 of
the 15. Confirmed 2026-08-13.

Two things the suite is careful about:

- **No test touches the network**, and that is load bearing rather than tidy. Building a map
  creates a tile source but issues no request; fetching starts only when a viewport size and a
  refresh arrive, which is `MapsuiLayer.Render`'s job and is never called. Verified by watching
  the machine's TCP connections across a run rather than by assuming.
- **`PixelSpaceTests` hands the caller a transformation that would ruin the result if it were
  honoured.** Drawing onto a bare `SKCanvas` with no transformation would prove nothing — that
  is the false proof already made once on this stack.

The test project references `VL.Core` and `VL.Core.Skia` **without** `ExcludeAssets`, unlike
`src\VL.Mapsui`. The package excludes them because vvvv supplies its own; a test host supplies
nothing, and without them every test fails on `Could not load file or assembly 'VL.Core.Skia'`
before reaching an assertion.

## Node documentation is a tooltip

**Every `///` on a public member is shown to the user** — on hover in the patch and in the
NodeBrowser (The Gray Book, *writing-nodes*: summary "a one-liner", remarks "usage instructions,
warnings", param/returns "short info"). Until 2026-10-18 the family wrote design rationale there:
this package's remarks had a median of 494 characters and a maximum of 3,549 (`SymbolStyle`'s class), and
in VL.NetTopologySuite a hover on `GetAttribute` showed a 1,500-character essay. Seen on that hover:
`<see cref>` renders as **nothing**, `<para>`s run together without a space, and **a line break in
the source is a line break on screen**.

So: `<summary>` one line; `<remarks>` one or two sentences a user needs; `<param>` / `<returns>`
one short line per pin; plain text, one sentence per source line. **The reasoning moves to `//`
comments above the `///` block**, where it stays next to the code and never reaches a tooltip.
vvvv's own CoreLib measures summary median 68 characters, remarks median 50.

`NodeDocsTests` enforces it on the built `VL.Mapsui.xml` for every public member (summary 200,
remarks 300, pins 200 characters; no `see`/`para`/`list`/`code`; no break inside a sentence). It
went red with 104 findings on the old docs. The same file is in VL.NetTopologySuite and
VL.NetTopologySuite.GeoJSON; only the anchor type differs.

## Node categories

`category = (.NET namespace minus the "VL" prefix) + type name`, from
`[assembly: ImportAsIs(Namespace = "VL")]`. Namespace `VL.Mapsui` therefore gives `Mapsui`.
`[ProcessNode(Name, Category)]` and `[Name("...")]` override it.

**A node may mention a Mapsui type only because `VL.Mapsui.vl` declares Mapsui.** VL builds a
node only for methods whose types it has imported, and it learns a foreign library's types from a
`<NugetDependency>` in the `.vl`. The early spike was loaded through a `ProjectDependency` and
declared none, so a node returning `Mapsui.Map` was silently never created — greyed out in the
patch, absent from the compiled program, every link to it dropped, nothing in the log. The package
`.vl` now declares Mapsui, Mapsui.Tiling, Mapsui.Rendering.Skia and both NTS packages, and `Map`
flows between nodes as `Mapsui.Map`. **A new foreign type in a signature needs its package added
there and in the nuspec**, or the node vanishes the same way.

## Commands

```powershell
# vvvv must be closed first - it holds the built assembly open
.\build.ps1                                 # build + stage dist\ (dist\VL.Mapsui\help is a junction)
.\pack.ps1                                  # + dist\feed\*.nupkg, evicting the stale cached copy

# NEVER type the vvvv launch by hand. THREE package repositories are needed - dist\, deps\ and
# ..\vl-nettopologysuite\dist\ - and omitting one produces an error naming something else
# entirely ("The referenced symbol source 'Mapsui.dll' couldn't be found", or "Missing package"
# followed by 25 ambiguous Point candidates). Two launches were lost to this on 2026-08-16.
# Cross-package patches are VL.Overworld's; its launcher carries six folders.
.\tools\Open-HelpPatch.ps1 "Draw many features"     # -List shows them all
# Or double-click Open-HelpPatch.cmd in the repo root: a picker window listing patches in
# Help.xml's own order (topic headings, not alphabetical - vvvv's Help Browser reads the same
# order), with Open / Close my vvvv / Normalize / Check buttons, all going through the same
# scripts. Open while our vvvv runs adds a TAB to it (vvvv is single-instance without -m); a vvvv
# this launcher did not start is refused. Normalize only after vvvv is closed. "Close my vvvv" closes only the
# pid the launcher wrote, never another session's window.

# Compile every help patch headlessly, then READ THE GENERATED C# before opening any window:
#   new OpenStreetMapNode() must appear in Create, never in Update
.\pack.ps1                                  # dist\feed\*.nupkg is what restore reads
.\tools\Compile-HelpPatches.ps1 -OutputDirectory <abs-dir>

# It needs BOTH `--package-repositories dist` (how vvvv finds the package folder) and a NuGet
# source for dist\feed (how restore finds the nupkg). Passing one gives a confident error about
# the other, and it only ever seemed to need one because a stale package sat in
# %USERPROFILE%\.nuget\packages -- exactly what build.ps1 now evicts. NOTES.md, 2026-08-14.

# Launch with Enabled off, confirm zero connections, then turn it on and watch
Get-NetTCPConnection | Where-Object { $_.OwningProcess -eq (Get-Process vvvv).Id }
```

## Releasing — `0.0.1-alpha`, the first one

**[docs/RELEASE.md](docs/RELEASE.md) is the checklist**: what each step proves, where it stands,
and what is the maintainer's. The rules that outlive this release:

- **Every release is a prerelease for now**, `0.0.1-alpha` first, the family's suffix, in step with
  VL.NetTopologySuite. A user installs with `nuget install VL.Mapsui -pre`.
- **Both are on nuget.org since 2026-09-26, `0.0.1-alpha`, browser uploads:** VL.NetTopologySuite
  first, then VL.Mapsui, whose dependency on it would not have resolved the other way round. The
  published VL.Mapsui was diffed file by file against `dist\feed` (identical but for nuget.org's
  `.signature.p7s`) and installed back with `tools\Test-Install.ps1 -Published -Version
  0.0.1-alpha`: both packages signed, 19 of 19 help patches compile from that install.
- **The version is written in three places, and nothing overrides them:** the nuspec's
  `<version>`, `OpenStreetMapLayerNode.UserAgent` (what OSM's servers see), and the nuspec's dependency on
  `VL.NetTopologySuite`. No `.github\` exists in any family repository.
- **The maintainer performs the irreversible step.** Claude prepares, validates, commits and pushes
  `main`, then hands over and stops. A published version can never be replaced or deleted.
- **Way A — upload in the browser — for the first release**, as VL.NetTopologySuite did: no key is
  created, and the Verify page shows every field plus a README preview before the one click. API
  keys are now 30-day at most and every pre-2026-08-17 key dies on 2026-11-01; Trusted Publishing
  from GitHub Actions is the shape for the next release. Sources in VL.NetTopologySuite's RELEASE.md.
- **`tools\Test-Install.ps1 -FromNuGetOrg` before the upload, never the bare form.** The bare form
  passed on 2026-09-26 with VL.NetTopologySuite taken from `%USERPROFILE%\.nuget\packages` — a local
  build of the same version, byte-identical DLL, distinguishable only by nuget.org's
  `.signature.p7s`, which the switch now requires.
- **Right after publishing, the working version becomes `0.0.2-alpha`** (nuspec + UserAgent, and a
  nuspec comment saying so, as VL.NetTopologySuite's has). NuGet uses any cached copy whose version
  matches without looking at the feed — the trap above, in the other direction.

## Working style

- **Change one variable at a time.** Two guesses were spent on this spike's grey nodes before
  the compiled C# settled it in one look.
- **Before believing a green result, name the mechanism by which it could have gone red.** A
  console program rendering a PNG proves nothing about vvvv: it draws onto a bare `SKCanvas` and
  bypasses the coordinate space, which is the only part that plausibly breaks.
- **Before writing a node of an unfamiliar kind, read a shipped package that ships that kind.**
  `VL.ImGui.ToSkiaLayer` supplied the whole pixel-space approach here. `VL.IO.Redis` uses
  `[ProcessNode]` for a node owning a connection, and reading it first would have prevented the
  incident above.
- **Opening a help patch in vvvv rewrites its `NugetDependency` version to whatever is installed,
  and saving keeps it.** `0.0.0` became `0.0.1-alpha` that way, which would ask every user for that
  exact version forever. Run `tools\Normalize-HelpPatches.ps1` after any GUI session.
- **Validate before committing, in a separate step.** The rewrite above was caught by
  `Test-VLPackage.ps1` in the same command block as the commit, so it was already pushed by the
  time the FAIL printed. A check whose result arrives after the irreversible action is not a gate.
- **Trace the whole chain, not one hop.** Surveying every shipped patch for what VL's
  `Wheel State` connects to found `FrameDifference`, which answered "it accumulates". Stopping
  there left the magnitude to a guess — Windows sends 120 per notch, VL sends 1 — and the symptom
  was a wheel that turned and a map that did not move, with nothing on screen to say why. One
  link further in the same patch sat `FrameDifference → Sign`: vvvv's own answer being that the
  magnitude is not meaningful at all. What was guessed was two hops from what was read.
