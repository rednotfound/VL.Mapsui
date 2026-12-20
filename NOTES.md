# VL.Mapsui — measurement log

Running record of what was actually measured, with dates. Claims without a measurement behind
them do not belong here.

---

## 2026-12-20 — the help walk finished; the reference pictures leave the repository

- **Walk #25-#30 done with the maintainer**, so every help patch has been seen in vvvv after the
  one-introduction rewrite. Two were rebuilt at their word: *Drive the map with the mouse* in two
  blocks (the map's own mouse beside one driven by nodes with Interactive off: a lone Interactive
  toggle over a bare grid showed nothing), and *Put UI over the map*, whose slider drove nothing -
  now ImGui buttons fire ZoomIn/ZoomOut and two `Slider (Float)` set Opacity, each through a
  `Channel` so it starts at 1 (an ImGui slider starts at 0 and has no default pin; VL.ImGui's own
  help binds a slider this way). A slider's Label is drawn to its right, outside a narrow panel, so
  the names went into Format (`Grid opacity %.2f`).
- **All 61 help pictures retaken and looked at**; then, the maintainer: "我们的仓库要好好地做成开源项目的
  仓库，你把测试的图放进去是不行的". They are screenshots of one machine - window sizes, fonts,
  and the Cache tiles editor showed this user's own tile folder. `test\VL.Mapsui.PatchTests\Pictures`
  is now in `.gitignore` and untracked (kept on disk); a new machine makes its own with `-Update`.
  `-Update` now also drops a patch's pictures of windows that no longer open (three were stale
  after Drive and Set the view named their windows). The pictures already in the history stay there
  (the maintainer: "历史可以忽视").

## 2026-12-14/15 — the help gives up notes: one introduction per patch (walk #22-#24, then all)

**What happened.** Notes beside nodes cost round after round and still failed in four ways seen by
the maintainer in two days: placed far from their node ("注释也完全对不齐"), naming a thing that does
not exist ("没有Navigate node啊" - Navigate is a NodeBrowser category), leaving out a step ("Edit
either and the view moves" - it needs Trigger), and claims written from memory ("Duration 0 = auto,
as MapLibre" - MapLibre jumps on 0). The maintainer: "既然我们实在不太好排注释，我们就尽可能不写注释，
help patch写一大段总介绍" and "对所有的patch 都走尽可能少的注释的路线，顶多保留osm的 enable边上的那个".

**What was done.**
- `HowTo Set the view` rebuilt (e03b5a3): one Map -> CenterOn -> ZoomToLevel -> FlyTo -> ToSkiaLayer ->
  one Renderer titled "Set the view", OSM (off) + Graticule, a button per node (Go: Kyoto, 0 s; Zoom:
  15, 1 s; Fly: London, 3 s). The old one had two maps in two windows both titled "Skia", a CenterOn
  target one degree from a start where a screen spans thirty, and only a grid to see it against: a
  press looked like nothing ("这谁知道呢").
- Every other HowTo (57ddd62, bd86a7c): the notes' content is now the introduction under the
  heading, no new claim; notes deleted; everything below an introduction moved down by what it
  gained, keeping the maintainer's layout. Kept: the arrow "<----  Switch on to fetch tiles" beside
  each Enabled of a fetching layer (6 patches). The Overview is untouched: its lines are a catalogue.
  `tools\Set-HelpIntro.ps1 -Name -Intros @{id=text} -Keep @{id=text}` does it in place.
- `FlyTo` Duration 0 jumps (6569656); no automatic duration - "0就是0". The audit of "as <library>"
  claims in src: 3 wrong, 6 partly wrong (fixed b50e44d), 8 unverifiable (left).
- `Test-VLPatch` fails a note naming a node or pin that does not exist (b3783f3). Its first false
  alarm: "Each node acts" - "Each", "Every", "One"... before "node" are plain words now.

**Traps met on the way.**
- `HelpPatchGen.ps1`'s `MapWindow` helper still writes the pre-12-12 `Initial Center Longitude` /
  `Latitude` pins: build Map / ToSkiaLayer / Renderer with `Node` instead.
- A wrong pin name in a scaffolded `Node -In` links to nothing and compiles: read the generated C#
  (`Compile-HelpPatches -Patch '*name*' -KeepOutput`; `-Name` is not a parameter and compiled all 29).
- `Capture-Renderer -Title ''` right after a launch photographs the splash screen; `vvvv-dev\tools\
  Shoot-Patch.ps1` waits for the patch.
- The sibling session's vvvv (Zeroset, `--allowmultiple`) ran most of the night: 21 of the 27
  rewritten patches are not yet seen in vvvv, only compiled, run one frame (Test-Patches 59 + 3) and
  checked for elements under an introduction.

Not yet: the help pictures (`Test-HelpPictures -Update`) after all of this.
## 2026-12-14 — HowTo Stack several layers removed (walk #21)

The maintainer, seeing it: the example is dull, and "the last in the Cons draws on top" is how every
vvvv renderer composes (Skia's Group, Stride's scene), so it needs no patch of its own. No node's F1
led there (no High flag). Two candidate facts were checked before moving them elsewhere:

- **Labels follow layer order; they do not float on top.** `LayerOrderFacts` renders a label layer
  under and over an opaque square: 318 dark pixels when it is last, 0 when it is first. Label your
  data already says it ("A later layer covers the labels. Put a label-only layer last").
- **"Taking a layer out of the Cons throws it away" was WRONG** (the removed patch's note said it, and
  I nearly repeated it for tile layers). Map does not dispose layers it drops (MapNode: "those belong
  to the nodes that made them"); the layer node keeps returning the same layer, so plugging it back
  rebuilds nothing. Enabled and unplugging differ only in where the switch sits. Not written anywhere.

The maintainer's saved re-arrangement of the patch was dropped with it. 30 -> 29 HowTos (Test-VLPatch: 32
documents), Test-Patches 59 + 3, 650 tests.
## 2026-12-12 — one position is one value; the mouse has one switch; a tile format is read, not asked

After walk #20 the maintainer asked whether other nodes had the same kind of problem (a unit or a
type not in vvvv's shape). A pin dump (every input with type, default and tooltip) found four, and
they said to do all of them now (VL.Globe gets an issue instead).

**1. Longitude and latitude were two loose doubles** on `Map`/`MapWindow` (Initial Center),
`CenterOn`, `FlyTo`, `WorldToScreen`, and the outputs of `ScreenToWorld` and `ViewportInfo`. The
maintainer chose NTS `Coordinate` (X = longitude, Y = latitude, double) over Vector2 (float, about
2 m coarse in degrees) and over keeping two doubles. New pins: `Map.Initial Center`,
`CenterOn.Center`, `FlyTo.Center`, `WorldToScreen.Coordinate`, `ScreenToWorld.Coordinate`,
`ViewportInfo.Center`. The cost, measured: a Coordinate pin cannot hold a typed-in value in vvvv (no
serializer, VL.NetTopologySuite's own help feeds it from a `Coordinate` node every time), so a patch
needs a `Coordinate` node. Unconnected `Initial Center` is Tokyo, as the two pins' defaults were, so
the 11 Map/MapWindow nodes (10 patches) that sat on Tokyo or had no value lost the pins; 23 (21
patches) got a `Coordinate` node holding their old values, the linked pins got a `Coordinate` or
`Split` in between (Set the view, Convert screen and world, Open a map window, Show a map, Draw many
features), and 8 patches gained the VL.NetTopologySuite dependency. The MapWindow definition in VL.Mapsui.vl now has one
`Initial Center` pin of type Coordinate. 177 -> 173 input pins.
Checked: tests with X and Y swapped inside CenterOn fail 11 times; the generated C# of Set the view
shows `GeometryNodes.Coordinate(x: pad, y: pad)` into `CenterOn.Update(center: ...)`; in vvvv,
Draw a geometry opens on Kyoto through the definition's link, and Convert screen and world reads
135.74 / 35.00 through Split and places 135.76 / 34.99 at pixel 442, 260.

**2. Wiring Drag, DragBetween, ZoomByWheel or Click made the built-in mouse step aside** for that
gesture (stamps, 250 ms of wall clock; decided 2026-11-15 so 0.0.2-alpha patches would not pan
twice). By the skill's rule 1a it was a hidden effect: one node changing what another does, unseen.
Removed; `Interactive` (ToSkiaLayer, MapWindow) is the one switch, as SceneWindow's default camera
is. Those four nodes' tooltips say to switch it off. The two patches that wire their own mouse
(Drive the map with the mouse, Add widgets to the map) now have an `Interactive` toggle, off, with
a note. Seen in vvvv: Drive the map, a 100 px drag moves the graticule 229 -> 329, once.
`A_wired_Drag_with_Interactive_on_moves_it_twice_and_that_shows` pins down the new behaviour.

**3. `TileFolder.Format`** was a string "png", and a mismatch with the files drew nothing. Rather
than an enum it is gone: the extension of the first tile found is the format (`no tiles in <folder>`
when the level folders are empty).

**4. `LabelStyle.Size`** says "Text size in pixels." Mapsui hands it to Skia's TextSize.
## 2026-12-12 — a picture comes in as an SKImage, an angle in cycles (walk #20)

The maintainer, on `SymbolStyle (Image)`: angles in vvvv are cycles, not degrees, and a node taking a
file path is unusual. Both measured against vvvv 8.0's own packs (VL.* 2026.8.0, decompiled):

- **Angles:** about 20 node families take cycles (Rotate, TransformSRT, Skia's AddArc/ArcTo/SweepGradient,
  Stride's SpotLight/Cone, ImGui's DragQuaternion; CoreLib's docs: "Input angles are in cycles"), two
  raw wrappers take radians, **none takes degrees** - degrees appear only inside the packs, converted with
  `CyclesToDegree` just before Skia's or Stride's API. Pin names never carry the unit. VL.Fuse,
  VL.PolyTools and VL.Elementa do the same. The map libraries disagree among themselves (Mapsui,
  MapLibre, deck.gl, Leaflet degrees; OpenLayers, Cesium radians), so vvvv's convention decides.
- **Pictures:** every Path-typed input pin in VL.Skia, VL.Stride and VL.ImGui is on a reader
  (`ImageReader` -> `SKImage`, `TextureReader` -> `Texture`, SVGReader, GifReader); no drawing or style
  node takes a Path - `DrawImage` takes the `SKImage`. MapLibre (`addImage`), OpenLayers (`img`),
  deck.gl and Cesium take a loaded image too.

So `SymbolStyle (Image)` and `ImageLayer` take `Image` (an `SKImage`, from `ImageReader`), and
`Rotation` is in cycles (x 360 inside). Mapsui 4.1.9's renderer takes an `SKImage` as it is
(`BitmapHelper.LoadBitmap`, decompiled; also `SKPicture`); `MRaster` wants encoded bytes, so ImageLayer
encodes a new image to PNG once. The style node holds ONE `BitmapRegistry` id and unregisters it when
the image changes, is disconnected or the node is disposed (the renderer's `SymbolCache` still keeps
what it drew - never evicted - so its growth is bounded by how often the picture changes). Its
`Success`/`Error Message` went: with no file to read it has no failure, like `SymbolStyle` and
`VectorStyle`. Missing files, folders and formats are now ImageReader's to report.

Tests: 655 pass; negative - drop the x 360 and the unregister, and three of `ImageSymbolStyleTests`
fail. Seen in vvvv 8.0: both help patches draw through ImageReader; Rotation 0.25 turns the pin a
quarter clockwise with its tip still on the point. Breaks saved patches (Path -> Image, degrees ->
cycles, two outputs gone); 0.1.0 is not released. Rule written into the vvvv-node-design skill.

---
## 2026-12-11 — does MovingPoints earn a node? Yes, for one reason (walk #17)

The maintainer: in vvvv a Damper on the data animates anything; is MovingPoints needed? Surveyed:
MapLibre/Mapbox (a frame loop calling setData - nothing built in), Leaflet (plugins: Marker.SlideTo,
react-leaflet-drift-marker slides on every update), deck.gl (`transitions: { getPosition }` on a layer),
CesiumJS (`SampledPositionProperty`, linear by default), Mapsui (`AnimatedPointLayer`, six defects -
2026-12-06). vvvv's forum: a Damper on a spread swaps points when the count or order changes; the
advice is a fixed spread of "animation slots" (vvvv.org/node/65098) or a filter keyed by ID.
Measured (scratch test, not kept): new Features every frame into FeatureLayer cost 0.19 ms for 200
points, 1.2 ms for 1000, 7.2 ms for 5000, the layer kept - so cost is no reason.
- **Decided with the maintainer**: keep it, for what a Damper cannot do - follow a point by its ID while
  the feed adds, drops or reorders points. The tooltip says so, and that for one point a Damper does.
- **The help became the maintainer's idea, trains on the Yamanote line**: its 30 stations from Wikidata
  (CC0; Hamamatsucho is JY28 there under an old JY23), straight between stations; a `Repeat` with `Keep`
  spaces `Trains` (12) along the loop, `Out of Service` takes one out of the middle of the list. Seen in
  vvvv: 12 trains sliding. `Keep` drawn only once routed through a control point (VL-PATCH-XML).

## 2026-12-11 — a layer no longer limits the camera (walk #16, the maintainer's question)

The maintainer, on `HowTo Show tiles from a folder`: where is the camera limited? Nowhere in the patch.
`LayerZoomRangeFacts`: Mapsui 4.1.9 with no `OverrideZoomBounds` takes the zoom range from the ENABLED
tile layers' schemas (`Map.LayersChanged`: `DefaultZoomBounds` = largest resolution .. smallest x 0.5)
and steps the wheel, ZoomIn and ZoomOut through their resolutions. TileFolder's schema began at the
lowest level found, so the plan tiles (14-16) held the map at levels 14-17; every URL tile layer
(0-19) held it at 0-20; switching a layer off changed the range. The maintainer: a node does one job;
the library already has the way to limit the camera (Map's Min/Max Zoom Level, Max Bounds).

- `Map` sets `OverrideResolutions` to `ZoomLadder.Levels` (0-24) and always sets `OverrideZoomBounds`:
  an unset Min/Max is level 0 / level 24, never "as far as the layers go".
- `TileFolder`'s schema starts at 0 (a schema from 14 would ask for level-14 tiles across a world view
  once the camera is free); its Min/Max Zoom Level outputs stay, and the help wires them into
  `MapWindow`'s own pins, read in the generated C#.
- Tests 656: four new or changed (`LimitTests`, `TileFolderTests`) fail, five in all, with the old
  behaviour put back; Test-Patches 61 + 3. Not yet seen in vvvv.

## 2026-12-10 — phase 4: `Success` + `Error Message` instead of `Status` (branch `feature/phase4`)

Why and the shape: docs/PLAN-NODES.md "Phase 4". What was measured while doing it:

- **The test migration was mechanical, the assertions were not.** Adding one `out` before the old
  status out took a script over 387 calls; 77 assertions then failed, every one on old wording,
  rewritten to the exact new message (`Assert.Equal`, not `Contains`), so a reworded message fails.
- **NodeShapeTests, negative-tested:** `VisibleRange`'s `errorMessage` renamed back to `status`
  gave `VisibleRange: has a Status output - it is Success and Error Message since phase 4`.
  **Trap on restoring:** `Copy-Item` from the backup kept the backup's OLD timestamp, MSBuild
  skipped the file, and the next full run failed on the stale DLL. Touch the file after restoring.
- **A wrong expectation of my own:** "a zone IX map frames nothing yet, so its centre is 0" - false,
  Home puts the initial centre there before any framing (15,558,791 m). The assertion went.
- **The help:** 70 `Status` pins of our nodes renamed by pin Id (all in VL.Mapsui's nodes, checked
  by each node's `LastDependency`), 25 of them wired. The longer label "Error Message" ran into the
  note beside four boxes (Test-VLPatch warned); those boxes were narrowed. `Test-Patches`: 61 pass,
  3 negatives fail as they must. A run does not prove a link resolved, so the two rewired boxes were
  read in the generated C# (`__pad_DoyV9... = Folder_In_Use_16`, `__pad_KOoJ... = Max_Zoom_Level_17`)
  and `MapWindow_P.Update` in the decompiled `VL.Mapsui.0.0.6-alpha.vl.dll`
  (`Success_Out = success; Error_Message_Out = errorMessage;`).

## 2026-12-09 — what every help patch draws, compared with a picture (`tools\Test-HelpPictures.ps1`)

- **63 reference pictures** in `test\VL.Mapsui.PatchTests\Pictures` (2.2 MB): every help patch's map
  window(s) and its editor, taken in vvvv 8.0 by `vvvv-dev\tools\Shoot-Patch.ps1`. Each one was
  looked at before it became a reference (tile layers off, so four patches show only the graticule).
  Two windows with one title (two `Skia` Renderers) are numbered.
- **Stable:** a second run against them found 61 of 63 identical, the other two at 0.15 % (the
  editor of `Drive the map with the mouse`) and 0.03 % (`Move points smoothly`, an animation). A
  picture fails above 0.2 % of pixels differing by more than 30 in R+G+B, or when a window that is
  in the references did not open.
- **Negative-tested:** the graticule's default grey turned a little blue in src - `HowTo Draw a
  geometry`'s map failed at 0.64 %, its editor stayed 0.00 %. Restored and rebuilt.
- **"vvvv does not exit" was our camera, not the package.** Shoot-Patch posted WM_CLOSE to every
  window at once; with two Renderers - two EMPTY Skia Renderers and no VL.Mapsui node were enough -
  or a heavy frame (`HowTo Draw a heavy layer smoothly`, 50,000 points, 1.35 s a frame offscreen),
  vvvv 8.0 stayed alive with its renderer open, no CPU, answering messages. Closing only the editor,
  as a user does, exits every time (both patches, and the two-renderer one). Shoot-Patch now closes
  the main window first and the rest only 14 s later; the earlier "lingers after 2.15/2.16" may be
  the same thing. Our nodes dispose a 50,000-point map in 0 ms (a probe, not kept).
- About 30 minutes for all 30 patches (45 s wait each: a cold start sometimes opened the renderer
  after 35 s). It needs this machine's screen and no other vvvv running.

---
## 2026-12-09 — a test for every input pin (PinCoverageTests, 648 tests)

- **177 input pins on 39 C# nodes** (MapWindow is patched), read from the assembly by `NodeScan`.
  `PinCoverageTests` fails for any pin without a case, so a new pin cannot ship untested.
- **Two kinds of case.** `LayerSwitchesTests`: Opacity, Name and Enabled on all 11 layer nodes -
  set, changed on the same node, switched off (a fetching layer gives no layer and says "off"),
  on again. `PinSensitivityTests`: every other pin (144), changed from its default, must change
  what comes out - the picture (Mapsui's own renderer, offscreen, hashed), the view, a Status or an
  output. It proves the pin is WIRED; the node's own test file proves the change is the right one.
- **Negative-tested:** five pins broken in src at once (VectorStyle Line Join, LabelStyle Halo
  Width, MovingPoints Mode, ScaleBar Units, WMS Transparent) - exactly those five failed, 139 passed.
- **No node bug found.** The ten first failures were the cases' own mistakes, and three are worth
  knowing: FlyTo with Duration 0 still takes time (it chooses by distance, as MapLibre); the default
  label halo is white, invisible on white; at a world view the automatic graticule spacing is 30
  degrees, so 30 looks like "automatic".
- The suite takes about 14 s now (2 s before): 144 offscreen renders.

---
## 2026-12-09 — patch tests in vvvv's own runtime: VL.TestFramework (`tools\Test-Patches.ps1`)

- **What VL.TestFramework 2026.8.0 is** (decompiled with ilspycmd; its docs are thin): NUnit,
  net10.0, 31 KB. `TestEnvironmentLoader.Load(vvvv.exe, searchPaths)` loads the INSTALLED vvvv's
  assemblies into the test process; `searchPaths` are the package repositories. `LoadAndTestAsync(file)`
  loads and compiles a document and fails on any compile message >= error, a package-reference
  error, an unresolved dependency or an unused symbol. `runEntryPoint: true` then builds the
  document's entry point and runs **one** `Step` - one frame - and disposes it; an exception in it
  fails the test.
- **Three traps, each measured:**
  - **NUnit 3.14, not 4**: the framework calls `Assert.IsFalse`, which NUnit 4 moved.
  - **No assert nodes for 8.0**: `VL.TestNodes` stops at 2025.7.4 (net8) and 8.0 does not ship it. A
    patch fails a test by throwing (CoreLib's `Throw (Message)`, category Control).
  - **The SynchronizationContext**: a plain one set on the test thread is gone after the first
    await inside LoadAndTestAsync ("Running the entry point requires a SynchronizationContext").
    An STA thread with `WindowsFormsSynchronizationContext` and `Application.Run` works - and help
    patches open windows anyway.
  - NUnit records a failed assertion before throwing, so a test cannot catch its own expected
    failure: negative tests are `[Explicit, Category("Negative")]` and the script inverts them.
- **Negative-tested**, three ways, each failing with its own message: an unknown node (`Not found:
  GeometryThatDoesNotExist`), a hand-written patch that throws, and **`HowTo Draw a geometry` with a
  throw injected** - the last one proves the help patches' own entry points run, so "runs a frame"
  cannot pass on a patch that never started. A first attempt at a runtime negative (integer `/` by
  0) did not compile at all - "Unable to resolve adaptive node /" in vvvvc too - so it was the
  patch, not the harness.
- **Result:** 30 help patches compiled + 30 run for a frame + 1 = 61 passed, 3 negatives failed as
  they must, about a minute, no vvvv process or temp folder left.
- **What it does not prove:** what a patch draws, or anything after the first frame or a click.
  Those are the next layers (pin coverage; pictures compared against a baseline).

---

## 2026-12-09 — the move to vvvv gamma 8.0 (branch `feature/vvvv8`)

- **Why:** vvvv gamma 8.0 was released 2026-12-08 (.NET 10, C# 14, VL.* 2026.8.0); the maintainer
  moved this package to it the next day and stopped releasing for 7.x. Only this repository for now.
- **Measured in the installed 8.0 build (`vvvv_gamma_8.0-0328-g2d427d5a66`, a PREVIEW: its packs are
  `2026.8.0-0328-g2d427d5a66`; the release's are `2026.8.0`):** SkiaSharp 2.88.8 (assembly 2.88.0.0)
  and ExCSS 4.0.5, both unchanged from 7.4 - so Mapsui 4.1.9 still fits, Mapsui 5 (SkiaSharp 3)
  still does not, and SVG markers stay blocked. The install is slim: no help patches, no packs and
  no `tools\NuGet.exe` inside it.
- **Changed:** both projects net8.0 -> net10.0, LangVersion 14, VL.Core / VL.Core.Skia / VL.CoreLib
  2026.8.0; nuspec lib\net10.0; `VL.Mapsui.vl` forwards `./lib/net10.0/`; every `.vl`'s
  LanguageVersion and VL.CoreLib / VL.Skia / VL.ImGui.Skia dependencies 2026.8.0 (scripted, counts
  asserted); `Find-Vvvv` 8.x only, release folder before preview, `-NuGet` from any install;
  `Open-HelpPatch` and `Test-Install` through `Find-Vvvv` instead of a fixed 7.4 path.
- **One API change:** `NodeContext.FrameClock` is obsolete in VL.Core 2026.8 ("Use
  Clocks.FrameClock"); `CenterOn`, `ZoomToLevel`, `FlyTo` and `MovingPoints` take
  `Clocks.FrameClock` in their constructors (the current thread's, i.e. the main loop's).
- **Results:** build clean of that warning; 490 of 490 tests on net10.0; Test-VLPatch, Test-VLPackage
  PASS; Compile-HelpPatches with 8.0's vvvvc: 30 of 30, every node resolved and built in Create;
  Test-Install: 30 of 30 from the installed package. All against the PREVIEW build.
- **Found on the way:** `Test-Install` never deleted its default temp folder - 12 GB a run (every
  help patch compiles into a self-contained program). It deletes it now, pass or fail.
- **On the official 8.0, the same evening** (`vvvv_gamma_8.0-win-x64`, installed by the maintainer; `Find-Vvvv`
  picks it over the preview): SkiaSharp 2.88.8 / ExCSS 4.0.5 / VL.Core 2026.8.0.1 measured; pack,
  Test-VLPackage, Compile-HelpPatches (30 of 30) and Test-Install (30 of 30) PASS, no temp leftovers.
  **Opened in vvvv 8.0** through `Open-HelpPatch`: `HowTo Draw a geometry` draws its square over Kyoto
  with the graticule (photographed); restore resolved VL.Mapsui 0.0.6-alpha, VL.NetTopologySuite
  0.0.10-alpha, Mapsui 4.1.9, SkiaSharp 2.88.9 with no restore message; WM_CLOSE closed it, no
  process left; no file in the repository changed. This install is portable: its restore and
  build caches are under the install folder's `data\`.
- **Not done yet:** the other 29 patches run in 8.0 (only compiled); whether 8.0's "saving no
  longer changes pack versions" makes `Normalize-HelpPatches` unnecessary.

---

## 2026-12-09 — vvvv staying behind after the 2.15 and 2.16 patches: the maintainer's answer

- **The cause, from the maintainer (not measured here):** a patch changed during the session makes
  vvvv ask whether to save, in a modal dialog; until someone answers it the process cannot exit,
  which is what WM_CLOSE met on 2026-12-06 (every window closed, the process idle). The CRS patch,
  unchanged, closed normally.
- **The maintainer's rule from now on:** to close a vvvv this repository started, killing that
  process is fine (`%TEMP%\vl-mapsui-vvvv.pid` only; another session's vvvv is still never touched).
- **The label's clearance above a `SymbolStyle (Image)` marker** (the 32 px default instead of the
  picture's height, PLAN-NODES 2.4): settled by the maintainer as no problem - `LabelStyle`'s
  `Offset` pin already moves the label by any amount on top of the clearance.

---

## 2026-12-06 — a map in another CRS (PLAN-NODES phase 3, the small version): `Map`'s `SRID`

- **Measured first, `CrsMapFacts` (6 tests)**, Mapsui 4.1.9 with `Map.CRS = "EPSG:6677"` (JGD2011,
  Japan Plane Rectangular CS IX) and no code of ours:
  - drawing and picking take a `Viewport`, which has no CRS: a 1 km square in zone IX metres is
    drawn where its numbers say, and a pick hands back zone IX metres;
  - `Map.CRS` reaches the layers in `FetchInfo` (the decompiled 4.1.9 reads it in FetchInfo,
    ProjectingProvider, the WMS provider, ScaleBarWidget and MyLocationLayer, nowhere else);
  - **a Web Mercator `TileLayer` ignores it**: Tokyo's zone IX numbers read as Mercator metres are
    the Gulf of Guinea, and it fetched 7 tiles of it;
  - **`ScaleBarWidget` does not draw** with Mapsui's own projection (it knows 4326 and 3857 only),
    and given one it still multiplies the resolution by cos(latitude), Web Mercator's correction:
    100 m drawn as 123.1 px at 1 m a pixel in Tokyo. In a plane rectangular zone a map metre is a
    ground metre to 1 part in 10,000.
  - And `ICrsCatalog` (VL.NetTopologySuite, registered by VL.PROJ) only **describes** a code; it
    transforms nothing. Degrees on such a map need a new service in VL.NetTopologySuite implemented
    by VL.PROJ, both released first - **reported to the maintainer, who chose the small version:
    "跨仓库今后再处理"**.
- **Built**: `Map` and `MapWindow` gain an optional `SRID` (3857). 0 and degrees refused (4326 and the
  common geographic codes; any code a registered `ICrsCatalog` calls geographic). `MapCrs.cs`: the map
  tells the layers it holds; a layer node reads it on its next frame. `Geometry`, `FeatureLayer`,
  `MovingPoints`, `ImageLayer`, `Max Bounds` take geometry in the map's SRID as it is and name the
  rest in Status ("Reproject to 6677 first"). `Pick` hands back the map's SRID. The map frames its
  layers instead of the Initial Center, once every data layer's features are in its SRID
  (`MapCrs.BuiltFor`), with `ZoomToLayer`'s 10% margin. `CrsTileLayer.cs`: OpenStreetMap, XYZ, TMS
  and TileFolder refuse the fetch by the map's own `FetchInfo.CRS` (no frame of delay) and draw
  nothing they hold; their Status says the map's code. `WMS` asks for `SRS=EPSG:<map's SRID>` (the
  tile grid is only numbers; a GetMap takes any BBOX). `ScaleBar` gets a projection answering
  latitude 0 off 3857 (cos 0 = 1). `Graticule` draws nothing and says why; `CenterOn` and `FlyTo`
  ignore a trigger; `ScreenToWorld`, `WorldToScreen`, `ViewportInfo` give NaN.
- **A layer node now keeps an empty layer** when it has input but nothing suits the map (it returned
  none before): a node returning no layer leaves the map, never hears its SRID again and falls back
  to 3857. Negative-tested: with the old rule 5 of `CrsMapTests` fail. `SridTests` changed to match.
- **A claim of mine that was wrong, caught by its negative test**: I wrote that WMS must keep the
  last SRID it heard or it would oscillate between two sources. Without it the test still passed:
  the Map runs after the layer node in the same frame, so a rebuilt layer is always told before the
  node reads it again. What keeping it saves is one wasted 3857 layer when Enabled goes off and on;
  the test now checks that (3 builds with it, 4 without) and the comments say so.
- 490 tests (`CrsMapTests` 17); help `HowTo Draw the map in another CRS` (33 patches compile;
  `MapWindow_P.Update` read in the decompiled `VL.Mapsui.vl.dll`: SRID reaches the inner Map).
  **Seen in vvvv**: the map frames the 1 km square; the bar's 200 m is 88 px against 434 px for the
  square (2.3 m a pixel both ways); the degrees layer says "1 of them is in longitude/latitude and
  NOT drawn"; Map's Status "EPSG:6677, zoom as the layers allow, the whole world". Not tried: a real
  WMS serving a Japanese zone.
- **2.15 seen in vvvv the same evening**: 50,000 points drawn, Status "'Geometry' drawn into tiles" -
  while the Rasterize toggle was OFF. Fixed: Status says "off" then (test). Switching the toggle by
  script was refused: the user's browser was in front of the editor, and the script does not click
  through another program's window. **And my vvvv did not close**: WM_CLOSE closed the editor but
  the map window stayed, the process responding; WM_CLOSE to the hidden editor ("vvvv gamma") did
  nothing either. Left running for the user to close - never killed.
- **2.16 seen in vvvv the same night**: the sample `plan tiles` drawn from disk, Status "zooms 14 to
  16 from plan tiles", the graticule underneath. **And that vvvv did not exit either**: WM_CLOSE to
  the map window, then to the editor, closed every window, but the process stayed - idle (0.1 s CPU
  in 5 s), 80 threads, 640 MB, still there after 40 s; the user closed it. **A pattern, not yet a
  cause**: the CRS patch closed normally twice; the two patches holding `Rasterize` (2.15) and
  `TileFolder` (2.16) left the process behind. Read so far: Mapsui 4.1.9 and Mapsui.Tiling start no
  thread of their own (only `Task.Run`, pool threads, which do not hold a process); both nodes'
  `Release` only disposes the layer. Not checked: their call stacks (installing `dotnet-stack` was
  refused by the session's permission check), and whether an OpenStreetMap patch closes. **Open: if
  our nodes hold vvvv on exit, users meet it too.**

## 2026-12-06 — tiles from a folder (PLAN-NODES 2.16): `TileFolder`

- **Measured first, `TileFolderFacts` (5 tests)**, from the decompiled BruTile 5.0.6 `FileCache` and
  `FileTileProvider`, under a Mapsui `TileLayer`:
  - **`FileCache`'s constructor CREATES its folder when it is missing.** A node handed a typo would
    make an empty folder on disk and say nothing - rule 8's family. `TileFolder` checks first and
    refuses a missing folder by name (negative-tested: without the check the test throws);
  - `FileTileProvider` throws `FileNotFoundException` for every tile not on disk; a provider answering
    `null` instead leaves the layer idle, not asked again (5 requests, then 5);
  - four files at zoom 1: rows run top-down with BruTile's OSM axis and bottom-up with TMS - the same
    files drawn the other way up;
  - with the schema ending at the folder's deepest level, a view three levels deeper draws those tiles
    larger (3 requests, the right colour) instead of asking for tiles that are not there.
- **`TileFolder [Mapsui.Layers]`**: Folder (Path), Format (png), TMS, Attribution, Opacity, Name,
  Enabled (ON - it fetches nothing); Status names the levels found ("zooms 14 to 16 from plan tiles"),
  or a file given as a folder, a folder with no level folders, tiles of another format than Format.
  Levels are read when the folder, format, axis or credit change, not per frame. Nothing is written
  into the folder (test). Attribution was not in the plan's pins: tiles rendered from someone's data
  still owe a credit, and XYZ / TMS have it.
- **The help's sample**: `tools\Cut-Tiles.ps1` (a small gdal2tiles stand-in) cut `plan.png` into 17
  JPG tiles, zooms 14-16, rows from the bottom, in `help\VL.Mapsui\plan tiles` (about 100 KB). A test
  reads them through `TileFolder` with TMS on and compares with `ImageLayer` drawing `plan.png`: mean
  difference 4.6 a channel (JPG, resampling), 26.2 with TMS off. **JPG on purpose**: Test-VLPackage
  fails any `{z}\{x}\{y}.png` under help\ - the shape of a cache writing into the repository. And
  it caught the tiles unpacked: the nuspec packed `*.vl` and `*.png` only; `*.jpg` added, 17 in the
  nupkg with their folders.
- **Test-VLPatch's Path-into-Folder guard is TileCache's only now**: it matched any pin named Folder,
  and `TileFolder`'s Folder reads. Checked on a copy of `HowTo Cache tiles` with a Path box on
  TileCache's Folder: still FAIL.
- 467 tests; 32 help patches compile. **Not yet seen in vvvv** (the vl-zeroset vvvv again).

## 2026-12-06 — rasterizing (PLAN-NODES 2.15): a `Rasterize` node over Mapsui's RasterizingTileLayer

- **Measured first, `RasterizingFacts` (6 tests)**, read from the decompiled `RasterizingLayer`,
  `RasterizingTileLayer` and `RasterizingTileProvider`, then run offscreen at 1280 x 720:
  - **20,000 polygons: about 160 ms a frame drawn directly; 0.5 ms from `RasterizingTileLayer`'s
    tiles** (24 tiles, drawn on fetch workers in about 2 s); 0.4 ms from `RasterizingLayer`'s one
    picture of the view (drawn after its delay). At an exact slippy level both give the SAME pixels
    as direct drawing (counted every 4th pixel); between levels a tile is resampled and blurs, as
    any basemap does (20 m/px gave 20% more coloured pixels, all edges);
  - new data on the source (its `DataChanged`) draws the tiles again, and **the old tiles stay on
    screen until the new ones arrive** - no blank frame (counted right after the change);
  - **a new style alone is NOT seen** - Mapsui redraws on `DataChanged` only;
  - **a pick goes through to the source feature and layer**: Mapsui's `GetMapInfo` follows
    `ISourceLayer`, so `Pick` keeps working on a rasterized layer;
  - **with no rasterizer handed in, the tiles stay empty, silently**: the provider calls
    `DefaultRendererFactory.Create`, which throws until a `MapRenderer` has been constructed somewhere
    in the process (its static constructor registers itself); the throw is on a fetch worker and is
    swallowed - `Busy` false, no tiles. Found because the tests passed as a class and failed one by
    one (the first test of the class had made a `MapRenderer`).
- **The shape: a node, `Rasterize [Mapsui.Layers]`** (Layer, Opacity, Name, Enabled; Status), between
  any layer and the Map, rather than a switch on `FeatureLayer`: it works on `Geometry`, `FeatureLayer`,
  `Graticule` alike, is added or removed without touching the layer's pins, and is Mapsui's own shape.
  The TILE layer, not the view picture: crisp at each level, pans into tiles already drawn, keeps the
  old picture while redrawing. It hands in its own `MapRenderer`, and raises the source's
  `DataChanged` when the source's style (by reference - every style node here returns a new object
  only on a change), opacity or Enabled changes. Negative-tested: without that the new-style test
  fails (`#ffff0000`, still red). A hundred unchanged frames: one wrapper, no redraw.
- **Help `HowTo Draw a heavy layer smoothly`**: 50,000 `RandomPoints` over Tokyo, one toggle
  between drawn directly and `Rasterize` (off, so it opens on the slow way). **The first version
  made the points every frame** - `RandomPoints` and `FromWKT` are static nodes, so the generated
  C# called them in Update; `Geometry` compares by value, so nothing redrew, but 50,000 points were
  made and compared twice a frame. Now in a Cache region (generated C#: `CacheManager<(string, int),
  MultiPoint>`). `HelpPatchGen` gained `CacheRegion` / `AddTop`, ported from vl-bim's.
- 455 tests; 31 help patches compile. **Not yet seen in vvvv**: the sibling session's vl-zeroset
  vvvv 8.0 was back (17:28).

## 2026-12-06 — view animation (PLAN-NODES 2.14): Duration on CenterOn and ZoomToLevel, a FlyTo node

- **Mapsui facts first, `ViewAnimationFacts` (4 tests, all hold on 4.1.9)**, read from the decompiled
  `Navigator.SetViewport`, `ViewportAnimation` and `Animation`, then run:
  - the Navigator's animation **does run with no MapControl**: `Navigator.UpdateAnimations`, which
    `Map` already calls every frame, is all it needs;
  - its clock is `DateTime.Now`, with no way to hand one in;
  - it interpolates the **resolution** itself: an easing held at 0.5 between 1000 and 1 m/px gives
    500.5 m/px - one level of the ten. A deep zoom spends half its time on the first level;
  - a `Drag` ends it (`ClearAnimations`).
- **So ours, `ViewMove.cs`**, as `MovingPoints`: vvvv's frame clock (`NodeContext.FrameClock`), vvvv's
  `TweenerTransition` / `TweenerMode` as optional pins, **Sine InOut by default** (a view move starts
  and stops; a moving point follows a steady feed, so Linear there), the zoom eased in levels (log2
  of the resolution). `Duration` 0 is the default and jumps as before, so no saved patch changes.
- **Another hand ends a move**: each frame compares the view with what the move left there last
  frame (read back after the write, because the Map's limits may have moved it). The built-in drag
  and wheel act between frames, so the next Update sees the difference and stops. Negative-tested:
  without that comparison `A_drag_on_the_way_stops_the_move_where_it_is` and
  `The_wheel_on_the_way_stops_a_zoom` fail. CenterOn and ZoomToLevel chained each compare only their
  own part (centre; resolution), so they move together without reading each other as a hand (test).
- **`FlyTo`, a new node**: the samples' "fly to" cannot be made from the two (a straight glide over a
  long way crosses the map at the target's zoom). van Wijk and Nuij's path as MapLibre's flyTo and
  VL.Globe's `FlyTo`, rho 1.42, on the Web Mercator plane; Duration 0 picks S / 1.2 seconds, at most
  10. Not Mapsui's `Navigator.FlyTo` (`FlyToAnimation`, decompiled): it doubles the resolution once
  at most whatever the distance and eases the centre separately from the zoom. Tokyo to London at
  zoom 12 rises to below level 6 half way (test); 240 frames move at most half a view and a quarter
  level per frame. Negative-tested: with the path's scale held at 1 the rise and continuity tests fail.
- **Zoom around a point** (the fifth sample) is the built-in wheel and `ZoomByWheel`: Mapsui's wheel
  animation about the pointer. Nothing new was needed.
- **Found on the way**: `Test-VLPatch`'s F1 audit lists the nodes by hand and had missed
  `MovingPoints` since 2.12 ("37 of 37" was 37 of 39). Both added. And `build.ps1` /
  `Compile-HelpPatches` refused to run while ANY vvvv ran; a sibling session's 8.0 preview on
  vl-zeroset (nothing of ours loaded, checked by its modules and command line) blocked the build.
  Both now refuse only a vvvv with this repository on its command line or a file from here loaded.
- **Seen in vvvv later the same day** (the maintainer closed the other vvvv): `HowTo Glide the view`
  as shipped - Go glides Tokyo -> Osaka, centre and zoom together, landing on 135.5 / 34.69 at zoom
  10; Fly goes Osaka -> London up to a 10-degree graticule and down, about 8 s chosen by distance.
- **And found a bug there**: a scratch copy with Go held on and Duration 30 s, dragged at 10 s -
  the centre stopped, the ZOOM went on (zoom 6 -> 9). Each move compared only its own part of the
  view, and a drag keeps the resolution. Now every write records the whole view on the map
  (`ViewLedger.cs`) and every move compares with that record, so a chain's writes agree and a drag
  stops all of them. `A_drag_stops_the_zoom_of_a_chained_glide_too` was red before the fix; 443
  tests. **Re-seen in vvvv the same evening**: the same scratch glide dragged at 10.4 s - the four
  shots at 12, 15, 18 and 21 s are identical (graticule spacing and place), so centre and zoom both
  stopped; a scratch flight (Duration 30) dragged at 10.4 s, half way up (a 30-degree graticule),
  stays there and never reaches London.
- **2.12's curve pins seen too**: `HowTo Move points smoothly` with Transition Elastic, Mode Out,
  Duration 2, a report every 3 s - the red dot, tracked in 40 shots 0.15 s apart, overshoots the new
  report by about 21 px, swings back twice and rests after about 1.5 s, each report the same.
- **How to look, learned the hard way**: clicking a Bang in the editor from a script was not
  reliable - `Process.MainWindowHandle` was the Skia window, not the editor (whose title reads
  empty), so the editor was never raised and later clicks went to whatever was in front; and
  PrintWindow captures of the editor were stale, so they could not say where the canvas was.
  What worked: scratch copies with the trigger as a Toggle saved ON (ViewTrigger fires it once
  after the first view) and a long Duration, photographed from the Skia window by title, the drag
  sent only after WindowFromPoint confirms the Skia window is under the cursor.

## 2026-12-06 — moving points (PLAN-NODES 2.12): MovingPoints, not Mapsui's AnimatedPointLayer

- **Mapsui facts first, `AnimatedPointFacts` (6 tests, all hold on 4.1.9)**, read from the decompiled
  `AnimatedPointLayer` / `AnimatedPointFeature` and then run:
  - progress >= 1 returns before the position is written, so **a point not updated within one duration
    stays at the start of its move for good** (Enabled off, a hidden window, one long frame);
  - `DistanceThreshold` exceeded: the point **does not move at all**, where the name promises a jump;
  - a new target mid-move starts from the OLD TARGET (`Start = End`), so the point jumps there first;
  - a point missing from the next targets is **never removed**; a point with no `ID` field is matched to
    nothing and **added again on every update** (10 updates, 10 features);
  - the clock is `Environment.TickCount`, not the host's.
- **The maintainer's choice: our own layer** (`MovingPointsNode`, a `MemoryLayer` of `GeometryFeature`s
  holding NTS points of their own). Matched by a `Key` attribute ("ID"); a move starts from where the
  point is, runs linear over `Duration` seconds of **vvvv's frame clock** (`NodeContext.FrameClock`;
  tests turn their own) and is clamped, so a late frame lands on the target; a point gone from the input
  is gone that frame; unkeyed or duplicate-key points draw and jump, and `Status` counts them.
- **Linear by default, not Mapsui's CubicOut**: a feed reports at a steady interval; with Duration equal
  to it the motion is continuous, one report behind. An ease-out stops at every report. **The curve is a
  choice** (the maintainer, the same day: "插值是不是可以选，做一个option"): optional pins `Transition`
  and `Mode`, typed with vvvv's own `TweenerTransition` / `TweenerMode` (VL.CoreLib,
  `VL.Lib.Mathematics`) and computed by its `TweenerFloat32.Tween` - the pair vvvv's help wires into an
  `Oscillator`, so the same vertical-list IOBoxes link to either. src references VL.CoreLib with
  `ExcludeAssets="runtime"` like VL.Core (it ships inside vvvv; the .vl already declared it); the package
  does not carry VL.CoreLib.dll (checked in dist). CubicOut at half time lands on 875 of 1000, as
  vvvv's CubicEaseOut(0.5). Seconds confirmed as the unit for `Duration` here and in 2.14.
- **A frame of movement builds nothing**: positions are written into the features the layer holds
  (`GeometryChanged` for the cached envelope); the list is replaced only when points come or go - 100
  frames with a report every 10 build 1 layer and 1 feature set. No `DataHasChanged` per frame: it would
  make the Map refresh per frame, and `ToSkiaLayer` draws every frame anyway. `The_drawn_marker_moves_with_the_point`
  renders it: Mapsui draws the new place, nothing cached.
- **Negative test**: putting Mapsui's early return back (no write at progress 1) turns 5 of the 11
  `MovingPointsTests` red. 421 tests.
- **The help, `HowTo Move points smoothly`**: a bus on a loop round the Imperial Palace, `LFO` (60 s a
  lap) sampled by `S+H` on a 1 s `LFO` - a tracker's report - into `Interpolate`, `Feature` with an
  `ID`; the same spread into `FeatureLayer` (grey ring, jumps) and `MovingPoints` (red dot, slides).
  OpenStreetMap underneath, Enabled off; a `Geometry` layer draws the route so the patch shows
  something offline. **Seen in vvvv 7.4**: two captures 0.6 s apart, the red dot sliding into the grey
  ring; a scratch copy with Enabled on drew it over the streets round the palace.
- **A link dropped by our own generator, caught in the generated C#**: `S+H` has an input AND an output
  named `Value`; `HelpPatchGen`'s `Node` keyed both by name, so the output overwrote the input and `LFO
  -> S+H` was linked to S+H's OUTPUT. vvvvc compiled it; the C# read `Value_In: 0f` - the bus would have
  sat at the start of the route. Fixed in the .vl, and `Node` now keys a same-named output `<Name>Out`.
- **A flaky fact**: with vvvv open beside the test run, a 50 ms `Thread.Sleep` overran a 200 ms
  animation once (420 of 421). The facts that need a move still running now use 10 s.

## 2026-12-05 — navigation limits (PLAN-NODES 2.10): Map's Min/Max Zoom Level and Max Bounds

- **Shape, the maintainer's choice**: three optional pins on `Map` (`[Pin(Visibility = Optional)]`, shown
  from the node's menu), as MapLibre's `minZoom` / `maxZoom` / `maxBounds` and VL.Globe's GlobeCamera
  Min/Max Height, over a separate `Limit` node. `Max Bounds` keeps the whole view inside (Mapsui's
  `ViewportLimiterKeepWithinExtent`, MapLibre's and Leaflet's `maxBounds`), not only its centre. A zoom
  limit of 0 means "as far as the layers go"; Min above Max is refused in the new `Status` output.
- **Named `Max Bounds`, not `Bounds`**: `MapWindow` already has `Bounds` (the window's rectangle, as
  Skia's `Renderer`), and in vvvv that is what Bounds means.
- **Rotation dropped** (the maintainer: "我们真的有旋转的需求么？毕竟是纯粹的2d地图"). Mapsui's
  keep-within limiter does not support it either. 2.14 loses its rotate sample with it.
- **Mapsui facts, `LimitFacts`**: every viewport the Navigator sets is clamped, a drag and a wheel
  animation included; keep-within zooms in until the bounds fill the view. **Changing a limit does not
  clamp the view already there** - the node sets the viewport again after a change.
- **Found by the suite on the first run**: setting the viewport again ends a running wheel animation
  (`SetViewport` clears it). The first version did it whenever the layers' level count changed, which
  is every time a layer is added; now only when the zoom range or the box really differs. A `Max
  Bounds` rebuilt upstream every frame (`FromWKT` is static) is compared by its box for the same reason.
- **Negative test**: dropping the re-clamp and using the centre-only limiter turns 4 of the 18 limit
  tests red. 404 tests.
- **`MapWindow` got them too** (the maintainer: "mapwindow 也加"): the same three optional pins, after
  Initial Zoom Level, and a `Status` output, linked by hand in `VL.Mapsui.vl`. vvvvc cannot see inside a
  patched definition, so `VL.Mapsui.vl.dll` was decompiled: `MapWindow_P.Update` passes all three to the
  inner `Map` and returns its status. The help moved to `MapWindow`, as every patch whose map is only the
  stage; seen in vvvv again - from Osaka it opened at the box's south-west corner (Odawara, Yokohama).
- **The help, `HowTo Keep the map inside an area`, seen in vvvv** (three scratch copies through
  Shoot-Patch, 0 errors in each log): started over Osaka at zoom 5 with tiles on, the map opened inside
  the box over Tokyo, zoomed in until the box filled the window; Min 17 over Max 16 printed the refusal.
  The first version used a box of Tokyo's 23 wards: with tiles off (as shipped) the window was white
  but for one red edge, because the box was the window's size and keep-within made it fill. Now the
  Kanto plain, a `Graticule` for something offline to drag, and the box drawn with a transparent fill.
- **Coverage**: of Mapsui's four limit samples `KeepWithinExtent` and `ZoomLock` (Min = Max, tested)
  are done; `KeepCenterInMap` (centre only) and `PanLock` partly. 33 of 64 now; 55 of 64 with the plan.

## 2026-12-05 — the docs audited after phase 2's first items; Mapsui coverage measured

- **Coverage**: 51 of Mapsui 4.1.9's 306 public types are used by `src\` (17%); without the 84 this
  package will never wrap (UI hosts, renderer internals, WFS XML plumbing) 48 of 222 (22%). Measured by
  reading the four assemblies' metadata (`System.Reflection.Metadata`, no load, so no resolver needed)
  and matching each top-level public type's name as a whole word in `src\*.cs` without comments. The
  first count was 53: five were same-name matches (`ImageLayer` - our node; `Layer`, `Mercator`,
  `Size`, `Style` - words in identifiers), and two used types are never named (`ViewportExtensions`,
  extension methods; `MapInfo`, through `var`). Per namespace: `Mapsui.Styles` 18 of 29,
  `Mapsui.Layers` 5 of 22, `Mapsui.Widgets*` 8 of 27, the Mapsui.Nts assembly 1 of 58 (only
  `GeometryFeature`; editing, Shapefile and WFS live there untouched), `Mapsui.Providers*` 0 of 42.
- **Behind and brought up to date**: README (tile kinds, image overlay, Pick), GUIDE's status table
  (34 nodes, 23 patches, 335 tests, and an ❌ line still listing WMS, TMS, image layers and layer
  opacity as missing), READING-GUIDE.zh (written for 0.0.2: 32-node table with `CenterOn` and
  `ZoomToLevel` as static, 284 tests, 19 patches), CLAUDE.md's layout lines (32 nodes, 21 HowTos),
  MAPSUI-SURFACE's Interaction section (still "Pick returns the topmost"), the Overview's Pick note.
  Left as they are, being dated records: RELEASE.md's "Where it stands (2026-09-26)", HELP-PATCH-PLAN.
- **Coverage by feature**: Mapsui 4.1.9's sample app (source tarball of the tag, `Samples\`, each
  sample's `Name` and `Category`) has 98 samples; 31 doable here, 11 partly, 56 not (MAPSUI-SURFACE).
  The type count undersells it: a sample is many types, and most of the 306 serve a few features.
- **Reading data files is out of this package** (the maintainer, the same day): Shapefile (PLAN-NODES
  2.7, deferred until then) and GeoTIFF go to a reader package, undecided which. Read before deciding:
  Mapsui's `GeoTiffProvider` throws without a `.tfw` and ignores the file's own georeferencing; its
  `ShapeFile` queries per view and hands out no features. Feature coverage without them: 31 of 82.
- **MBTiles is out too** (the maintainer: Mapbox is not open source and they do not want to support
  it). Without its two samples: 31 of 80 (39%).
- **2.11 widgets and 2.13 my location dropped** (the maintainer, after the remaining 49 samples were
  listed by theme): UI over the map is vvvv's own (ImGui, Skia), and a position source is not a map's.
  Without their eight samples: 31 of 72 (43%).
- **ArcGIS and Bing not done; view animation and rasterizing to be done** (the maintainer): PLAN-NODES
  2.14 and 2.15. Coverage now 31 of 70 (44%); 52 of 70 (74%) once 2.10, 2.12, 2.14 and 2.15 are built.
- **The rest, one by one with the maintainer**: callout - no node, `Pick what you clicked` gains a
  highlight layer and an info box (2.17); WMTS, stacked labels, WFS - not done; a tile folder - done
  (2.16); a map in another CRS - phase 3, the patch projecting with VL.PROJ and the map reading the
  degrees it needs from a global service, as `ICrsCatalog` already does. Read in Mapsui's source for
  this: `StackedLabelProvider` clusters per view and lists labels in a box; there is no general label
  collision. Coverage 31 of 65 (48%); 58 of 65 (89%) with the plan built.
- **docs/ROADMAP.md written** from all of it: the goal, the measure, the items that make 0.1.0 (the
  maintainer: when they are done, 0.1.0 is released), and what was decided not to do.

## 2026-12-05 — Pick's Features and Layers (PLAN-NODES 2.9); the help compiled on an 8.0 preview

- `PickAllFacts`: Mapsui's `GetMapInfo` already finds everything under the point - it renders each
  visible feature alone into a 1-pixel clip, keeps those that changed the pixel and reverses the list
  (decompiled `MapRenderer.GetMapInfo`). Measured order over two layers: `Upper:top, Lower:small,
  Lower:big` - topmost first across layers and within one. **A feature drawn by two styles comes back
  once per style** (a square with a `LabelStyle`: two records, one feature), so the node keeps each
  feature once.
- The outputs stay the same objects while the same features are under the point (VL compares by
  identity); 100 frames over the same two squares built them once. Both guards negative-tested:
  without the de-duplication the order test fails, without the hold both identity tests fail.
- `HowTo Pick what you clicked` has two squares that never overlap, so it could not show the new
  outputs; it is the maintainer's arranged patch and was left alone. The new `HowTo Pick everything
  under the pointer` puts Kyoto Station inside a ward on two layers. Seen in vvvv with the position
  fixed by a Vector2 box (scratch copies; the generator's `-FixedAt`): on the station Layer `Station`,
  Layers `Station, Ward`, Count 2; on the ward beside it `Ward`, 1; 0 errors. The first ward capture
  read 0 - the fixed point lay outside the ward, my coordinate, not the node.
- **`tools\Find-Vvvv.ps1` here picked the 8.0 preview** for `Compile-HelpPatches`, while Shoot-Patch
  and the GUI ran 7.4: every help compile this repository reported since the preview was installed
  (2026-11-15) was 8.0's. VL.Globe's copy had been capped below 8.0 on 2026-11-20 (the maintainer:
  stay on 7.x) and this one had not. Copied from VL.Globe; all 27 help patches compile on 7.4.

## 2026-12-05 — ImageLayer (PLAN-NODES 2.8): a picture over a place; Mapsui keeps every decoded copy

- `RasterRenderingFacts`: a 4 x 4 PNG, red over blue, as a `RasterFeature(MRaster(bytes, MRect))` with
  a `RasterStyle` in a `MemoryLayer` fills exactly its extent, north up, white outside.
- **Mapsui's `RasterStyle` keeps the decoded bitmap of every raster it drew** (`TileCache`, keyed by
  raster identity, trimmed to max(32, 3 x the rasters drawn this frame) - the decompiled
  `RasterStyle.RemovedUnusedBitmapsFromCache`). A new placement is a new raster, so a picture moved 100
  times kept 100 bitmaps in the test - not even 32, since trimming runs only for an iteration above 0.
  The node empties and disposes the cache on every new placement: 1 kept. **The first version of that
  test passed on the broken code**: its boxes lay outside the rendered viewport, so nothing was ever
  decoded. Found only by reverting the fix; the boxes now sit inside the view.
- **Seen in vvvv** (scratch copy of `HowTo Lay a picture over the map`, Enabled on): `plan.png` over
  Kyoto between Shichijo and Hachijo, north arrow up, the map through it at 0.8, Status
  `plan.png, 512 x 416 px, over x 135.752..135.764°, y 34.982..34.99°`, 0 errors. A variant with
  `missing.png` showed only `nothing drawn: C:` - the message began with the full path. It now names
  the file first (`missing.png does not exist in ...`), in `SymbolStyle (Image)` too, which shares the
  check; seen again in vvvv.
- The terms of the help's two services, read the same day (PLAN-NODES, "The services for 2.5 and
  2.6"): IGN Argentina allows free reuse under Ley 27.275; terrestris is free for testing and
  development, watermarked closer than about 1:25,000, and asks for a longer credit than the help
  gave - the WMS patch's Attribution box now carries it.

## 2026-12-05 — WMS (PLAN-NODES 2.6): a GetMap per tile; terrestris refuses one without STYLES

- BruTile 5.0.6's `WmscRequest` writes a tile's extent as BBOX over the schema the XYZ layer uses;
  `WmsTileFacts` asserts zoom 1's north-west tile is the north-west quarter in EPSG:3857 metres.
- **The first real request failed**: terrestris answered `missing parameters ['styles']`. WMS 1.1.1
  makes STYLES mandatory (it may be empty), and `WmscRequest` leaves it out when no style is named.
  The node passes one empty style then; with `&STYLES=` the same request for z12 x3638 y1612 came
  back `image/png`, 101,622 bytes, Taito and Sumida with Tokyo station at the bottom edge - looked
  at. `WmsLayerTests` holds it: without the empty style the STYLES test fails.
- **Seen in vvvv** (scratch copy of `HowTo Use a WMS service`, Enabled on): Tokyo with the graticule's
  139.8, 35.7 at Taito, terrestris's credit bottom right, Layers Built 1, 0 errors; 19 tiles in
  `ows.terrestris.de-cea93c56`. The Overview lists WMS; its wide node pushed its note right, as
  `SymbolStyle (Image)` and `LabelStyle` do.

## 2026-12-05 — ViewportInfo and LayerInfo threw on an unconnected Map, every frame

Seen while adding `TMS` and `SymbolStyle (Image)` to the Overview patch, which lists every node
unwired: vvvv's log had a NullReferenceException from `ViewportInfo` per frame. An exception stops
the frame at that node, so `LayerInfo` after it never ran; the test shows it throws the same. Both now
answer zeros / empty for a null map. `UnwiredStaticNodesTests` calls every static node (8) with
nothing connected; with the fix reverted it names both. After the fix: 0 ERROR or CRIT in the log.

## 2026-12-05 — TMS (PLAN-NODES 2.5): BruTile has no {-y}, but has a TMS axis; a cache key that was no URL

- **BruTile 5.0.6 does not read `{-y}`.** Its `BasicRequest` replaces `{x}` `{y}` `{z}` `{s}` `{k}`
  `{quadkey}` and nothing else (read with ilspycmd). `GlobalSphericalMercator(YAxis.TMS)` makes the
  schema count rows from the bottom, and then `{y}` receives that row: `TmsAxisFacts` asserts the
  tile looked at during the probe, z10 x345, row 616 from the top = 407 from the bottom.
- **Seen in vvvv** (a scratch copy of `HowTo Use a TMS service` with Enabled on, `Shoot-Patch`):
  IGN Argentina's map with Buenos Aires, Tigre and Olivos at the graticule's -58.5, -34.5, the
  institute's credit bottom right, Layers Built 1, no error in the log; 29 tiles written.
- **The first cache key was `"tms " + url`**, which is no URL, so `TileCache.Slug` found no host
  and the folder was `source-53cf9a9a` - correct and unreadable. Now `url + "#tms"`: the folder
  is `wms.ign.gob.ar-2105a090`, seen in the second run. `TmsLayerTests` holds both halves (apart
  from XYZ's folder, named after the host); removing the axis from the key fails it.

## 2026-12-05 — public TMS and WMS services for 2.5 and 2.6, probed; one false proof caught by looking

Chosen with the maintainer for the help patches and the tests (details and URLs: docs/PLAN-NODES.md,
"The services for 2.5 and 2.6"). Every candidate was asked once or twice, and every answer that
came back as a picture was **opened and looked at**:

- **IGN Argentina, Argenmap TMS** - zoom 10, x 345, TMS row 407 is Tigre / San Isidro / Olivos with
  Buenos Aires along the bottom edge: the right place, so `{-y}` is right. Its TileMap document says
  origin bottom-left, EPSG:3857. No official terms page found yet: check before release.
- **terrestris OSM-WMS** - a 400 x 300 GetMap over Tokyo is a correct map. Free, attribution required.
  terrestris's own TMS (`/osm/tms/1.0.0/`) holds one EPSG:4326 hiking layer only: not usable.
- **NASA GIBS WMS** - capabilities answer (2.6 MB); imagery, the alternative.
- **The false proof:** NYC's tile service returned the same bytes for a tile asked as XYZ and as TMS,
  which looked like a perfect test pair. The picture says "Map Tile Service has moved": every tile
  is that picture. Equal hashes proved only that both requests were refused alike.
- Dead: mundialis WMS (404), PDOK WMS (404; PDOK's WMTS tiles answer).
- Public Web Mercator TMS servers are rare now; JOSM's imagery index
  (`https://josm.openstreetmap.de/maps`, 1615 entries, filter `{-y}` and no key) is where to look.

2.7 (Shapefile) deferred by the maintainer the same day.

## 2026-12-05 — LabelStyle's halo, background and offset (PLAN-NODES 2.4)

Rendered in Mapsui first (`LabelRenderingFacts`, "HHHH" at 20 pt): a red halo pen inks 568 pixels at
width 2 and 1440 at width 6, none without; a blue `BackColor` fills 948; an absolute `Offset` (30, 40)
moves the text's centre by (30, 40) - pixels, **y down**. Through the node the default white halo is
drawn over the box around each letter, leaving 230 of those 948 blue: expected, recorded in the test.
Defaults keep the old look (white halo at 2, no box). Seen in vvvv: `HowTo Label your data` with a
yellow box and Offset (0, 30) drew both labels on yellow 30 px below their squares; 0 errors.

## 2026-12-05 — SymbolStyle (Image): a picture as a marker; SVG breaks inside vvvv (PLAN-NODES 2.3)

Measured in Mapsui first (`ImageSymbolFacts`): a PNG registered in `BitmapRegistry` is drawn centred
and upright on the point; `SymbolScale` 2 doubles it; `SymbolRotation` 180 turns it; a RELATIVE
`SymbolOffset` (0, 0.5) lifts it by half its height - y is up - so `BottomCenter` puts a pin's tip on
the place. Decompiled: `BitmapRegistry` is process-wide and each renderer's `SymbolCache` keeps every
decoded id forever, so the node registers a file once per (full path, write time) through Mapsui's own
key lookup: two files switched back and forth stay two ids (`Switching_between_two_files...`).
Bytes that are not a picture drew nothing and raised nothing in Mapsui; the node checks them with
`SKCodec` and Status says "cannot read". `RectangleAnchor`'s names are TopLeft..BottomCenter..
BottomRight - a guessed `Bottom` did not compile.

**SVG passed every test and threw inside vvvv**, on every frame, in the renderer:
`MissingMethodException: ExCSS.StylesheetParser..ctor(Boolean x7)` from `Mapsui.Utilities.SvgHelper`.
vvvv 7.4 ships `ExCSS.dll` 4.0.5.0 in its own folder; Mapsui 4.1.9 is built against 4.2.3.0, which the
test host loads. Assembly versions differ, and vvvv's copy wins - no test outside vvvv can show it.
The node refuses `.svg` with the reason on Status and registers bytes only (a string with `<svg` would
reach the SVG reader). Seen after the fix: the PNG pin on Kyoto Station, Status `pin.png, 24 x 36 px`;
an SVG variant showing the refusal; 0 errors in either log. A route for SVG later: rasterize through
vvvv's own SVG reader.

The first pack left `pin.png` out: the nuspec took `help\**\*.vl` and `Help.xml` only, with no
warning. The nuspec packs `*.png` from help\ now, and Test-VLPackage fails on any file under help\ that
no `<file>` glob takes (it named pin.png before the nuspec line went in).

## 2026-12-05 — VectorStyle's Line Dash, Line Cap, Line Join (PLAN-NODES 2.2)

Rendered in Mapsui 4.1.9 before any pin (`PenRenderingFacts`): a user-defined dash array {10, 10}
leaves gaps (150 of 280 px inked at width 4); square and round caps reach 10 px past the end of a
20 px line, butt 0; only a miter join inks the outer corner of a right angle. **Two guesses were
wrong and the tests said so:** the dash array is in LINE WIDTHS, not pixels (8 dash starts in 280 px
at width 2, 2 at width 8 - MapLibre's convention), and Mapsui's `Pen` defaults to a ROUND join, not
Miter - shipping Miter would have sharpened every existing outline. An odd dash list repeats (SVG's
rule); an all-zero or negative one draws solid rather than nothing. Seen in vvvv: `HowTo Draw your
own shapes` with Line Dash 3, 2 drew the square's outline dashed, 0 errors. That capture also found
a Float32 spread IOBox written as `<Item>`s loading as one value 32 (docs/VL-PATCH-XML.md).

## 2026-12-05 — StyleByValue's Colors: a ramp through any number of colours (PLAN-NODES 2.1)

Mapsui 4.1.9's `GradientTheme.FillColorBlend` was rendered before a pin was written: red / green /
blue at 0, 0.5, 1 drew `#ff0000`, `#008000` (Mapsui's Green), `#0000ff` at values 0, 50, 100. Through
the node, colours are evenly spaced from Min to Max: 25 drew `#7d8200`, half way from red to green.
Fewer than two colours leave the two styles' fills to blend as before; the line colour and width
always blend between the styles. A new spread with the same colours every frame builds one theme
(compared by content). Seen in vvvv: `HowTo Style by a value` with cream / orange / dark red drew
the four squares cream, light orange, dark orange, dark red; 0 errors in the log.

## 2026-12-05 — the nodes brought to the family's shape (docs/PLAN-NODES.md phase 1)

The maintainer found `Graticule`, a layer, without an `Enabled` pin; the review that followed
compared all 33 nodes with the `vvvv-node-design` skill and with VL.Globe. What was measured:

- **`NodeShapeTests` reported 39 problems on the old code** and none after: `Enabled` not the last
  input on 6 nodes, missing on 2 layers; `Opacity` on no layer; `Trigger` not last on 2; `Status`
  first on `TileCache`; X/Y pairs on 7 pointer nodes; `CenterOn` / `ZoomToLevel` static.
  **Its first version found none of the layer problems**: the test file aliased Mapsui's `ILayer` as
  `MapsuiLayer`, and VL.Mapsui has an internal type of that name, which C# resolves before a
  file-level alias - so the check compared against the wrong type and passed. `The_scan_sees_every_node`
  (32 C# nodes) would not have caught that; reading the report for the expected findings did.
- **`Layer.Opacity` is honoured by Mapsui 4.1.9's Skia renderer**: a black square over white, centre
  pixel red 0 / 128 / 255 at opacity 1 / 0.5 / 0 (`OpacityRenderingFacts`).
- **A Trigger on the first frame moved nothing, seen in vvvv**: `HowTo Set the view` with both Bangs
  set to fire at once opened on the Initial view (zoom 5 over 139.7, 35.68; 0 pixels differ from the
  baseline). `MapsuiLayer.Render` runs `Map.Home` - the Initial pins - the first time the map is drawn
  with a size, and that overwrote the move; the static `CenterOn` had hidden it by applying every
  frame. `ViewTrigger` holds an edge until `HomeIsCalledOnce`. After it: the window opened at
  140.85, 36.25, zoom 9 (3717 pixels differ). `ZoomToLayer(s)` had the same flaw and use it too.
  `A_trigger_on_the_first_frame_survives_the_maps_first_view` goes red without the `HomeIsCalledOnce`
  condition.
- Seen in vvvv with scratch copies (`vvvv-dev\tools\Shoot-Patch.ps1`, which needed `-Log` on this
  repository's launcher): `MapWindow`'s Title reached the window ("Title Test 1205"); `Graticule`
  with Enabled off drew none of its lines (2817 pixels lighter); `HowTo Convert screen and world`
  read `Position` 442, 260.5 for the map's centre in an 884 x 521 view, MouseState's Position
  wired straight into ScreenToWorld. Not driven in vvvv: a real mouse on Pick, Click, Drag.
- Help migrated by a script (12 patches, every anchor matched once, 5 `Vector (Split)` removed),
  then Test-VLPatch, Test-VLPackage and Compile-HelpPatches (22 of 22, every process node in
  Create) passed; MapWindow's links checked in the decompiled `VL.Mapsui.0.0.6-alpha.vl.dll`.

## 2026-11-15 — the map answers the mouse by default; the nodes are the override. A default basemap was built and withdrawn

The maintainer's observation, the same day as the SRID work: the package had been built as parts,
and people want an engine - "放一个 render 就直接加 layer", add data, override when needed. Counted
here: a map that stands still is 6 nodes, one that pans and zooms is 14 (`Console`, `Group`,
`MouseState`, `Vector (Split)`, `Drag`, `FrameDifference`, `ZoomByWheel`, `ZoomIn`, `ZoomOut` on
top). Surveyed: MapLibre / Mapbox GL (`scrollZoom`, `dragPan` on unless `interactive: false`),
OpenLayers (nine default interactions unless `interactions` is passed), deck.gl (`controller:
true`), and in vvvv itself `SceneWindow`'s `Enable Default Camera` and `Camera [Skia]`, whose
tooltip reads "Pan: Right drag, Zoom: Mouse wheel". `docs/RULES.md` had this down as an undecided
tension since 2026-09-24. Decided: default on, left button, with ways out.

**What was built.**

- `MapsuiLayer.Notify` had returned false for everything since 2026-08. It now hands mouse
  notifications to `MapInteraction`: left press starts a drag (a widget gets the press first), move
  pans through `Navigator.Drag`, release or a lost mouse ends it with one discrete refresh, each
  wheel notification is one zoom step by its sign. Nothing is marked handled, so a `Console` in
  the same `Group` still hears the mouse and `Pick` keeps working.
- `ToSkiaLayer` gained `Interactive` (default on).
- **The nodes step the default aside.** `Drag`, `DragBetween`, `ZoomByWheel` and `Click` stamp the
  map every frame they run; the built-in gesture of that kind is skipped while the stamp is younger
  than 250 ms. Without this every patch made against 0.0.1 and 0.0.2 - where those nodes were the
  only way - would pan twice per drag: 4 help patches here and 10 units in VL.Overworld wire them.
- **Built, measured, then withdrawn the same day:** `Map` with `Layers` unconnected built its own
  `OpenStreetMap` node, enabled, with the default cache. It worked (the probe below ran on it). The
  flaw was in the rule, not the code: the basemap vanished the moment data was connected. The
  alternatives were surveyed - ArcGIS (`basemap` beside `layers`), Leaflet's layer control (base
  layers exclusive, overlays not) and deck.gl (the basemap is another library) separate basemap
  from data; OpenLayers, MapLibre and Mapsui itself keep one ordered stack so data can sit between
  roads and labels - and the maintainer chose the single stack: **OpenStreetMap is a layer the
  patch adds, like any other, and there is no default basemap.** `MapNode` and the navigation
  tests are back to what they were.

**What the tests found.** `TileCache.Stats` kept its two-second memo in a plain static
`Dictionary`. With several maps now reaching the default cache folder (and xunit running classes in
parallel) it threw "a concurrent update was performed on this collection" once in the first two
runs, while the default basemap existed. It is a `ConcurrentDictionary` now, and stays one.

280 tests (262 + 18, `InteractionTests`). Negative-tested: with the stamp check returning false,
the three step-aside tests fail.

**Seen in vvvv 7.4 the same day**, with the real mouse (a script moving the cursor and pressing
the button over the renderer; launcher, own pid, closed each time). `build.ps1`, `pack.ps1`,
`Compile-HelpPatches` 20 of 20, `Test-VLPackage` green first.

- A probe of three nodes, `Map` (nothing connected, on the default basemap that existed that
  afternoon) → `ToSkiaLayer` (Diagnostics) → `Renderer`:
  Kyoto on OpenStreetMap, `© OpenStreetMap contributors` bottom right, overlay `layers 1 -
  OpenStreetMap enabled=True`, `cache on`. A left drag of 150, 60 pixels moved the centre from
  15114706.78, 4162691.33 to 15111840.39, 4163845.05 - 2866.4 m west at 19.1093 m/px is exactly 150
  pixels. Two wheel notches forward took the resolution from 19.1093 to 4.7773, two steps in. The
  overlay still read `switch #1`: one layer set for the whole session, nothing rebuilt. 8 TCP
  connections after 40 s and 8 at the end.
- `HowTo Drive the map with the mouse`, which wires its own `Drag`: a drag of 200 pixels moved the
  140 E meridian from x = 457 to x = 655. Once, not twice. (The parallels also shifted 10 px with
  no vertical drag asked for; not explained, not pursued.)
- `Explanation Overview of available nodes`, whose `Map` has nothing connected and is not drawn:
  0 TCP connections after 35 s, the same as the tile-less patch above. (With the default basemap
  gone this is no longer a question, but it was the answer: an undrawn map fetched nothing.)

Still owed: the help. `HowTo Show a map` and `HowTo Drive the map with the mouse` teach the
fourteen-node way as the only way, and no patch shows `Interactive`. Not tested: a widget press
through the built-in route in vvvv (unit level only for the routing, none for a real button), a
touchpad, and a map drawn into part of a window.

### The same evening: `Enabled` is on by default

With the default basemap withdrawn, the door was the `Enabled` switch again: the smallest map that
shows anything was a tile layer plus a toggle someone had to find. The maintainer reversed "off by
default on anything that fetches" for `OpenStreetMap` and `XYZ`. What the rule protected is kept by
other means and stated in `docs/RULES.md` rule 10: one tile source per node, only drawn tiles, a
week's disk cache, the User-Agent. This package's help patches keep their toggles, wired and off -
every one of them wires `Enabled` (scanned, here and in VL.Overworld: the only unwired tile layers
are the two in the Overview, which are not drawn) - so reading help still fetches nothing.

No test depended on the old default. One went red once anyway:
`A_hundred_frames_with_unchanged_inputs_build_one_layer` built TWO layers in one run of two.
`TileCache.Default()` was `_default ??= Create(...)`, and the default cache is compared by
reference as part of a layer's rebuild identity - two test classes racing through it each got
their own instance, and the node saw "a different cache" on the next frame. It is a thread-safe
`Lazy` now; eight consecutive runs green. Neither this nor the dictionary above could happen in a
patch, which runs on one thread, but a test that fails one run in two is not a test.

283 tests. **Seen in vvvv 7.4:** five nodes with nothing wired to `Enabled` or to the mouse -
`OpenStreetMap` → `Cons` → `Map` → `ToSkiaLayer` → `Renderer` - draw Kyoto with its credit; a left
drag of 150, 60 pixels moved the centre from the initial 15112968, 4161965 to 15110101.45,
4163111.73, which is 150 and 60 pixels at 19.1093 m/px; two wheel notches gave 4.7773. 0 TCP
connections after 40 s (the view was in the disk cache from the afternoon), 6 after moving. The
Overview: 0 connections after 30 s. `Compile-HelpPatches` 20 of 20, `Test-VLPatch`,
`Test-VLPackage` green. (The afternoon's probe had started 91 and 38 pixels off its initial
centre; this one started on it. Not explained - a hand on the mouse is the likeliest cause.)

### And `MapWindow`: the package's first patched node

Asked whether to wrap everything in one node "like SceneRender". Read first: VL.Skia's `Renderer`
is itself a VL patch around `SkiaRendererNode`, with `Bounds` and `Bound to Document` on its
Create fragment; VL.Stride's `SceneWindow` is the same shape with `Camera` + `Enable Default
Camera`, and `SceneTexture` is "the same but returns a texture". Skia's `Renderer (OffScreen)`
returns an IMAGE - so the twin a patch can keep building UI on is not an off-screen window but the
LAYER, which `Map` → `ToSkiaLayer` already is. Hence three forms, not two new nodes: `MapWindow`,
the layer form, the Navigate nodes.

`MapWindow` is a process definition in `VL.Mapsui.vl` (the root `Canvas` is no longer
self-closed): `Map` → `ToSkiaLayer` → `Renderer` (title `Map`), Update pins `Layers`
(`Sequence<ILayer>`), the three `Initial` pins and `Interactive`, optional Create pins `Bounds` and
`Bound to Document`, output `Map`. Every pin typed, per the family's subpatch recipe
(vl-overworld `docs/SUBPATCHES.md`). **No Overlay pin**: surveyed (corner slots in MapLibre,
deck.gl, ArcGIS `view.ui.add`, Google's control positions; OpenLayers' `stopEvent`; Unity's three
canvas modes; Stride's optional, hidden `Additional Scene Renderers`) and left out by the
maintainer - UI over the map is what the layer form and Skia's `Group` are for.

Generated C# of a probe: `MapWindow_P.Create(Node_Context, Bounds_In, Bound_to_Document_In)` in the
caller's `__Create__`, `MapWindow_11.Update(Layers_In: ..., Interactive_In: ...)` in `Update`, the
`Map` output feeding `ViewportInfo`. **Seen in vvvv 7.4:** `OpenStreetMap` → `Cons` → `MapWindow`
opens a window titled `Map` over Kyoto with its credit; the same scripted drag and two wheel
notches end on the same street grid as the five-node probe. `HowTo Open a map window` (new, first
in Help.xml) opened and photographed. `Test-VLPatch` 33 of 33 on F1, `Compile-HelpPatches` 21 of
21, `Test-VLPackage` green. `HowTo Show a map` and `HowTo Drive the map with the mouse` had three
sentences changed (text only): the first is "the parts MapWindow is made of", the second no longer
says "nothing in VL.Mapsui decides what the mouse means".

Not verified: a Skia or ImGui control drawn over the map keeping its own clicks (unit level only);
`MapWindow`'s optional `Bounds` pin; two `MapWindow`s in one patch.

### UI drawn over the map: the claim was wrong, and one wire fixes it

The interaction code skipped "a press something else already handled" and the notes above called
that the protection for a control drawn over the map. Verified in vvvv instead of believed, with a
shipped ImGui help patch (`Explanation Binding a Data to UI`: a float slider) grouped OVER
`OpenStreetMap` → `Map` → `ToSkiaLayer` in one Renderer, and the real mouse:

| | slider | map centre |
|---|---|---|
| drag starting on the slider | 0.500 → 0.769 | 15112967.84, 4161965.18 → **15110101.45, 4163111.73** - panned by the whole drag |
| the same, with `IsAnyItemHovered` → `NOT` → `Interactive` | 0.500 → 0.769 | unchanged |
| drag on open map, same wiring | 0.500 | → 15110101.45, 4163111.73 |

Why, read from VL.StandardLibs' source: `Group.Notify` asks `Input 2` first and returns at once if
it says true, otherwise the lower input; VL.ImGui's `ToSkiaLayer.Notify` feeds ImGui and returns
false unless one of its own inner Skia layers says true - it never consults `WantCaptureMouse`;
and `SkiaRenderer.OnNotification` does `n.Handled = Input.Notify(...)`, so `Handled` is written
after every layer has already been asked. The check on `Handled` in `MapInteraction` therefore
never fires in a Skia Renderer. It stays (harmless, right for a host that sets it); the comments,
the test's name and CLAUDE.md now say what is true.

The cure is not ours to build in: the map cannot see into ImGui, and vvvv's answer is ImGui's own
query nodes. That is the use the `Interactive` pin turned out to have. An ordinary Skia layer that
returns true from `Notify` already keeps its events - `Group` never passes them down.

Not done: a help patch showing it. Not tested: `IsWindowHovered` (true everywhere while ImGui's
fullscreen window is on, by its own help's note), a control that becomes active without being
hovered first, touch.

### The help follows: MapWindow is the host, and a lesson on UI over the map

The maintainer asked for the help to be brought up to date in bulk. Surveyed first (a script over
all 21 patches: nodes, what feeds `ToSkiaLayer` and the `Renderer`, which notes mention the host or
the mouse), then:

- **Nine hosts converted in place** to `MapWindow`: `Cache tiles`, `Draw a geometry`, `Draw geometry
  in another CRS`, `Draw your own shapes`, `Label your data`, `Stack several layers`, `Style by a
  value`, `Style mixed geometry`, `Use any tile service`. The converter refuses anything but the
  plain chain (one consumer of `Map.Result`, one of `ToSkiaLayer.Result`, no other link touching
  either node, no setting on `ToSkiaLayer`), keeps the window's `Bounds`, then checks the XML
  parse, id uniqueness and dangling link ends. 352 lines went, 48 came.
- It refused one for a reason of its own making: **`HowTo Draw geometry in another CRS` had bare LF
  line endings** - 372 of them, since the `sed -i` that pinned its dependency that morning. Every
  other `.vl` here is CRLF. Restored, then converted. A scan now shows no bare LF in any patch.
- `Explanation Overview`: `MapWindow` first under "Mapsui - the map itself" (the four nodes below
  it moved down 44 px), and the opening sentence names both forms.
- Six sentences corrected in `Show a map` (a stray "' job" left by the earlier edit), `Add widgets`
  (the buttons work by themselves; `Click` is for a patch that owns the mouse), `Set the view` and
  `Show a layer only at some zooms` (a Navigate node wired every frame pins the view against the
  mouse as well).
- **New `HowTo Put UI over the map`**: `Graticule` → `Map` → `ToSkiaLayer` grouped under an ImGui
  region with a slider; `IsAnyItemHovered` → `NOT` → `Interactive`. `Test-VLPackage` now lets a
  help patch name `VL.ImGui` / `VL.ImGui.Skia`, which ship inside vvvv as VL.Skia does.

Checked: `Test-VLPatch` 23 documents, 33 of 33 on F1; `Compile-HelpPatches` 22 of 22;
`Test-VLPackage`; generated C# of the new patch read. **In vvvv 7.4:** `Style by a value` after
conversion - a window titled `Map`, the four squares on the ramp, its layout untouched; the
Overview opens; in `Put UI over the map`, dragging the slider took it from 0.000 to 0.509 with the
139.5 E meridian still at x = 304, and dragging open map by 200 px took that meridian to x = 504
with the slider still at 0.000.

Not opened in vvvv after conversion: the other eight converted patches (compiled only). Not
changed: `HowTo Draw many features`, whose `Drag` / `ZoomByWheel` chain is there only to move
around and is redundant now - it is the maintainer's own patch. The four patches with Navigate
nodes in the chain and the four that read the window's mouse keep the layer form on purpose.

### The map presses its own widgets - seen in vvvv with the real mouse

A scratch patch: `Graticule` → `Cons` → `MapWindow`, and `MapWindow.Map` → `ZoomButtons` →
`ScaleBar`, with no `Click` node. Both widgets are drawn, so a widget node works off `MapWindow`'s
`Map` output. Left press on `+` followed by a drag of 150 x 60 px: the map zoomed one level (a
degree went from 182 px to 364 px, the 20 km bar doubled) and did **not** pan - the 140 E meridian
went from x = 504 to x = 559, where zooming about the centre puts it (558); a pan on top would
have put it near 708. 0 TCP connections throughout.

---

## 2026-11-15 — the layers read the SRID: 3857 is drawn as it is, anything else is refused by name

VL.PROJ went up on 2026-11-14, and with it and `SetSRID` a patch can hold geometry that is not
longitude and latitude. Nothing under `src\` read `SRID` (grep: no match), so a geometry on the
Dutch grid wired straight into `Geometry` or `FeatureLayer` was projected as if 85065 were a
longitude. Not measured in vvvv what that drew; read from the code, it could only be nothing or
nonsense, and no pin said why.

Now, per geometry: SRID 0 (or -1) and 4326 are projected as before; 3857 is copied without
projecting; any other SRID is left off the layer and `Status` reads, for example, `4 features, but
3 of them are in EPSG:2263, EPSG:28992 and NOT drawn. The map takes longitude and latitude (SRID
4326 or 0) or EPSG:3857. Reproject to 4326 first.` When nothing is left to draw the node gives no
layer, as it does for no features. `Geometry` gained a `Status` output for this (it had none:
the only warnings were about styles, and it builds its own). Nothing is reprojected here and
VL.PROJ is not a dependency.

Three things that would have been wrong without a test each:

- **`EqualsExact` does not compare the SRID.** The same two numbers are a different place in 4326
  and in 3857, so changing only the SRID would have kept the old shape on screen. The layer keeps
  the SRIDs it was built from as integers, beside the features - integers, because a geometry is
  mutable and an SRID set in place on an object the layer already holds compares equal to itself.
- **`Copy()` carries the SRID across**, so the internal mercator copy of a 4326 geometry was
  labelled 4326, and `Pick` handed back whatever label the input had: 0 for most data, and for a
  3857 input it would have been degrees labelled 3857. The mercator copy is now labelled 3857 and
  what `Pick` returns is labelled 4326. That is a change for unlabelled input (0 became 4326); it
  is what the coordinates are, and VL.PROJ's `Reproject` refuses 0.
- A foreign-CRS feature arriving as a new object every frame builds nothing, a hundred frames
  running.

261 tests (245 + 16, `SridTests`). Negative-tested: with `CanDraw` returning true and
`IsWebMercator` false, 10 of the 16 fail. `build.ps1`, `pack.ps1`, `Compile-HelpPatches` (19 of 19,
every process node in Create) and `Test-VLPackage` pass.

### Later the same day: the help, and a hole the help would have fallen into

Writing the patch found what the tests had not: **`Geometry` itself did not notice an SRID that
changed under the same coordinates.** It keeps its features while the geometry set compares equal,
`SequenceEqual` on NTS geometry is `EqualsExact`, and that ignores the SRID - so `FeatureLayer` was
handed the same feature objects and had nothing to compare. The first tests changed the coordinates
together with the SRID and passed. Typing another number into `SetSRID` in a patch is exactly the
other case. The node now compares the SRIDs beside the geometries; one more test, 262.

- `HowTo Draw a geometry` (the F1 page of `Geometry`): a `Status` readout under the new pin, in the
  arrangement the maintainer gave `HowTo Draw your own shapes` (Status under the right pin, Layers
  Built under the middle one); everything below moved down 40 px, nothing else touched.
- **New: `HowTo Draw geometry in another CRS`**, three cells - 4326, 3857, 28992 - each with its
  own WKT, `SetSRID`, layer and `Status`. No VL.PROJ in it, so it may live here.
- `SetSRID` arrived in VL.NetTopologySuite 0.0.7, so the nuspec and all 11 patches that name the
  package now ask for **0.0.8-alpha** (was 0.0.6-alpha).

**Seen in vvvv 7.4** (launcher, own pid, closed each time, Normalize after): the 4326 square and the
3857 square stand side by side on the same parallels between 34.98 and 34.99, which a
double-projected or unprojected 3857 square could not do; the third cell draws nothing and its
readout says `1 feature, but 1 of them is in EPSG:28992 and NOT drawn. ...`; `Draw a geometry` reads
`1 feature` and Layers Built 1. `Compile-HelpPatches` 20 of 20, generated C# read: `SetSRID` takes
both pads, each `Status` reaches its pad. `Test-VLPatch` (32 of 32 on F1) and `Test-VLPackage` pass.
A readout whose stringtype is `Comment` wraps a long sentence; the editor draws no label for it.
Not done: typing a different SRID into a box by hand, in vvvv.

---

## 2026-10-18 — node documentation is a tooltip, so it is now written as one

vvvv shows every public member's `///` on hover and in the NodeBrowser. Ours carried the design
rationale: remarks median 494 characters, maximum 3,549 (`SymbolStyle`), where VL.CoreLib's median
is 50. Seen on a hover in the sibling: `<see cref>` renders as nothing, `<para>`s run together, a
source line break is a screen line break. `NodeDocsTests` (copied from VL.NetTopologySuite.GeoJSON,
anchor `MapNode`) went red with **104** findings on the old docs, then green after 71 members'
docs were rewritten: one-line summaries, one or two short remarks, a line per pin. The rationale was
moved, not deleted, into `//` comments above each `///` block; a diff of the source shows only
comment lines changed, and the generated `VL.Mapsui.xml` still documents the same 190 members.
245 tests green, Test-VLPackage and Test-VLPatch green. build.ps1, pack.ps1 and
Compile-HelpPatches were NOT run: a vvvv this session did not start (PID 13080) was running and
both scripts refuse. No `.vl` names a doc comment, so no help patch is affected.

---

## 2026-10-17 — every source file renamed after the type it holds; the node descriptions did not move

Files had been named after what they first held: `LayerNodes.cs` held only `OpenStreetMap`,
`MapNodes.cs` only `DiagnosticsLayer`, and the maintainer, reading the code for the first time,
could not find a node from its name. Now one top-level type per file and the file is named after
the type — StyleCop SA1649/SA1402, what VL.TPL.Dataflow and VL.Video do, and how VL.NetTopologySuite
names its static per-category classes. Sources and the full node → class → file table:
docs/ARCHITECTURE.md, "Where each node lives". 22 files became 42; one class renamed, `MapNodes` →
`DebugNodes`; no folders, because here the namespace is the category.

How it could have gone wrong without a build error: a `///` block left behind at a cut is a node
that loses its description in the NodeBrowser, and the compiler does not care. So the generated
`VL.Mapsui.xml` was compared against a build of the commit before: 190 members both sides, none
missing, and the only text that changed was the intended fix of a stray `每` that had been sitting
in VectorStyle's remarks ("A new style每 frame"). Then build, 244 tests, pack, Test-VLPackage,
Test-VLPatch (32 of 32 on F1) and Compile-HelpPatches (19 of 19, `DiagnosticsLayer` resolving as
`DebugNodes.DiagnosticsLayer(`) — all green. No `.vl` names a class or a file, which was checked
first, so no help patch was touched.

---

## 2026-09-26 — the README's install path, walked by the maintainer in vvvv 7.4

The one check no script here can make: the maintainer followed the README's "Install and your first
map" in vvvv gamma 7.4 against the published package — `nuget install VL.Mapsui -pre` in the
command line, the Help Browser, a patch of their own referencing it through Dependencies — and
reported "可以用": it works. Not tried: Packman in the vvvv 8.0 previews (not installed here), so the
README still says so.

## 2026-09-26 — VL.Mapsui 0.0.1-alpha is on nuget.org

Uploaded in the browser by the maintainer (way A), the day VL.NetTopologySuite went up.
https://www.nuget.org/packages/VL.Mapsui/0.0.1-alpha

| check | result |
|---|---|
| flat container | lists `0.0.1-alpha`, nothing else |
| published nupkg vs `dist\feed\VL.Mapsui.0.0.1-alpha.nupkg` (packed from `3a1ac54`) | every file identical; nuget.org's adds only `.signature.p7s` (211,648 B vs 198,564 B) — so the maintainer uploaded the last pack, EARLY notice included |
| `Test-Install.ps1 -Published -Version 0.0.1-alpha` (new switch: no local feed at all, no cache) | VL.Mapsui **and** VL.NetTopologySuite arrived signed from nuget.org, 34 packages, 19 of 19 help patches compile from the install |

**A bug in the new switch, caught by the next run.** `$sources = if (...) { @() } else { @($feed) }`
unrolls a one-element array into a string, so the following `+=` concatenated three sources into one
nonexistent path. The `-Published` run passed only because it had a single source; the default run
right after failed with "不支持给定路径的格式". Declared `[string[]]`; both modes re-run green.

**Working version bumped to `0.0.2-alpha`** the same hour: nuspec (with a comment saying why, as
VL.NetTopologySuite's has), `LayerNodes.UserAgent`, and the dependency on VL.NetTopologySuite, which
follows its working version `0.0.2-alpha`. Consequence: until that is published, a working-copy
install resolves VL.NetTopologySuite from the sibling's `dist\feed`, and `-FromNuGetOrg` fails by
design — the next release again goes NTS first.

Left to the maintainer: the tag `v0.0.1-alpha` on `3a1ac54`, and a GitHub release on it.

## 2026-09-26 — Mapsui draws the credit by itself; the Attribution node is removed

**The user, in vvvv:** "I enabled OSM in the patch and saw the attribution bottom right, but it also
shows without the Attribution node, and changing the Attribution node's pins changes nothing on the
map." Both true. My fix an hour earlier — adding `Attribution` to three patches — rested on a
premise I had reasoned and never measured: that `Map.Widgets` starts empty and only that node fills
it.

Measured, in order:

| check | result |
|---|---|
| `new Mapsui.Map()`, then an OSM tile layer added (PowerShell, Mapsui 4.1.9 net6.0) | `Widgets.Count` 0 and 0; layer attribution `© OpenStreetMap contributors`, url `…/copyright` |
| `Mapsui.Rendering.Skia.dll` metadata | references `get_Attribution` — the renderer reads layers' credits |
| offscreen render, 400×300, **no widgets**, layer with a credit | TL 0, TR 0, BL 0, **BR 631** px |
| same, layer without a credit | 0 everywhere |
| + our `Hyperlink`, `Enabled = false` | BR 631 — unchanged: switching the node off hides nothing |
| + our `Hyperlink` at top left | TL 631, BR 631 — a second copy, the renderer's stays |

So **`MapRenderer` prints every layer's `Attribution` bottom right on its own.** The node drew the
same text in the same corner, invisible on top of the real one — which is also what was "confirmed
on screen" on 2026-08-14: that credit was the renderer's. `AttributionRenderingFacts` keeps the
measurement as two tests.

Done, on the user's decision: the three patches restored byte-for-byte to before the insertion
(`git checkout a61225e~1`); the node removed (33 → 32; `WidgetNodes.cs`, two widget tests replaced
by the rendering facts, 244 tests); `HowTo Add widgets to the map` edited in place — node, readout
and four links out, `ScaleBar → ZoomButtons` reconnected, heading and three notes rewritten, nothing
moved; the Explanation regenerated (its last change was the generator's); the validator tables
(32 of 32, 22 process nodes). The credit a user sees comes from the layer: OSM's is built in, and
`XYZ`'s `Attribution` pin reaches `layer.Attribution` (`XyzLayerTests`), which the renderer prints.

**What went wrong in method, not just in fact.** The rule in this repository — name the mechanism by
which a green result could have gone red — was skipped: the compile proved the node resolved and
the chain was wired, and the one check that could have failed (switch the node off, look at the
map) was deferred as "verified 2026-08-14". It was the same look, and it would have shown the credit
still there.

## 2026-09-26 — facts checked against their sources before the release

The user asked for every claim in the README, the licences and the attributions to be checked.
Checked against the primary source each time, not against our own earlier text:

| claim | source | result |
|---|---|---|
| Mapsui, Mapsui.Tiling, Mapsui.Rendering.Skia are MIT | their nuspecs (4.1.9) | ✅ |
| NetTopologySuite, NetTopologySuite.Features are BSD-3-Clause | their nuspecs (2.6.0, 2.1.0) | ✅ |
| BruTile (via Mapsui.Tiling `[5.0.6, 6.0.0)`) | its `license.txt` | Apache-2.0 — **was missing from the README**, added |
| Mapsui 5 needs SkiaSharp 3; vvvv ships 2.88 | Mapsui.Rendering.Skia 5.1.0 nuspec: SkiaSharp 3.119.2; vvvv 7.4's `SkiaSharp.dll`: file 2.88.8, assembly 2.88.0.0 | ✅ |
| VL.GIS 0.2.0-alpha declares BruTile 6 | its nuspec on nuget.org | ✅ `BruTile 6.0.0` |
| install via Quad menu → Manage Nugets → Commandline, `-pre` | the Gray Book, *Managing NuGets* | ✅ — and it adds that installing does **not** reference the package; the Dependencies menu does. **Added to the README** |
| OSM: cache 7 days, User-Agent, no bulk download | operations.osmfoundation.org/policies/tiles | ✅, but `TileCache.cs` quoted an **older wording**; replaced with today's |
| OSM: attribution | same | "Show OpenStreetMap licence attribution clearly on the map" — ~~three help patches drew tiles with no credit~~ **wrong: Mapsui draws it by itself; see the entry above** |
| OpenTopoMap credit and licence | opentopomap.org/about | CC-BY-SA; our English credit line matches their German one |
| API keys 30 days, old keys end 2026-11-01 | .NET Blog, 2026-08-03 | ✅ — cited directly in RELEASE.md now, not via VL.NetTopologySuite |
| "a session is a few megabytes" | our own measurement | replaced by the measured figure: 16 tiles, 736 KB |
| ARCHITECTURE: "VL.GIS" as the geometry source | — | retired; now VL.NetTopologySuite / VL.GeoJSON |

**The three patches — withdrawn the same day, see the entry above: the credit was never missing.** `HowTo Show a map`, `HowTo Cache tiles` and `HowTo Use any tile service`
each wired `Map → ToSkiaLayer` directly, so switching Enabled on drew OSM or OpenTopoMap tiles with
no credit anywhere — `Map.Widgets` starts empty and only the `Attribution` node fills it. Inserted
in place, `Map → Attribution → ToSkiaLayer`, defaults unwired (Enabled on, bottom right — the corner
OSM's policy names). Where the user's layout had no room, ToSkiaLayer and Renderer moved down 60;
nothing else moved. Verified: IDs legal and unique, XML parses, `Test-VLPatch` (108 Low flags, was
105), `vvvvc` with the call chain read from the C# (`Attribution.Update(map: <Map result>)` feeding
`ToSkiaLayer.Update(map: …)`, all three built in Create), `Test-Install -FromNuGetOrg` 19 of 19,
editor photographed in vvvv. Not verified here: the credit text on screen with tiles switched on —
that was seen for the same node in `HowTo Add widgets to the map` (2026-08-14 widget entry).

## 2026-09-26 — VL.NetTopologySuite is on nuget.org; what its release taught, and a false green here

VL.NetTopologySuite `0.0.1-alpha` was uploaded in the browser by the maintainer on 2026-09-26
(flat container lists it; `VL.Mapsui` still 404). Its repository was read for what this one lacked:

| NTS had | here | done |
|---|---|---|
| `<readme>docs\README.md</readme>` — the nuget.org page and the upload's Preview | missing | added |
| description opening `EARLY - not ready for real work yet.` | EARLY at the end | moved to the first line |
| release notes dated, with counts | one line | rewritten in that shape |
| `LICENSE` at the root | missing (nuspec said MIT) | added |
| `.gitattributes` pinning `.vl` bytes | missing | added, as `-text`: our 20 `.vl` are CRLF in the index, and NTS's `text eol=crlf` would have renormalized every one |
| `docs\RELEASE.md` — the checklist, the three ways to publish | a CLAUDE.md section | `docs\RELEASE.md` written; CLAUDE.md keeps the rules |
| ships ARCHITECTURE + ROADMAP | shipped NOTES.md — this file, with a machine path in it | ships ARCHITECTURE + MAPSUI-SURFACE |

New facts taken from its RELEASE.md, which quotes the sources: nuget.org API keys are 30 days at
most since 2026-08-17, every older key stops working on 2026-11-01, and browser upload needs no key
— so way A for the first release, Trusted Publishing for the next.

**A false green, caught the same hour.** `Test-Install.ps1` passed with "VL.NetTopologySuite came
along", and the installed folder was `VL.NetTopologySuite.0.0.1-alpha` — the right version, and the
sibling feed holds only `0.0.2-alpha`, so it looked like proof that nuget.org served it. It was not:

| | nuget.org's nupkg | what was installed |
|---|---|---|
| size | 138,710 B | 125,625 B |
| `lib\net8.0\VL.NetTopologySuite.dll` sha256 | `ca0c903b…` | `ca0c903b…` |
| `.signature.p7s` | present | **absent** |
| origin | — | `%USERPROFILE%\.nuget\packages\vl.nettopologysuite\0.0.1-alpha\.nupkg.metadata`: `"source": "D:\\2026_Projects\\vl-nettopologysuite\\dist\\feed"`, dated 2026-09-25 23:52 — before the upload |

nuget.exe read the global packages folder before any source. The mechanism by which the check could
have gone red — a dependency nuget.org does not serve — was never exercised, because the cache
answered first. `Test-Install.ps1 -FromNuGetOrg` now drops the sibling feed, passes `-NoHttpCache
-DirectDownload`, demands an empty output folder, and fails any `VL.*` dependency without nuget.org's
repository signature. Run that way: VL.NetTopologySuite arrived **signed**, 34 packages, 19 of 19
help patches compile from the install. The unsigned local copy above is the negative case.

## 2026-09-25 — release preparation for 0.0.1-alpha: what was checked, and what was stale

The user decided to prepare the first release, an early preview. Measured before writing anything:

| check | result |
|---|---|
| `dotnet test` | 244 passed |
| `Compile-HelpPatches.ps1` | 19 of 19, 23 process nodes all in `Create` |
| `Test-VLPatch.ps1` | 20 documents valid, 33 of 33 nodes on F1, 105 Low flags |
| `Test-VLPackage.ps1` | pass, no stray tiles, every help patch pinned `0.0.0` |
| `Test-Install.ps1` | all six dependencies arrive (34 packages), 19 of 19 compile **from the installed package** |
| vvvv GUI | all 19 opened, editor photographed maximized, renderer photographed; no clipped or overlapping note |

`Test-Install` resolved VL.NetTopologySuite from the sibling's **local** feed. On nuget.org it does
not exist yet, so the same install would fail there — the publish order (NTS first) is a hard
requirement, not a courtesy.

What had gone stale, all fixed in the same commit:

- **README** still said "a spike, not a release", 63 tests, a `CacheFolder` node, and that the
  package could not be loaded beside VL.GIS (fixed 2026-08-14). Rewritten for the release.
- **nuspec** promised "a spread of your own record type can be drawn directly" — that was
  `ToFeatures`, removed this morning — and "drawing a thousand features". Release notes written.
- **`pack.ps1`** claimed a publish workflow overrides the version from the git tag. There is no
  workflow; there is no `.github\` in any of the four repositories.
- **CLAUDE.md** said 186 tests, listed `FeatureNodes.cs` (Feature is VL.NetTopologySuite's) and a
  `Build-SpikePatch.ps1` that no longer exists, and kept "no public node may mention a Mapsui type"
  as a live rule — true for the spike, false since the `.vl` declared Mapsui.
- **`D:\2026_Projects\vvvv-gis` is gone locally.** RULES.md linked into it by relative path; the
  links now point at GitHub.

All five GitHub repositories (the four and vvvv-gis) answer the anonymous API as `public`. One
thing deliberately left for the user: how the package is pushed — a GitHub Actions workflow with
the key in a secret, or by hand.

## 2026-09-25 — ZoomAt and Refresh removed: an IOBox could not make either one do anything

The user, in HowTo Set the view: "I edited the parameters and got no feedback at all." Both were
true, for different reasons.

- **ZoomAt needs a one-frame pulse.** Mapsui's `MouseWheelZoom` starts an animation and reads only
  the sign. Measured: Steps held at 1 for 120 frames moved level 5 (4892 m/px) to **4882**, because
  every call restarts the animation from where it is; a single frame of 1 lands exactly on level 6
  (**2446**). An IOBox holds its value, so a person typing 1 sees nothing. The two nodes that need
  it already make the pulse — ZoomByWheel from FrameDifference, ZoomIn/ZoomOut from a trigger's
  rising edge — so it stays as their `internal` helper.
- **Refresh had no visible effect in any patch this package can build.** Every node that moves the
  map already calls it, and Map refreshes when its layers change. Also `internal` now.

HowTo Set the view is edited in place (the user's layout otherwise untouched): ZoomAt, Refresh,
their four pads and two notes gone, ZoomToLevel wired straight to ToSkiaLayer. 33 nodes, 244 tests,
19 patches compile with 23 process nodes in Create; opened in vvvv, zoom 5 over Japan.

## 2026-09-25 — ToFeatures removed; the user's replacement builds each Feature in a ForEach

The user questioned `ToFeatures` while reviewing `HowTo Draw many features`: the record is the
user's, so a node that reads it by convention imposes a rule nobody can see. The reasons it went
are in `docs/MAPSUI-SURFACE.md` under the Wrapped table. 35 nodes now, 244 tests, 23 process nodes.

**The user's rewrite, read from the generated C#:** `RandomSpread` x2 -> `Coordinate` -> `Point` ->
the record's `Create` (ID from the loop index through `ToString`, Type a shared constant) -> the
`Landmarks` slot, **in `Create` - built once**. A second `ForEach` reads the slot, `Split`s each
record and builds `Feature [NTS.Feature]` with two chained `Add`s (keys `ID`, `Type`), and
`LabelStyle` reads `ID`. Correct, and exactly the explicit shape the removal argued for. One
finding: **the second ForEach runs in `Update`** - `FeatureNodes.Feature(` appears only in the
Update body - so 200 Features and dictionaries are made every frame from records that never change.
`FeatureLayer`'s element-wise comparison keeps the layer from rebuilding, so nothing flickers, but
it is the cost the patch exists to teach against. Left to the user: store the features in a slot
the same way `Landmarks` is.

**A validator bug the review exposed:** a link bent in the GUI is written `Ids="src,waypoint,sink"`
(docs\VL-PATCH-XML.md says so; 134 shipped help files do it). `Test-VLPatch`'s endpoint check, its
new Folder check and its dangling-IOBox check, and Normalize's output-value stripping, all read
exactly two ids - the user's bent Console link was reported as a missing endpoint. All four now
parse the path (first id source, last sink). Negative-tested: a broken waypoint and a broken sink
in scratch copies both fail. The first rewrite collided with the script's `[string]$Path`
parameter - PowerShell names are case-insensitive - and turned the id array back into a string.

---

## 2026-09-25 — ZoomToLevel did nothing on a map without tiles

The user turned `ZoomToLevel`'s Zoom Level in `HowTo Draw a graticule` and nothing moved. Same root
as defect six (2026-08-23): Mapsui's `Navigator.ZoomToLevel` looks the level up in a resolutions
list only a tile schema fills, and on a tile-less map it logs a warning and does not zoom. That fix
went into `Map`'s Home only; the `ZoomToLevel` node kept calling Mapsui directly. It was silent in
every tile-less patch - `Draw a graticule`, `Set the view`, `Show a layer only at some zooms`, whose
whole lesson ("set 12 and the square is gone") could not be seen.

**Why the tests never caught it:** `NavigateTests.SizedMap` installs `OverrideResolutions` itself,
with a comment saying an empty map makes every zoom a no-op. The suite worked around the defect.
New tests build the map as a patch does: `ZoomToLevel` at 2, 5 and 15 failed on the old code, pass
now, and fail again when the fix is reverted on the finished code. The same tests showed ZoomIn,
ZoomOut and the wheel were never broken - with an empty list Mapsui halves or doubles instead.

Fixed through one helper, `ZoomLadder`, which `Map`'s Home, `ZoomToLevel` and `VisibleRange` now
share: the navigator's own list when it has the level, else BruTile's `GlobalSphericalMercator`
level-0 resolution halved per level. 257 tests.

**The grid "crowded to the left" was the view, not the grid.** At zoom 2 the world is 1024 px wide
and the window 900; centred on Tokyo (139.7°E), the antimeridian sits about 115 px right of centre,
and Mapsui does not repeat the world - the right third of the window is outside it.

---

## 2026-09-25 — rule 8 happened again: 25 tiles inside help\, and a user path in a Status box

Reviewing three hand-arranged patches, `Test-VLPackage` found **25 tiles (785 KB, zoom 9–12) in
`help\VL.Mapsui\tile.openstreetmap.org-142435f5\`**, all written at 11:26:37 - inside the user's
session on `HowTo Cache tiles`, in which OpenStreetMap had been switched on (Normalize turned its
`Enabled` back off) and a **Path IOBox had been wired to `TileCache`'s `Folder`**. The box was
`<p:Value r:IsNull="true" />` when saved, and `vvvvc` compiled it to `default(Path)` - null, the
default folder; the Status box read the default folder when the patch was reopened at 11:33. So the
saved file looked safe. The tiles show it was not safe while being edited: a freshly created Path
box is `""`, VL reads that as the document's own folder, and the cache wrote there. The danger is
the box, not its saved value - anyone can click it and clear it, including a user of the installed
package, whose help folder is under `%LOCALAPPDATA%\vvvv\gamma\nugets\`.

Not in git (`.gitignore`'s tile pattern), never committed. Deleted after checking the folder held
only the 25 png. The Path box and its link were removed; the note beside `TileCache` already says
"Folder unconnected = default". **`Test-VLPatch` now fails any Path IOBox that feeds a pin named
`Folder`** - negative-tested on the patch before the removal.

Same review, second finding: vvvv saved the last value of the **`Status` output box**,
`C:\Users\<name>\AppData\Local\VL.Mapsui\tiles - 4077 tiles, 79.1 MB` - the author's user name, about
to ship. **`Normalize-HelpPatches` now strips stored values from every output IOBox** (a Pad fed by a
node pin), and **`Test-VLPatch` fails any value holding a `X:\Users\` path**. Both negative-tested.

**Opening several patches at once works now.** vvvv gamma is single-instance unless started with
`-m`: a second `vvvv.exe <file>` hands the file to the running instance and exits within a second.
Measured: three patches, one vvvv process throughout, each a new tab and each in
`RecentDocuments.txt`. `Open-HelpPatch.ps1` does that when the running vvvv is the one it started
(pid file) and the only one; a foreign vvvv is still refused. One caution seen the same morning:
editing a patch's file on disk while vvvv has it open makes the next close hang on a dialog -
Normalize and edits go after vvvv is closed.

---

## 2026-09-25 — a hand-arranged layout "reverted": two copies of every help patch

The user arranged `HowTo Show a map` by hand, reopened it, and found the old layout. Nothing had
reverted. vvvv's own `%LOCALAPPDATA%\vvvv\gamma\RecentDocuments.txt` settled it in one read:

```
11:13:23  ...\vl-mapsui\help\VL.Mapsui\HowTo Use any tile service.vl     <- opened from the picker
11:13:20  ...\vl-mapsui\dist\VL.Mapsui\help\HowTo Show a map.vl          <- reached from inside vvvv
10:45:08  ...\vl-mapsui\help\VL.Mapsui\HowTo Show a map.vl               <- the first arrangement
```

**`build.ps1` copied `help\VL.Mapsui` into `dist\VL.Mapsui\help`, and vvvv - launched with
`--package-repositories dist` - opens that copy whenever a help patch is reached from inside it**:
F1 on a node (OpenStreetMap's High flag is in Show a map), the Help Browser. The picker opens the
repository copy. So the first arrangement lived only in the repository, the dist copy still held
the generated layout, the user saw that through F1 and re-arranged it there - into a file the next
build would have deleted. Rescued into the repository (both versions backed up; the first is also
in git at `a80b000`).

**Fixed at the root: `dist\<Package>\help` is a directory junction to `help\<Package>` now.** One
file, whichever way it is opened, and git sees the edit. The package is unaffected (`pack.ps1`
packs `help\` from the repository through the nuspec; the built nupkg still lists all 20 files).
Before relying on it the delete path was measured in the scratchpad, because `build.ps1` wipes
`dist\` recursively: `Remove-Item -Recurse -Force` on a folder holding a junction left the target
intact in **both PowerShell 7.6 and 5.1**. `build.ps1` removes junctions non-recursively first anyway.

**And a guard for the old state:** if `dist\...\help` is still a real copy and any file in it is
newer than its repository counterpart and differs, `build.ps1` refuses and names the files instead
of deleting them. Negative-tested by touching the stale dist copy of `HowTo Cache tiles`: refused,
before anything was removed.

**`vl-nettopologysuite` and `vl-geojson` have the same copy** (`build.ps1` line 151). Not changed
here; carried as an open item.

---

## 2026-09-24 — the help became the second test suite: 19 patches, 36 of 36 nodes on F1

The whole campaign is in `docs/HELP-PATCH-PLAN.md`; this entry keeps the numbers.

| | before | after |
|---|---|---|
| documents | 12 (1 Explanation, 11 HowTo) | 20 (1 Explanation, 18 HowTo, Help.xml with 8 topics) |
| nodes opening a help patch on F1 | **0 of 36** | **36 of 36** (109 Low flags) |
| prose per patch | one box, 1,400–6,400 characters | 20pt heading, intro under 260, notes under 150 |
| patches issuing no request | 4 | 14 |
| defects the old validator passed | duplicate-looking IDs (4), 2 annotation pads not typed `Comment`, 1 dangling IOBox shipped twice | 0 |

**Measured against 60 community help folders** (in `docs/HELP-PATCH-STYLE.md`): median note 34
characters; the host is in 46 of VL.Skia's 48 HowTos and the median node count is still 10; a
mouse appears in 6 of 48; `Camera [Skia]` and `OrbitCamera [Stride]` read the mouse themselves.

**Gate per patch, all by tools:** `Test-VLPatch` → `pack.ps1` → `Compile-HelpPatches` (all 19,
every process node in `Create`, 172–181 s a run) → opened in vvvv through `Open-HelpPatch.ps1`,
renderer and editor photographed by `Capture-Renderer.ps1`, closed by pid → `Normalize`. The two
tile patches also ran as switched-on scratchpad copies: OpenTopoMap tiles with credit, and the
cache count 3,996 → 4,046 while OSM drew (the machine's cache holds ~4,000 tiles, 77 MB, after a
month of sessions).

**Four things the tools found that eyes had not:**

- An unwired **generic node does not resolve** — `ToFeatures` on the Explanation canvas was dropped
  from the C# and drawn grey. Read-the-C# caught it; a compile exit code would not have.
- `Test-VLPatch` counted `SlotId=` as an Id (four false duplicates in the Record patch) and could not
  see any node with pin defaults (`PinReference` between `Choice` and `</p:NodeReference>`), so
  `Map` and `ToSkiaLayer` looked unflagged while flagged. Both fixed here; **both latent in
  vl-nettopologysuite's copy**, whose session had ended before it could be told.
- `Normalize-HelpPatches` switches off *every* pad labelled `Enabled`; it switched `TileCache`'s on
  its first build. That pad is `Cache Enabled` now.
- `Switch` and `Cat` are PowerShell keywords/aliases; a scaffold function so named is a parse error.

**One incident:** a `Stop-Process vvvv` here killed the sibling session's vvvv, opened in the minute
between this session's launch and its close. The launcher now writes its pid to
`%TEMP%\vl-mapsui-vvvv.pid` and that pid is the only one closed; `Open-HelpPatch.cmd`'s
"Close my vvvv" does the same.

**Not measured by hand** (needs a person at the editor): the bangs, `ZoomAt`'s Steps, dragging,
picking under the cursor, and F1 itself.

---

## 2026-09-24 — Graticule labels multiply where lines only add: 24.5 million features froze vvvv

Defect nine, found by vl-overworld's new Tutorial 2.1 within a minute of its first open — the
first patch to ask the graticule for an airport-scale spacing. A fixed-degree graticule spans the
WHOLE world, so at `Degrees Spacing = 0.05` the lines are 7,200 meridians + ~3,400 parallels
(10,600 features, heavy but survivable) — but `Show Labels`, on by default, builds a point
feature per CROSSING: 7,200 × ~3,400 ≈ **24.5 million features**. vvvv stopped responding while
`Build` allocated them; no error, no log, the process alive and dead at once. The unit tests
never saw it because they tested 10° and 30°, where crossings number in the hundreds — the guard
case is the PRODUCT of two counts, and products need a fine-spacing test by construction.

First aid (same day, superseded within hours): caps on labels and lines. **The real fix, also
2026-09-24: the graticule became VIEW-DRIVEN**, which is what every desktop GIS does and what the
user asked for outright ("直接上来创建几千个 feature 那肯定爆炸呀"). `GraticuleLayer : BaseLayer`
overrides `GetFeatures(box, resolution)` and computes only the lines crossing THAT view — a
handful of features at any zoom, at any spacing, memoised per (view, spacing, labels). With it:
`Degrees Spacing 0` (the new default) means **automatic** — a 1/2/5-ladder value giving ~6 lines
across, following the zoom the way a GIS grid does; a positive spacing is honoured until a view
would hold over 100 of its lines, then it coarsens up the same ladder (`EffectiveSpacing` is
observable); labels build only while the view's crossings ≤ 400 — in-view counts, so the
world-sized product can no longer exist. A negative spacing is no layer; the old `0 = no layer`
semantic moved to `< 0`. Tests rewritten to ask views (world box, Haneda box): 0.05° over Haneda
= a handful of lines AND labels; 0.05° over the world = coarsened, bounded; auto = 30° world /
0.02° city; same view memoised; both pixel tests still pass — proving the real renderer reaches
`GetFeatures` with the viewport's box. 252 green.

## 2026-09-23 — Initial Center silently clamped to the layers' extent without a tile layer

The 2026-08-23 defect below had a twin, and it hid for a month because the offline maps shipped
so far carry world-sized layers. `Navigator.CenterOn` is limited to the pan bounds, which default
to the union of the layers' extents. A tile schema's extent is the whole world, so the clamp
never bites; a feature-only map is clamped to its own features. The exposing case (vl-overworld
Tutorial 01's map side): a map whose ONLY layer is a single point near (0,0) — `Home` applied the
Initial Zoom, then `CenterOn(139.7, 35.68)` was silently pulled back to the point. Zoom applied,
centre swallowed, no error, every readout healthy.

Fix: `Home` sets `Navigator.OverridePanBounds` to the WebMercator world extent before centring —
the bounds a tile schema would have supplied, so every map pans identically with or without
tiles. Regression: `Home_centres_a_feature_only_map_where_the_Initial_pins_say`, failing first —
it asserts the CENTRE after Home; the 08-23 regression asserted only the resolution, which is the
gap this twin hid in. Diagnosed from a screenshot's arithmetic: centre (0,0) with the zoom
correct means CenterOn alone died.

## 2026-08-23 — Initial Zoom Level silently means nothing without a tile layer

Defect number six found by a help patch, and by the first patch that could possibly find it:
`HowTo Style by a value` is the first map in the family with **no tile layer at all**, and it
opened as a full-screen solid colour with every readout healthy. The user saw it within a minute
of opening; nothing automated ever would have.

The mechanism, confirmed in Mapsui 4.1.9 source: `Navigator.ZoomToLevel(level)` looks the level up
in `Navigator.Resolutions`, and that list is populated from a tile layer's schema. On a
feature-only map it is empty, so `ZoomToLevel` **logs a warning and returns** — the viewport stays
at its default resolution of 1 metre per pixel, the view is a few hundred metres wide, and the
window is inside one 9-kilometre polygon. A solid colour is what the inside of a fill looks like.

Fix in `MapNode.Home`: when the resolutions list cannot answer for the level, zoom to the number
the list would have held — `156543.03392804097 / 2^level`, the standard WebMercator resolution for
256-pixel tiles — so `Initial Zoom Level` means the same thing with and without tiles. Regression
test asserts exactly that; run against the old code it goes red (viewport resolution 1), and the
suite is 241 green with the fix.

Note the shape, again: not an arithmetic error but two features meeting — a zoom level and the
absence of the thing that usually defines it. The unit suite had maps without tile layers in
dozens of tests and never noticed, because every one of them called `ZoomTo(resolution)` directly.
Only a patch that wanted `Initial Zoom Level` on an offline map could trip it.

## 2026-08-23 — StyleByValue: the choropleth mechanism, and what raw GradientTheme would have shipped

Gap rank 1 closed: `StyleByValue [Mapsui.Styles]` wraps `Mapsui.Styles.Thematics.GradientTheme` —
a numeric attribute's `[Min, Max]` mapped onto the range between two styles. Same shape as
`StyleByGeometry` (a `ThemeStyle` subclass carrying its inputs as properties so `FeatureLayer`'s
`Status` can warn), 15 tests, one of them pixel-level: the rendered centre colour of a polygon
moves monotonically from the min fill to the max fill as the attribute rises.

**Three behaviours of the raw class were measured and deliberately not shipped**, each read from
the 4.1.9 source and then pinned by a test:

- **A missing attribute becomes 0.** `Convert.ToDouble(null)` is 0, so a feature without the
  column would quietly wear the Min style — a wrong answer dressed as data. Here it is NOT DRAWN,
  and `Status` counts it by name.
- **A non-numeric attribute throws, per feature, inside the render loop** — as does a MinStyle /
  MaxStyle type mismatch (`ArgumentException` from `GetStyle`). Both are pre-checked; both draw
  nothing; `Status` says which.
- **`Min == Max` divides zero by zero.** `Fraction()` returns NaN, NaN casts to 0 through
  `Color.FromArgb`, and every feature renders transparent — invisible with every pin wired. Here
  an empty range means the Min style.

**Interpolated styles are quantized to 64 cached steps.** Raw `GetStyle` builds a fresh style per
feature per call (`Activator.CreateInstance`), and a style's identity keys the renderer's caches —
an unbounded identity stream is rule 12's "who frees them?" with no answer. The cache also means
the same value returns the same object, asserted by test (1000 values → at most 64 distinct).

**Upstream wart, found in source and left upstream:** `GradientTheme` switches `VectorStyle.Enabled`
and a `SymbolStyle`'s `BitmapId`/`SymbolOffset` at the midpoint the wrong way round — `dFrac > 0.5`
takes the MIN side (compare its own `InterpolateBool`, which is correct). Styles built by this
package's nodes are always enabled and bitmap-free, so nothing here trips it.

Negative test run against the finished code: reverting the missing-attribute guard to raw
behaviour turns 3 tests red. `ColorBlend` ramps (Rainbow7 and friends) are not exposed yet —
two-style interpolation is a working choropleth; multi-stop ramps are the obvious next pin.

## 2026-08-23 — the WithinCommonSpace disappearance, reproduced with a second node

The 2026-08-14 entry left a standing mystery: *"`DrawPath`'s output disappeared downstream of
`WithinCommonSpace`. Not diagnosed, and not guessed at."* It is no longer specific to `DrawPath`.

VL.Overworld's first draft of Tutorial 08 drew a VL.Skia `Circle`, positioned by `WorldToScreen`,
through `WithinCommonSpace` set to `PixelTopLeft`, into the `Group` above `ToSkiaLayer`. Every
static check passed — the patch compiled, the generated C# showed `WithinCommonSpace_P` updated
with `CommonSpace.PixelTopLeft` deserialized verbatim and the circle's layer wired into the group —
and **nothing rendered**. Same symptom, different layer node, nine days apart. Still not diagnosed;
a plausible but unmeasured suspect is layer-bounds culling done in the outer space while the
content draws in the inner one.

Consequences, so the next reader does not pay for this a third time:

- **The route is now failed twice: do not draw at a world position by converting to pixels in the
  patch.** The working shape is the one the 2026-08-14 entry ended on — geometry stays in WGS84,
  `Feature` → `FeatureLayer`, and the map projects. Tutorial 08 was rebuilt that way the same day
  (it needed one `FrameDelay`, because a layer built FROM the map — via `ScreenToWorld` — and drawn
  ON it is a genuine dataflow cycle).
- **`WorldToScreen` still has no GUI consumer anywhere in the family.** Its arithmetic is
  unit-tested (inverse of `ScreenToWorld`, `PickTests`), but nothing on screen has ever depended on
  its output. If a real overlay need appears, the likely home is a VL.Mapsui node that draws inside
  `PixelSpace.Draw` the way `MapsuiLayer` itself does — not a patch-side space conversion.

Asked whether destroying and rebuilding the layer on each switch was best practice. The answer to
the question is "it is fine". The answer found while checking is that we were also rebuilding
something else, and that part was not fine.

### What everyone else does

| | tiles kept while hidden | requests while hidden |
|---|---|---|
| Leaflet — `removeLayer` | **no**, `_removeAllTiles()` deletes the `<img>`s | — |
| OpenLayers — `setVisible(false)` | **yes**, the renderer's 512-tile LRU survives | zero |
| MapLibre — `visibility: none` | **yes**, retired into `SourceCache._cache` | zero |
| Mapbox — `setStyle()` | **no**, full teardown | — |
| Mapsui — keep in collection, toggle `Enabled` | **yes** | zero (`TileLayer.cs:105` short-circuits) |
| Mapsui — remove from collection | **no**, `LayerCollection` calls `ClearCache()` | — |

**Destroy-and-rebuild is not disqualifying**: Leaflet does it and nobody calls Leaflet broken. Where
a library *can* keep layers alive it does, but that is an optimisation. Note also that swapping which
layer is in the collection buys nothing in Mapsui — `LayerCollection.cs:175-179` calls `AbortFetch()`
**and `ClearCache()`** on every removed layer. Only staying in the collection preserves anything.

### The defect, which is in the other half

```csharp
// BruTile 5.0.6, Web/HttpTileSource.cs:15
private readonly HttpClient _httpClient = HttpClientBuilder.Build();
```

`HttpTileSource` is **not `IDisposable`** and nothing releases that client. Every switch therefore
left a connection pool for a finalizer to find, with pooled sockets outliving even that. **It is the
17,000-connection incident's mechanism at a slower clock** — once per switch instead of once per
frame. Six clicks by hand is nothing; an installation, or a preset index wired to an LFO, is not.

**The asymmetry that decides the fix: layers are cheap, sources are not.**
`new TileLayer(existingSource)` is legal and a source may back several layers. So keep the source
and rebuild only the layer.

### The trap inside the fix

`PersistentCache` is settable **on the source**, so a reused source arrives carrying whatever cache
it was handed last time. Returning early on "the cache is off" would leave the old `FileCache`
attached — a setting that reports off and keeps writing. It is assigned on every build now, in both
branches, and a test asserts it.

The source cache is keyed on **URL *and* attribution**, because BruTile bakes the attribution into
the source at construction. Keyed on URL alone, a reused source would carry the previous credit —
silently crediting the wrong provider, which is the failure this package keeps designing against.
Per node instance rather than static, because two nodes on one URL with different `TileCache` roots
would otherwise fight over one source.

### A comment that was wrong about its own mechanism

`Release()` said *"AbortFetch before Dispose: a request in flight otherwise outlives the layer"*. The
**order is right and the reason was not.** `AbortFetch` cancels between tiles; the download is
`GetByteArrayAsync` with **no CancellationToken**, so up to four in-flight requests finish anyway.
What it buys is draining the queue — `MaxTilesInOneRequest` is 128 — and shrinking the window on a
real hazard: BruTile's `MemoryCache.Add` never checks `_disposed`, so a worker landing after
`Dispose` refills a cache that is never emptied again.

### Measured, because "cheap" was a guess

The diagnostics overlay times a basemap switch from the frame the map's layer set changes until
every layer has been un-`Busy` for 300 ms continuously, and **numbers each one**. That is the
question worth asking — not how long the objects took to build, which is noise, but **how long until
the picture is complete**.

### The result

vvvv 7.4, empty cache, fixed viewport (22 tiles per basemap), one switch at a time:

| basemap | cold | warm |
|---|---|---|
| Sentinel-2 cloudless | **2547 ms** | **0** |
| NASA Black Marble | **2216 ms** | **0** |
| EOX Terrain Light | **2333 ms** | — |

**Cold is 2.2–2.5 s for 22 tiles across three different servers. Warm never registered as busy on
any frame at all** — `0` here does not mean zero, it means *not observed*, so the true figure is
under one frame, about 17 ms. **At least two orders of magnitude**, and the honest way to state it is
as a floor rather than a ratio.

Confirmed independently on disk: tiles were written in four bursts of ~1.5 s at 00:03:07, 00:03:31,
00:03:50 and 00:04:03 — the initial load and the three cold switches, in order — and **nothing at all
was written after 00:04:04**, which is when the two warm switches happened. They made no network
request. The ~1.5 s of writing inside a ~2.3 s settle is the expected shape: first byte to last
tile, plus the render.

### The first instrument was wrong, and wrong in an instructive way

Version one printed `last burst N ms`, timing how long any layer stayed `Busy`. It returned **2249
three times for three different basemaps** — three servers, three tile sets, identical to the
millisecond.

The fault was not `Busy`'s flicker. It was that **the display could not say which event its number
belonged to.** When a switch produced no detectable burst, the previous switch's figure stayed on
screen looking exactly like a fresh reading, and nothing on screen could distinguish the two. *A
reading nobody can tell is stale is worse than no reading, because it gets written down.*

The user's first read of it — that presets 0 and 4 "did not need to load" — was half right and the
disagreement was settled by neither of us arguing. Computing `TileCache.Slug` for all six presets and
matching folders showed preset 4 had fetched 22 tiles, so it was cold and its 2249 was real; presets
0 and 3 on the repeat were warm and theirs were stale. The check earned its trust by getting right a
thing it did not have to: the three presets with **no folder** were exactly the three never selected.

Version two therefore times from the **event** — the frame the layer set changes, which is
frame-visible whether or not `Busy` ever rises — and shows a **counter**. A number beside a counter
that did not move is visibly not about what you just did.

**Generalisation worth keeping: an instrument must make its own staleness visible.** Accuracy is not
enough if a reader cannot tell a fresh reading from an old one.

### Verified

229 tests, up from 224. **Negative-tested**: reverting the source reuse fails 4 of the 5 new ones,
and reverting the OpenStreetMap half separately fails the fifth — it had to be done in two passes,
because the first revert left that test green and therefore unproven.

---

## 2026-08-17 — one cache for every tile source, so the second one never fetched

**Switching basemaps did nothing.** Reported by the user in the first minute of testing the patch
whose entire lesson is switching basemaps: change `URL Template`, and the picture does not move.
Their words were "我觉得这里可能有bug", and they were right.

### What was on disk

```
%LOCALAPPDATA%\VL.Mapsui\tiles\
  0  1  10  11  12  13  14  15  16  17  18  19  …      ← zoom levels, and NOTHING else
  2250 tiles, 45.31 MB
```

`TileCache.Create` built one `FileCache(path, "png", Expiry)` and every layer node was handed it.
**BruTile keys a tile on `{level}/{col}/{row}.png` and nothing more**, so all sources shared one
namespace. Point a second service at it and it asks for tile 7/63/41, the first service's copy is
already there, and it is served that. **No HTTP request is ever made.**

### Why it took a human eye

Every signal said fine. The layer really was rebuilt — the guard in `XyzTileLayerNode.Update`
compares the URL and fires correctly. `Layers Built` counts up. `Cache Status` names a real folder
with a real size. No exception, no warning, nothing in the log. The one observable that would have
disagreed is the picture, and only a person was looking at that.

**218 tests missed it because not one of them used two tile sources and a cache at the same time.**
Every cache test used a single `OpenStreetMapLayerNode`. The bug needs two sources to exist at all,
so a suite organised one node at a time could not have contained it — which is an argument about
test *shape*, not test count.

**It found itself the moment a tutorial existed.** First run of `Tutorial 01 Change how the world
looks`, whose whole lesson is that the basemap is a string you own. That is the second job of
VL.Cartography working exactly as claimed, for the second time in two days.

### It is a licensing fault, not only a visual one

`Attribution` carries whatever the pin says while the pixels came from whoever cached first. A
patch can credit the wrong provider in complete good faith, and the screenshot proves compliance
with a service it never contacted.

### The fix, and the trap inside the fix

`TileDiskCache.CacheFor(sourceKey)` gives each source a folder under the cache root:
`tile.opentopomap.org-9f3a2b1c`. Host first so the folder is readable; hash second because one host
serves many styles — `…openstreetmap.fr/hot/` and `…openstreetmap.fr/osmfr/` differ only in a path
segment.

**The hash is SHA-256 and must not be `string.GetHashCode()`.** .NET randomises string hash codes
*per process*. A `GetHashCode`-derived folder name would change on every launch: the cache would
grow without bound, never once hit, and report a perfectly healthy folder the whole time — the same
species of silent failure, reintroduced by the fix for it.

### Verified

224 tests, up from 218. **Negative-tested**: reverting `CacheFor` to hand back the shared cache
fails 5 of them, including `Two_sources_never_read_each_others_tiles`, which writes a tile as one
source and asserts the other cannot find it. One existing test changed with the behaviour —
`Nothing_connected_caches_to_the_default_folder_and_nowhere_else` now asserts the folder is *under*
the default rather than equal to it. Its question is unchanged.

**Old caches are orphaned**, not migrated. They expire in seven days; deleting the folder resets
everything, and the user was asked rather than told.

---

## 2026-08-16 — draw order, and the node that was not built

A 2D map is a stack, so occlusion is the medium rather than an edge case. The question was what
this package should offer for it, and the answer turned out to be **nothing new** — plus one node
about something else entirely.

### There is no z-index anywhere, at either level

| | mechanism |
|---|---|
| `Mapsui.Layers.ILayer` | 13 properties, **not one of them ordering** |
| `LayerCollection` (4.1.9) | `Add`, `Insert(index, …)`, `Move(index, layer)`. Layer **groups are v5** |
| `VL.Skia.dll` | the string `ZIndex` occurs **0 times** |
| `VL.Skia.Group` | variadic pin group — order is pin order |
| `VL.Skia.Group (Spectral)` | one spread — order is spread order |
| `VL.LayerX.Stacker (PinGroup)` / `Stacker` | the same pair again |

**The numeric ordering people remember is real, and it never shipped.** A community `GroupOrder` —
"a wrapper over Group that sorts layers on the basis of their z-index, 0 if not defined" — was
posted for feedback, got one Like and no replies, and auto-closed a year later. Another thread
asking for Skia layer ordering drew "would love to see that too!". Twice wished for, never adopted.

### Two stacking levels, and `Cons` is already the group node

```
Renderer
  └─ Group                     VL.Skia layers - the map is ONE of them
       ├─ ToSkiaLayer(Map)
       │    └─ Map.Layers      Mapsui layers - a second stack, inside
       │         ├─ [0] tiles        bottom
       │         └─ [n] data         top
       └─ your own Skia drawing      above the map
```

The first instinct was a pin group on `Map.Layers`, so it would look like `Group`. **That was the
weaker idea and the user said so.** The analogy shows why:

```
VL.Skia:  Group(layers…) ───────────────→ ILayer → Renderer
here:     Cons(layers…) → Spread<ILayer> → Map   → ToSkiaLayer → ILayer → Group → Renderer
```

`Group` exists to *composite* — `Debug` and `Enabled` pins, and it returns a **single** layer so
groups nest. On this chain the compositor is **`Map` itself**, and `Cons` is already playing the
pin-group half. So a Mapsui `Group` node would do nothing `Cons` does not, and folding the pin
group into `Map` would cost the **spread** — which is the half that matters when layers are
generated, concatenated in bands, or sorted. A numeric z-index would be inventing a mechanism the
field does not use; VL has `OrderBy`, and one visible sorting node beats an ordering hidden inside
a compositor.

**No stacking node was built. The looking is the result.**

### Three measurements that were overdue

**An upper layer buries a lower layer's labels.** Label ink, counted as black pixels:

| | drawn | label ink |
|---|---|---|
| labelled point alone | 1088 px | **28** |
| the same point with a polygon layer **above** it | 91204 px | **0** |
| the same point **above** the polygon layer | 91204 px | 28 |

Confirmed, and structural: Mapsui draws layer by layer, and a label is part of a *feature's style
inside a layer* rather than a layer of its own. So "labels on top", which every cartography text
states as a rule, is not something layer order gives you for free. The fix is Mapbox's: **a
label-only layer, same features, last in the spread.**

**`MinVisible` / `MaxVisible` are honoured, and they are a hard cut.** They read exactly like dead
properties — `get_MinVisible` occurs **zero times** in `Mapsui.Rendering.Skia.dll`, the same
reading as `LabelColumn` (works) and `UnitType` (dead). Rendered instead:

| resolution | with MinVisible 0.5, MaxVisible 2.0 | with no range |
|---|---|---|
| 0.25 | **0 px** | 160000 px |
| 1.0 | 91204 px | 91204 px |
| 4.0 | **0 px** | 6084 px |

**A disabled layer draws nothing**, and `get_Enabled` *does* appear in the Skia renderer, so it is
checked there rather than one assembly along.

### `VisibleRange`, which is the actual answer to "many layers"

Order decides what covers what; it does not reduce anything. A layer that should not be drawn at
this zoom is the only thing that does, and it is what every GIS uses. Three inputs — `Layer`,
`From Zoom`, `To Zoom` — returning **the same layer instance**, so it chains as
`FeatureLayer → VisibleRange → Cons` and rebuilds nothing.

Three things shaped it, all found by reading before writing:

- **`MinVisible`/`MaxVisible` are read-only on `ILayer`** and settable only on `BaseLayer`. The node
  casts, and says so on `Status` when it cannot — rather than accepting a range and ignoring it.
- **Zoom and resolution run in opposite directions**, so `From Zoom` sets `MaxVisible` and `To Zoom`
  sets `MinVisible`. That inversion belongs inside a node, not in everyone's patch.
- **Each end is widened by half a level** (×√2 and ÷√2), so a layer asked for 4 to 8 draws at 4 and
  at 8 and vanishes at 3 and 9 — measured. Setting the boundary exactly would leave whether the
  comparison is inclusive as something a patch author discovers by zooming.

A backwards range is refused and reported rather than obeyed: obeying it hides the layer at every
zoom, which looks exactly like data that failed to load, and getting two inverted pins the wrong
way round is the predictable mistake.

The resolution ladder comes from BruTile's own `GlobalSphericalMercator` level 0 rather than the
widely-copied `156543.03392804` literal — the same number, checked against the formula to ten
decimal places, but taken from the library that also decides which tile a zoom level means.

218 tests. Negative-tested: swapping the two ends inside the node turns three red.

### And a test that was passing on four pixels

The first version of the visibility test used a 300-unit square, which at zoom 4 is smaller than
one pixel of ground: it drew **4 px** and the assertion `> 0` passed. True, and one antialiasing
change away from a mystery failure. The square is a thousand kilometres across now and fills the
viewport at every zoom tested. **A visibility test must fail because the layer is hidden, never
because the shape got too small to see.**

---

## 2026-08-16 — three packages meet, and the fault is in our style model

`VL.GeoJSON` had never been run against anything. One patch — read a GeoJSON string, draw it —
joined it to `VL.Mapsui`, and the interesting part is **where the trouble was not**.

### The join itself was correct before it was tested

| | measured |
|---|---|
| `Read GeoJSON` returns | `Spread<NetTopologySuite.Features.Feature>` |
| `FeatureLayer` accepts | `IEnumerable<NetTopologySuite.Features.Feature>` |
| the link, in the generated C# | `n15.IEnumerable<n14.Feature> Features_30 = (n15.IEnumerable<n14.Feature>)Features_26;` — **`n14` is one alias**, so both packages' `Feature` resolved to one type, and VL inserted the upcast itself |
| coordinates | GeoJSON is WGS84 by mandate (RFC 7946); `FeatureLayer.ToMapsui` projects WGS84 → mercator. Two packages, one convention, no adapter |
| frame loop | `Parses` and `Layers Built` both settled at 1 and stayed |

Six features parsed and drew on the first run. **Neither package references the other**; they
compose because both speak NetTopologySuite, which is a library they share rather than an agreement
they made. That is the whole design working, and it is worth saying because everything below is
about what was wrong *on our side of it*.

Worth noting about VL.GeoJSON's own suite: its `InteropTests` **transcribe** VL.Mapsui's signature
rather than referencing it, and say so in a comment — *"if VL.Mapsui ever changes those signatures,
these tests keep passing while the real thing breaks."* Honest, and it means this patch was the
first time the two assemblies were in one process.

### Predictions, scored

Written down before the run, per the plan.

| # | prediction | outcome |
|---|---|---|
| 1 | headless compile is green | ✅ and the generated C# proved the link exists |
| 2 | `Read GeoJSON` fails in vvvv with a status that reads like a parse error | ❌ **wrong twice over** |
| 3 | moving `NetTopologySuite.Features 2.0.0` aside fixes it | ⬜ never needed |
| 4 | `System.Text.Json` conflicts | ⬜ did not happen |

Prediction 2 was wrong in both halves and both are worth keeping. **The status would not have
misled**: `Defaults.Describe` prints `$"{exception.GetType().Name}: {exception.Message}"`, so a
loader fault would have named `TypeLoadException` first. VL.GeoJSON got that right and I assumed it
had not. **And the failure never happened at all** — see below.

### The landmine that did not fire, because I defused it while predicting it would

`%LOCALAPPDATA%\vvvv\gamma\nugets\` holds `NetTopologySuite.Features` **2.0.0**; all three packages
declare **2.1.0**. 2.1.0 differs by addition only — `FeatureExtensions.GetOptionalId` and `IUnique`
— and a metadata scan finds both names referenced by `NetTopologySuite.IO.GeoJSON4STJ 4.0.0` *and*
by `VL.GeoJSON.dll`. Every feature in `cities.geojson` carries an `id`, which is the path that uses
them.

Reproduced offline in seconds, one variable:

```
NTS.Features 2.0.0 -> TypeLoadException: Could not load type 'NetTopologySuite.Features.IUnique'
NTS.Features 2.1.0 -> 6 features, SRID 4326, attributes intact
```

**And then it did not happen in vvvv**, because `tools\Open-HelpPatch.ps1` passes
`vl-geojson\deps` as a package repository and that folder holds 2.1.0. I wrote the launcher and the
prediction in the same session and did not notice one disarmed the other.

That refines a line in `CLAUDE.md` rather than contradicting it: the flat folder wins over *a copy
sitting next to an assembly*; **an explicitly passed `--package-repositories` folder wins over the
flat folder.** Whether a real install — which has no `deps\` — hits it is still unmeasured, and is
the one experiment left over from this round.

**Where the 2.0.0 came from, since "why are we still affected by VL.GIS" deserved an answer rather
than a shrug:** `VL.GIS.nuspec` declares `NetTopologySuite.IO.GeoJSON 3.0.0`, whose own nuspec
requires `NetTopologySuite.Features [2.0.0, 3.0.0-A)`. **NuGet takes the floor of a range**, so
2.0.0 was installed — machine-wide, on 2026-02-28 22:05:57, in the same second as ProjNET, SQLite,
Newtonsoft 9 and System.Reactive. The sharp detail: `NetTopologySuite` has the *same* range and
resolved to 2.6.0, because something else asked for 2.6.0 explicitly. Nobody asked for a
`NetTopologySuite.Features` version, so it got the floor. **One missing explicit declaration, five
months of consequences, and uninstalling never touches it** because the folder lives in the user
profile.

### The real bug: `SymbolStyle` erases everything that is not a point

Five cities drew. The one polygon in the file did not, silently.

| polygon under | pixels |
|---|---|
| `VectorStyle` | 14884 |
| **`SymbolStyle`** | **0** |
| no style at all | 956 |

It draws *less than nothing*. A raw `Mapsui.Styles.SymbolStyle` behaves identically, so the
renderer dispatches on the style's runtime type and `SymbolStyle : VectorStyle` does not help. Our
own documentation had said the opposite — *"it takes VectorStyle's place in the chain"* — reasoned
from the inheritance and never rendered against a polygon.

### The wrong turn, and what it looked like on screen

The first fix was a `Style` input on `SymbolStyle`, stacking a `VectorStyle` underneath so the
polygon renderer would find one. The polygon came back. So did an artifact the user spotted
immediately: **a second circle on every point.**

| Scale | symbol alone | with a VectorStyle behind it |
|---|---|---|
| **0.6** | 22 px wide | **34 px wide** |
| 1 | 34 px | 34 px |
| 2 | 68 px | 68 px |

A `VectorStyle` draws its own 32-pixel marker on a point. Two concentric circles in one colour, and
a `Scale` pin that had stopped meaning anything below 1. The user's objection was the correct one
and it was the industry's: **points get a point style, lines get a line style, polygons get a fill.
You dispatch; you do not stack.**

**Searched rather than assumed**, and not one of them stacks:

| | mechanism |
|---|---|
| OpenLayers | a style function returning `styles[feature.getGeometry().getType()]` |
| Mapbox GL / MapLibre | separate layer *types* — `circle`, `line`, `fill`, `symbol` |
| Leaflet | `pointToLayer` for points, `style` for the rest |
| QGIS / ArcGIS | a layer is single-geometry-type; the renderer hangs off the layer |
| **Mapsui** | `Mapsui.Styles.Thematics.ThemeStyle(Func<IFeature, IStyle>)` |

Mapsui had the OpenLayers shape all along. I invented a worse mechanism without looking for the
one that existed.

### `ThemeStyle`, measured before anything was built on it

`ThemeStyle` appears **zero times** in `Mapsui.Rendering.Skia.dll` — the same reading as
`LabelColumn`, which works, and as `UnitType`, which is dead. The scan cannot tell those apart, so
it was rendered:

| | via `ThemeStyle` | the style used directly |
|---|---|---|
| POINT | 352 px, 22 px wide | 352 px, 22 px wide |
| LINESTRING | 802 px | 802 px |
| POLYGON | 14884 px | 14884 px |

Identical in every case. Also settled in the same pass: **a `null` from `GetStyle` draws nothing and
throws nothing** — a silent disappearance, which is why `FeatureLayer`'s `Status` now names an
unwired pin.

So `StyleByGeometry` wraps it. Two implementation facts worth carrying:

- **`ThemeStyle.GetStyle` cannot be overridden.** Reflection reports it `IsVirtual = true`, which
  is only how an interface implementation looks; the compiler says `CS0506`. The dispatch goes to
  the base constructor as a function over the *parameters*, since C# forbids `this` in a
  base-constructor argument.
- **`GeometryTheme` carries its three styles as properties as well as using them.** A `ThemeStyle`
  is a function and therefore opaque, but `LabelStyle` has to find the marker to lift a label clear
  of it, and `FeatureLayer` has to know what cannot be drawn. Neither has a feature to call the
  function with.

### And a latent bug found on the way: a nested `StyleCollection` draws nothing

`VectorStyle → SymbolStyle → LabelStyle` is three styles and two combining nodes, which nests one
collection inside another. Mapsui walks a collection's members and does not recurse:

| | polygon |
|---|---|
| flat `{ Vector, Symbol }` | 14884 px |
| nested `{ { Vector, Symbol }, Label }` | **156 px** — the label text and none of the shape |

`Styles.Combine` splices instead of wrapping. **This could not have appeared while chains were two
nodes long**, and the chain that found it has since been replaced — which is exactly why the test
stays: the next person to add a fourth style node gets a red test instead of a blank screen.

### Score for the round

Two nodes gained a job, one lost one it never should have had:

- **`StyleByGeometry`** — new, three pins, one style per geometry type
- **`FeatureLayer.Status`** — new output pin. It is the only node that sees the features and the
  style at once, so it is the only one that can say "1 feature needs StyleByGeometry's Polygon pin"
  or "a SymbolStyle draws NOTHING for those"
- **`SymbolStyle`** — the `Style` pin added and removed within the day; back to four inputs and to
  saying plainly that it is for points

212 tests. Negative-tested: making the theme return the point style for every geometry turns two
red; reverting `Styles.Combine` to nesting turns another one red.

---

## 2026-08-16 — the label steps aside, and the node already knew how far

With the white box gone the markers came back, and the label was still sitting **on top of the
point it names**. That is not a leftover of the same bug: `Mapsui.Styles.LabelStyle` ships with
`Offset (0,0)`, `HorizontalAlignment.Center` and `VerticalAlignment.Center`, so a label is centred
on its feature by design. Correct for a polygon. Wrong for a point wearing a marker.

Cartography has settled this for a century: **the marker says where, the label says what, and they
do not share pixels.** A point label goes beside its symbol, clear of it by a small gap, with a
halo so it survives whatever is underneath.

### Four measurements, because the last two properties we trusted were dead

| question | measured |
|---|---|
| does `Offset` move the label? | yes — `(0,-20)` moved the ink from y 194..205 to y 174..185. **Negative Y is up** |
| does `Offset` X work? | yes — `(30,0)` moved x 186..215 to 216..245 |
| what does `VerticalAlignment` measure from? | `Top` puts the text below the anchor, `Center` across it, **`Bottom` puts it above** |
| does the font size move it? | at `Center` yes, at **`Bottom` no**: a 10-point label draws to y 199 and a 30-point one *also* to y 199, growing upward |
| how big is a marker really? | scale 1 covers y 183..216 about a centre of 199.5 — radius **16.5**, which is `32/2 × scale` plus half the 2-pixel outline |
| is `CollisionDetection` honoured? | **no.** Eight labels three pixels apart: **763 px with it on, 763 with it off** |

The `VerticalAlignment.Bottom` result is the one that shaped the code. It pins the text's *bottom
edge* to the offset point, so the clearance arithmetic never has to know the font size — otherwise
every size change would need half a text height added back in.

### The change: no pin, because nothing needs to be asked

`LabelStyleNode` already receives the symbol on its `Style` pin — that is why the node exists, since
a layer takes one style and something has to merge the pair. So it reads `SymbolScale`, computes
`16 × scale + outline/2 + 4`, and lifts the label by that much. A patch adds nothing and gets the
right answer.

**No `SymbolStyle` upstream, nothing moves.** The rule keys on what is actually there rather than
on a guess about the geometry: a `VectorStyle` fill or an empty input leaves Mapsui's centred
default alone, which is where a polygon's label belongs.

### The test that says it, and why the previous one could not

`Adding_a_label_never_reduces_what_is_drawn` stays, but it cannot express this. Total ink can rise
while the marker is still half buried — a label overlapping the top of a disc adds text pixels
outside it and removes marker pixels inside it, and the sum goes either way.

So the new one counts only the pixels **inside the marker's own square**, and requires them
unchanged:

| | marker alone | with a label |
|---|---|---|
| scale 0.5 | 248 | 248 |
| scale 1 | 952 | 952 |
| scale 2 | 3718 | 3718 |

Not one pixel differs. Negative-tested against the finished code: removing the `Place` call turns
two tests red, and the clearance follows the marker rather than being a constant that fits one size
(offset **−13** at scale 0.5, **−37** at scale 2).

### `CollisionDetection` was a third dead property, and it was ours

We set it to `true`. It does nothing on our render path, and now it is not set at all, with the
measurement in the comment. Three in two days — `SymbolStyle.UnitType`, and this — is enough to
make the rule explicit: **before wrapping a Mapsui property, render it.**

The corollary matters just as much, and it is why the string scan is only ever corroboration:
`LabelColumn` also appears **zero times** in `Mapsui.Rendering.Skia.dll` and demonstrably works,
because the read happens inside `Mapsui.dll`. A zero in the scan is a reason to measure, never a
verdict.

**What this means for dense labels:** nothing declutters them. Two hundred labels overlap each
other wherever each one sits, and no pin fixes that. The real answer is to stop drawing them —
`IStyle` carries `MinVisible` / `MaxVisible`, so labels can appear only past a zoom level. Whether
that becomes a pin or its own node is deliberately left open.

199 tests.

---

## 2026-08-16 — two hundred markers behind two hundred white boxes

`SymbolStyle` shipped with ten tests, four of them counting actual pixels, all green — and no
symbol appeared in `HowTo Draw many features.vl`. A minimal probe (one point, `SymbolStyle`
straight into `FeatureLayer`) drew correctly through the real `Map → ToSkiaLayer` path, so both the
node and our rendering were fine. **The bug was in the composition, which nothing tested.**

### The measurement that named it

Bisected offline in seconds rather than in GUI rounds — a throwaway test rendering the same
combinations the patch builds:

| | before | after |
|---|---|---|
| 1 point, scale 2, no label | 3718 | 3718 |
| 1 point, scale 2, **with label** | 3292 | 3696 |
| 1 point, scale 0.5, no label | 248 | 248 |
| 1 point, scale 0.5, **with label** | **106** | **269** |
| 200 points, scale 0.5, no label | 29967 | 29967 |
| 200 points, scale 0.5, **with label** | **8666** | **26286** |

Adding a label *reduced* the drawn pixels by 71%. That is not a subtle number and it is not a
plausible one: **ink is monotone — drawing a word on top of a circle cannot leave less on the
canvas.** Something was painting white.

### The cause

`Mapsui.Styles.LabelStyle.BackColor` defaults to **opaque white**. Our node set `ForeColor`, `Font`
and `Halo` and never touched it, so every label painted a solid box centred on the feature it was
naming. Two hundred labels, two hundred boxes, two hundred markers gone. Fixed with
`BackColor = null` — we had already chosen the halo, and a halo and a box do the same job.

The 200-point case is still 12% under its no-label count, and that part is *not* a bug: with
markers 16 pixels apart, one label's white halo overlaps its neighbours' markers. It is legible on
screen; it is noted here so the number is not mistaken for a residue of the same fault.

### What the suite was doing wrong, twice

The first attempt at a composition test **passed against the broken code**, because its feature had
no attributes: the label had nothing to write, so nothing was painted, so nothing was covered. A
double that cannot exercise the failure is not a test of it.

What replaced it asserts the invariant rather than a number:

```
Assert.True(combined >= alone, "a label covered the marker")
```

Nobody would have written "the marker must be 952 pixels", but everybody can agree a label may only
*add* ink. Negative-tested — restoring `BackColor` turns it red on the spot.

### And the pin that was written, measured, and taken back out

The obvious next feature was a `Unit` pin: pixels for a marker, world units for a measurement.
Mapsui appears to offer exactly that — `Mapsui.Styles.UnitType { Pixel, WorldUnit }`, selected by
`SymbolStyle.UnitType`. It was implemented, and then rendered:

| | resolution 1 | zoomed in 2× |
|---|---|---|
| `UnitType.Pixel` | 1156 px | 1156 px |
| `UnitType.WorldUnit` | 1156 px | 1156 px |

All four identical — 34×34, a 32-pixel square plus its outline. The property is **inert**: the
string `UnitType` occurs **zero times** in `Mapsui.Rendering.Skia.dll` (three times in
`Mapsui.dll`, where it is merely declared). So the pin came out again, because **a pin that does
nothing is worse than no pin** — it is a promise the patch cannot keep, and it breaks silently.

The finding is kept as a test that goes red if a future Mapsui implements it, which is the only
event that could change the answer. The way to get a shape sized on the ground today is to
**buffer the point into a polygon** and style it with `VectorStyle`: it scales with the map because
it is on the map, and unlike a symbol it is pickable, intersectable and measurable. Mercator caveat
worth carrying — a "world unit" is a metre only at the equator and about 0.82 of one at Kyoto.

196 tests.

### Two launches lost to `--package-repositories`, and the script that ends it

Opening the patch by hand failed twice in ten minutes, each time with an error naming something
that was not wrong.

**First, with `dist\` alone**, thrown by VL's symbol loader before any window appeared:

```
The referenced symbol source 'Mapsui.dll' couldn't be found.
```

**Then with `dist\` and `deps\`:**

```
Missing package: VL.NetTopologySuite
The reference is ambiguous: Point   … 25 candidates out of NetTopologySuite.dll
```

The ambiguity is worth reading correctly, because it looks like a second, separate fault and is
not: with `VL.NetTopologySuite` absent there is no `NTS.Geometry.Point`, so VL matches the bare
.NET members instead and finds twenty-five of them. **One missing repository, two error messages,
neither naming it.**

There are **three** package repositories and every one is load bearing:

| folder | what it holds | who puts it there |
|---|---|---|
| `dist\` | VL.Mapsui itself | `pack.ps1` |
| `deps\` | Mapsui, Mapsui.Tiling, BruTile … | `build.ps1` |
| `..\vl-nettopologysuite\dist\` | the package the help patches *create* geometry with | packing that repo |

Every headless compile was green throughout, because `tools\Compile-HelpPatches.ps1` builds all
three. The hand-typed command came from `build.ps1`'s own "Next:" block, which named `dist\` alone.
**A script that prints the wrong instruction is worse than one that prints none** — its output
carries the authority of having just succeeded.

Both are fixed, and the second fix is the one that matters: the list now lives in
`tools\Open-HelpPatch.ps1` rather than in a hint, a README or anyone's memory. It resolves the
patch by name, refuses an ambiguous one, checks each repository exists (vvvv ignores a repository
that does not, which is exactly how a missing folder disguises itself as a missing package), and
refuses to start a second vvvv. **Getting the same command wrong twice is a script-shaped problem,
not a discipline-shaped one.**

---

## 2026-08-16 — the default point marker is a ring, and now you can fill it in

`SymbolStyle` is wrapped: `Shape` / `Scale` / `Fill Color` / `Outline Color`. It is the style **for
points** and replaces `VectorStyle` in the chain rather than joining it, because Mapsui's
`SymbolStyle` *derives from* `VectorStyle` — it inherits `Fill` and `Outline` and adds the shape and
the size.

### The measurement that sharpened an earlier one

On 2026-08-15 this log recorded that a `POINT` with a plain `VectorStyle` draws **180 px**, the same
as one with a `SymbolStyle`, and concluded "points are visible today; `SymbolStyle` buys *choosing*".
True, and it hid something. `SymbolStyle.DefaultWidth` is **32**, so a filled 32-pixel disc should be
about 804 px² — nowhere near 180. Measured rather than reasoned:

| | px |
|---|---|
| plain `VectorStyle` on a point (the fallback) | **180** |
| `SymbolStyle` with a fill | **952** |
| a filled 32 px disc, for arithmetic | 804 |

**The fallback draws a ring, not a disc.** 180 is what a 2-pixel stroke around a 32-pixel circle
comes to, and 952 is the disc plus that stroke. So "a point is already drawn" was accurate and
misleading in the same breath: against a busy basemap an unfilled ring is close to invisible, and
this node is five times the ink before anyone changes a colour.

Also pinned, because "scale" without a unit is a guess: **Scale 1 = 32 pixels**, and doubling it
quadruples the area — measured at **3.91×**, asserted as a ratio rather than a count because
antialiasing moves the exact number. The three shapes differ as they should: rectangle 1156 >
ellipse 952 > triangle 610, which is also the check that the shape pin reaches the renderer at all.

### Two decisions worth their reasons

- **`SymbolType.Image` is not in our enum.** It needs a `BitmapId` from Mapsui's `BitmapRegistry` —
  loading, ownership and disposal of an image — and none of that is a style decision.
- **Four input pins**, which `docs/RULES.md` says wants a reason: shape, size and two colours are
  what "what does a point look like" consists of. `SymbolRotation` would have been a fifth and
  belongs to data-driven markers, not to choosing one.

---

## 2026-08-16 — the install path, measured at last

The one assumption on the publishing path that had only ever been reasoned about: **does a
`<dependency>` in the nuspec actually mean the dependency gets installed?** Specifically
`VL.NetTopologySuite`, which every geometry help patch needs and which nothing in the working-tree
setup proves is reachable — `--package-repositories dist;deps;<sibling>\dist` hands vvvv every
folder we happen to have, and a user has none of them.

Measured with vvvv's own `NuGet.exe`, resolving `VL.Mapsui 0.0.1-alpha` from `dist\feed` into a
throwaway folder:

```
ok    Mapsui came along
ok    Mapsui.Tiling came along
ok    NetTopologySuite came along
ok    NetTopologySuite.Features came along
ok    VL.NetTopologySuite came along        <- the one in question
ok    Mapsui.Rendering.Skia came along
      (34 packages in total)
```

**It works**, and the folder it produces is `<id>.<version>\lib\…` — the same shape as vvvv's own
`%LOCALAPPDATA%\vvvv\gamma\nugets\`. So the installed folder can be handed straight to
`--package-repositories`, and the help patches that shipped *inside the package* can be compiled
against it. A red node in vvvv is an unresolved node, and an unresolved node fails the compile, so
that is the strongest evidence available short of publishing.

`tools\Test-Install.ps1` does both halves and is what `pack.ps1` now points at. It previously
pointed at `test\verify.ps1 -EndToEnd` in three places — **a script that does not exist**. A tool
telling you to run something that was never written is its own small lesson: the instruction was
plausible, printed on every pack, and had never been followed.

### What it still does not prove

- that the patches **run** — resolution and node existence only; a GUI round is still the check
- that **nuget.org behaves like a local folder feed** — indexing delay and prerelease resolution
  rules differ, and that gap can only be closed by publishing

### An ordering constraint that publishing makes irreversible

`VL.Mapsui` declares `<dependency id="VL.NetTopologySuite" version="0.0.1-alpha" />`, and
VL.NetTopologySuite is **not on nuget.org** (its repository has no tags at all). Publishing
VL.Mapsui first would put a package on nuget.org that nobody can install — and a version there can
be unlisted but never deleted. **VL.NetTopologySuite goes first**, and doubles as the cheap test of
the nuget.org half: it has fewer dependencies and less to go wrong.

---

## 2026-08-15 — two hundred features from one ForEach, and the yellow pad explained

`HowTo Draw many features.vl` drew three, each costing its own `Landmark.Create` node — which proves
the type and not the name. It now generates **Count** of them (200 by default) from two
`RandomSpread`s through a hand-authored **ForEach region**, and the patch does not grow with the
data.

### The region serialization, since regions are the one construct that breaks silently

Verified across **2,920 shipped `ForEach` regions**:

```xml
<Node Bounds="x,y,w,h" Id="…">                       <!-- regions carry FOUR-value Bounds -->
  <p:NodeReference LastCategoryFullName="Primitive" LastDependency="Builtin">
    <Choice Kind="StatefulRegion" Name="Region (Stateful)" Fixed="true" />
    <Choice Kind="ApplicationStatefulRegion" Name="ForEach" />
  </p:NodeReference>
  <Pin Id="…" Name="Break" Kind="OutputPin" />        <!-- exactly one, in 2920 of 2920 -->
  <ControlPoint Id="…" Alignment="Top" />             <!-- one per spliced input spread -->
  <ControlPoint Id="…" Alignment="Bottom" />          <!-- one per collected output spread -->
  <Patch Id="…" ManuallySortedPins="true">
    <Patch Name="Create"/><Patch Name="Update"/><Patch Name="Dispose"/>
    …inner Nodes only…
  </Patch>
</Node>
```

- **A control point Id is one graph node**: the outer link points *at* it, the inner links come
  *from* it. There is no "item" element and **no attribute marks a splice** — splicing is purely
  topological, and `VL.Lang`'s `IsSplicer` / `SplicerControlPoint` never reach the file.
- **Every link lives in the enclosing patch's list**, outer, inner and border-crossing alike. A
  region's `<Patch>` contains no `<Link>` and no `<Canvas>`.
- **A value that must not be spliced crosses directly**, outer pin → inner pin, no control point.
  1,844 shipped links do this; there are **zero** direct inner→outer links, so getting a value out
  must go through a Bottom control point.
- A Bottom control point paired to a Top one by `IsFeedback="true"` becomes a fold instead. Leave it
  unpaired and it collects a `Spread<T>`.
- `Index`, `Keep` and `Break` are optional `<Pin>`s of the region's inner `Update` fragment, not of
  the region node.

Copied from `packs\VL.Stride\help\Misc\Example World Cities.vl` (region `CJC9JEn2v8CPwY46s8RHrJ`),
which is the exact precedent: a spread in, a **record built per item**, `Spread<TheRecord>` out.

The generated C# is what the design claimed:

```csharp
while (enumerator_16.MoveNext() && enumerator_18.MoveNext())   // the two spreads zip
{
    double X_22 = (double)splicer_17;                          // VL widens Float32→Float64 itself
    var Result_24 = GeometryNodes.Coordinate(x: X_22, y: Y_23);
    var Output_28 = Landmark_R.Create(…, Geometry_In: Result_26);
    builder_29.Add(Output_28);                                 // the Bottom splicer is a builder
}
this.Landmarks = output_30;                                    // all of it inside __Create__
```

The float-to-double question was left for the compiler to settle and it settled it: an explicit
`(double)` cast appears, so no conversion node was needed.

### Deleting elements creates dangling references of its own

Removing the three old chains removed the `Cons` node, which made the Create fragment's seed link
dangle, which the dangling-link sweep then deleted — leaving
`ParticipatingElements="HP6tjLsgFQVMTwxcjYZR08"` pointing at nothing. Caught by validating
`Patch@ParticipatingElements` afterwards, which only exists because the previous round added it.
**A cleanup pass needs the same validation as an edit pass.**

### The yellow pad: `This field could mutate at runtime.`

Read out of `VL.Lang.dll`. It is emitted by `PatchedSlotSymbol::CollectMessages` with severity
`ldc.i4.2` = **Warning** (`.warning { stroke: #FFB200 }` in the shipped stylesheet), from the
predicate *"the slot is in a Record AND its type is classified mutable"*. An imported .NET `class`
is mutable unless it is a C# `record`, is assignable to `DynamicEnum`, or its **name starts with
`Immutable`** — a literal `String.StartsWith` in `ImportedConcreteTypeSymbol::GetKind`. NTS
`Geometry` is none of those, and VL is factually right: `SRID`, `UserData`, `Apply`, `Normalize`
all mutate.

**It is advisory and nothing reads it but the editor.** `ViolatesImmutability` is referenced from
exactly one place in all of `VL.Lang.dll` — that diagnostics pass. No codegen path consumes it.
Shipped records do this constantly: `VL.Skia`'s `SkiaPaint.Shader : SKShader`, HDE widgets holding
`SKImage`, `VL.TPL.Dataflow`'s record holding a Stride `Texture`, `ColorTheme.Custom Colors :
Dictionary`.

The one real hazard is **serialization**, and the one thing shipped code does about it is tag the
slot `NonSerialized` — `VL.Skia` does exactly that on `SkiaPaint.Shader`. `Landmark.Geometry` now
carries it. There is no way to suppress the mark itself short of an "Immutable Forward" of
`Geometry`, which would change type resolution globally for cosmetics; not worth it.

The real consequence to respect is aliasing: VL records have **no `Equals` override**, so they
compare by reference, and two `Landmark`s made from one share the same `Geometry` instance. Mutate
it and both change while every change signal downstream stays quiet.

---

## 2026-08-15 — a patched record has two shapes, and the exported one is the lie

`HowTo Draw many features.vl` drew nothing. The `Status` output built into `ToFeatures` said what
CLR reflection could see of a `Landmark` record **inside the vvvv editor**:

```
Landmark_R has no property of type Geometry - it has
__State:Object, Context:NodeContext, Identity:UInt32, __Program__:VLObjectProgram
```

No `Name`, no `Type`, no `Geometry`. **In the editor a patched record keeps its values inside
`__State` and exposes no CLR members for them at all.** Only `IVLObject.Type.Properties` can see
them.

### Why reading the generated C# did not catch it

Because `vvvvc` emits the *other* shape. The exported `Landmark_R` has

```csharp
public string Name;
public n12.Geometry Geometry;      // n12 = NetTopologySuite.Geometries
this.Geometry = Geometry_In;       // Create really does store it
```

so every check this repository trusts said the record was correct — and it was, in the form that
was checked. **One record, two runtime shapes; the editor's is the one that has to work, and it is
the one `vvvvc` never shows you.** That makes six recorded cases of a green check that could not
have gone red (`docs/RULES.md`, "Working style") and the first where the false proof was *reading the
generated code*.

### The rule that follows

**Read a patched value through `IVLObject`, never through `System.Reflection`.** This is not a style
preference: it is why all three shipped libraries that consume user records —
`VL.Serialization.MessagePack`, `VL.ImGui.Editors`, the built-in `Serialize` — use `IVLPropertyInfo`
and none uses CLR reflection. That was noticed a round earlier and mistaken for taste.

`ToFeaturesNode` now picks its reader from the first *value*, not from `typeof(T)`:
`IVLObject` → `Type.Properties` (using `IVLPropertyInfo.Type.ClrType` to find the geometry, so a
null first instance still resolves); anything else → reflection, which still serves imported .NET
types and exported records.

### The test double was easier than the real thing, so it tested the wrong thing

`ToFeaturesTests`' fake record had real public fields. CLR reflection found them, the test passed,
the patch drew nothing. The double now mirrors the editor: values in a private `_state`, public
surface limited to `__State` and `Identity`. **Negative-tested after the fix** — removing the
`IVLObject` branch turns it red, which the old double could not do.

---

## 2026-08-15 — a thousand features, and the number that answers the whole question

The question behind the question: *a user with hundreds or thousands of features cannot wire a node
per feature — does a rigorous record definition help, and should this package offer that?*

### Two numbers settle it

1,000 features of 500 vertices each, through `FeatureLayerNode.Update` (`ScaleTests`):

| | ms/frame |
|---|---|
| the same feature objects every frame — a spread built once | **0.013** |
| new feature objects every frame, saying the same thing | **52.9** — of which **43.3 building them**, **9.6 comparing them** |

**A factor of four thousand, decided entirely by whether the patch builds its data once.** Nothing
inside these nodes can recover it; a patch that rebuilds a thousand features per frame has spent two
and a half frames before anything is drawn.

**The planned optimisation was dropped because of this measurement.** The plan called for a
spread-level `ReferenceEquals` fast path in `FeatureLayer`. Unnecessary: `SameFeatures` already opens
with a per-*item* `ReferenceEquals`, and a spread built once hands over the same items even when the
enclosing array is rebuilt — hence 0.013 ms. The fast path would have saved an 8 KB allocation and
bought a new way to be wrong.

**The first version of that benchmark was itself wrong**, and instructively so: it reused the same
feature objects in the "expensive" case too and reported 0.013 ms for both rows. A benchmark that
does not do the expensive thing reports that the expensive thing is cheap.

### Why identity is the whole story

Read out of the IL: `CacheManager.InputsChanged` compares with `ValueTuple.Equals` →
`EqualityComparer<T>.Default`. `Spread<T>` is a **class with no `Equals` override** — verified, two
`Spread<int>` over `{1,2,3}` compare `False` — so that is `ReferenceEquals`. `Changed` and
`ChannelFlange.CopyFromUpstream` reduce to the same thing. **There is no version, revision, dirty
flag or invalidate on any VL data type**; `IChannel.Revision` and `IVideoSource2.ChangedTicket` are
the only counters in VL.Core and both are subsystem-specific.

The contract the ecosystem runs on is therefore *immutable values from producers that are cached, so
they hand out the same instance*. VL.Skia states it in its own help: *"Usually it's better to put all
the path construction nodes into a Cache region, so that the path will be rebuilt only on changes."*
VL.Stride's buffer nodes wrap allocation in `Cache` and gate upload behind an explicit `Apply` pin.
VL.Buffers copies unconditionally.

**`SameFeatures` is unique in the whole install** — no other C# node library structurally compares an
incoming collection. It exists because our `Feature` is a static node that mints a new object every
frame, which is exactly the contract the ecosystem expects producers to keep. It stays as the
fallback that cured the flicker; the fix for scale is upstream, in how the patch builds its data.

### So the record is not a matter of taste

A record spread built once keeps its identity; three hand-wired `Feature` chains do not. That makes
`ToFeatures` + a record the shape that scales, and `HowTo Draw many features.vl` the patch that says
so with the two numbers in it.

### The four ways to accept a user's own type, and what each costs

| | user pays | we pay |
|---|---|---|
| **reflection over a generic `T`** ← chosen | nothing: name a slot `Geometry` | one C# node, fully testable without vvvv |
| C# interface | **one getter operation per property** — a Slot does *not* satisfy a C# property member (proved on `PersonEditor`, `EditMode`, `IReadOnlyTreeNode`) | one interface |
| `.vl` interface declaring `Split` | nothing — a record's auto-`Split` satisfies it (the `ITooltip` pattern in VL.HDE) | hand-written interface plus patched glue, and **it cannot be a C# pin type** |
| adaptive node — VL's real type class | one matching operation | **declaration must live in a `.vl`, no documentation exists anywhere**, and the marker that makes an operation adaptive is not visibly serialised |

Adaptive nodes are genuinely VL's answer to "any type that can do X" — 151 `IAdaptive*` interfaces in
`VL.CoreLib.vl.dll`, compiled to C# 11 `static abstract` members plus witness structs, and
third-party packs (VL.AlchemX, VL.Elementa, VL.Kairos) declare their own. `VL.ImGui`'s
`CreateObjectEditor (Adaptive)` is structurally exactly our case. It was still the wrong choice here:
a mechanism with no documentation, whose declaration rule we would have to reverse-engineer, in a
package aimed at people new to vvvv.

### Three of my own mistakes this round, all caught by something other than me

- **`Landmark is no Feature [NetTopologySuite.Features]!`** — rewiring the patch left the old
  `Cons → FeatureLayer.Features` link in place, because **both of its endpoints still existed**, so a
  dangling-link check could not see it. The layer had two sources of different types. Caught by
  `vvvvc`. The lesson for the validation: *a link can be wrong without being dangling.*
- The benchmark that measured the short circuit instead of the comparison, above.
- Claiming "220 `[ProcessNode]` types, 92 generic" from a scan that counted DLLs present at two
  paths twice. The de-duplicated figures are **110 distinct, 46 generic**.

---

## 2026-08-15 — records vs the attribute dictionary, and what the ecosystem actually does

The question was whether VL's **records** should replace the `Dictionary` `Add` chain that
`HowTo Label your data.vl` uses to build a feature's attributes. Asked out of curiosity rather than
dissatisfaction, so the survey came before any opinion. Measured across the shipped assemblies and
**1,558 `.vl` files** (815 shipped, 743 installed).

### The answer is "keep the dictionary, and add one node"

Three things said so, none of them recalled:

- **The Gray Book's design guidelines already describe the current shape.** *"If the datatype you
  create is more or less used as a container for a bunch of properties, it is often useful to have a
  pair of join/split nodes."* `Feature` + `Split` is that pair.
- **The ecosystem's flagship data example does exactly what our help patch does.**
  `packs\VL.Stride\help\Misc\Example World Cities.vl` defines record `City` with typed slots **and a
  `Dictionary<String,String>` slot side by side**, and builds the dictionary with `Dictionary.Add`
  and hard-typed string keys — the CSV header row is thrown away (`Skip 1`). Records and
  dictionaries are not rivals there; they are two halves of one model.
- **No node anywhere converts a record into named key/value pairs.** Not in 1,558 `.vl` files, not in
  any DLL. `VL.ExtendedTutorials` states the prevailing advice outright: *"Don't mess around with
  generics just code it to handle your datatype directly."*

The dictionary has to stay because Mapsui's feature *is* a bag of named values, `LabelColumn` is a
runtime string, and a GeoJSON or Shapefile reader learns its columns when it opens the file. A
record cannot describe that. What a record can do is remove the retyping one step earlier — hence
`ToAttributes`.

### Three shipped libraries read a user's record, and all three do it the same way

`VL.Serialization.MessagePack` (`IVLObjectFormatter<T>`), `VL.ImGui.Editors` (the property grid), and
the built-in `Serialize [Serialization]`. **A generic `T` pin plus `IVLTypeInfo` / `IVLPropertyInfo`
— never an `object` pin.** `ToAttributes<T>` copies that shape.

An earlier reading of the same evidence said "nobody consumes `IVLObject`, so there is no precedent".
That was true of the *pin type* and wrong about the *pattern*: the precedent is generic `T`, and the
reflection happens inside.

### The name question, settled by the compiler rather than by a GUI round

A patched record's property `Some Field` becomes a **public field** `Some_Field` carrying
`[VL.Core.Import.Name("Some Field")]` — verified on a real compiled record (`ColorTheme_R`). Which
of `Name` / `OriginalName` / `NameForTextualCode` to key on was going to need vvvv, until the build
answered it: **`IVLPropertyInfo.Name` is `[Obsolete]`**, and the message reads *"Got replaced by
NameForTextualCode. Also consider using OriginalName, which can contain spaces."*

So `OriginalName` it is. `Serialize [Serialization]` writes the escaped form instead
(`<ADSR_Settings Attack_Curve="Expo" …>` in its shipped sample output) — but only because an XML
attribute name cannot contain a space. A dictionary key can, and the point of the node is that the
name read off the record is the name that can be looked up. Negative-tested: keying on
`NameForTextualCode` turns 3 tests red.

### `AppHost.CurrentOrGlobal` is null outside vvvv

Measured. It rules out `TypeRegistry` for anything that has to stay testable — but `IVLObject.Type`
is an instance property the object carries, so the node needs no `AppHost` and a hand-written
`IVLObject` double covers the mapping with no runtime. **The double is honest about its limits:** it
tests our key selection, not VL's.

### Hand-authoring a record in `.vl`

`Create` and `Split` are **real patched operations with wired bodies, not auto-generated** — checked
across 203 shipped records with slots, and zero of them have slots without links. Per property: 1
`Slot`, 1 `Pad SlotId`, 2 `ControlPoint`, 4 `Link`, 2 `Pin`. The `Landmark` record here was copied
whole from `VL.ExtendedTutorials`' `MyDataRecord` and edited down, per the rule that copying a proven
patch beats composing one.

Two reference kinds appear that no earlier patch here had, so the validation grew to match:
`Pad@SlotId` and `Fragment@Patch` must both resolve, alongside link endpoints.

---

## 2026-08-15 — picking, and four facts read off Mapsui before anything was designed

`Pick` is the first node here that hands something **back**. Everything before it took data in and
drew it. The design was settled by measurement rather than by reading Mapsui's examples, and every
number below comes from a test that is now in the suite (`MapsuiHitTestFacts`), so a Mapsui upgrade
cannot change any of them quietly.

### The four measurements, and what each one decided

| measured | result | what it decided |
|---|---|---|
| `ILayer.IsMapInfoLayer` | **defaults to `false`**; with it off, a hit on the dead centre of a square returns no feature and no error | `FeatureLayer` sets it to `true`, rather than leaving a pin nobody would know to look for |
| the hit edge | screen x 300 hits, **301 misses** — the geometry exactly | `Pick` promises no tolerance |
| Mapsui's `margin` | **0, 4, 8, 32 all miss** five pixels outside a polygon | not exposed as a pin: a tolerance that does nothing is worse than none |
| a miss | still carries `WorldPosition` | `ScreenToWorld` is its own node, not an output of `Pick` |

The first of these is the important one. It is a **silent** failure: no exception, no log line, and a
result — "nothing is there" — indistinguishable from an honest miss. Exactly the class this
repository keeps paying for, and the fifth instance of it recorded here.

### The node has no Pressed pin, deliberately

`Pick` answers about a **position**, not about a click. Gate it with `Sample and Hold` on
`Left Pressed` and it becomes click-to-select; leave it alone and it is hover. This is the rule
already applied to `Drag.Dragging` and to `Click`, and it is what the note of 2026-08-14 was about —
*"把点击的事件在内部消化了肯定是有问题了"*.

### `Split` exists because `Pick` was unreadable without it

Caught while writing the help patch, not while writing the node: `Pick` returns an NTS `Feature`,
whose attributes live in an `IAttributesTable` — **and VL has no nodes for that type**.
VL.NetTopologySuite has none either; it wraps geometry only. So the node would have handed a patch
the very thing that makes a feature interesting, with no way to open it.

`FeatureNodes.Split` converts them to VL's own `ImmutableDictionary`, where `TryGetValue` is waiting.
It is the exact inverse of `Feature`, which is why it is named `Split` — the convention
VL.NetTopologySuite already uses for taking a `Coordinate` apart.

**The test that would have caught it asserts on the attribute, not on the feature object.** A test
that had only checked `Assert.NotNull(picked)` would have passed all the way to the GUI.

### `MouseState.Position` is in device pixels — confirmed on screen, and it had never been tested

`Pick` takes view pixels, and so do `Drag` and `Click`, which have shipped since 2026-08-14 wired
straight to `MouseState.Position` with no conversion. That wiring was never actually *verified*:
**dragging cannot detect a scale error**, because it uses only the difference between two positions,
so a position in VL's ~2.8-by-2 unit space would have dragged the map slowly rather than wrongly.
The widget `Click` was weak evidence — the zoom buttons are ~40 px, so a large error would have made
them unclickable — but nothing had ever depended on an absolute pixel being right.

Picking does. The hit edge is exact, so a coordinate space that is off by any factor misses
*everything*, always, silently. Pointing at a shape and reading its name back is therefore the first
real test of that assumption, and it passes: the labels appear under the pointer.

Worth keeping as a pattern rather than as a fact about the mouse: **a green result can be produced by
a design that cannot fail.** Drag was never evidence for the coordinate space, and treating it as
evidence for three weeks would have been the easy mistake.

### The projection boundary only worked one way

`ToMercator` existed; `ToLonLat` did not. Geometry could get in and not back out — which nothing
noticed for as long as nothing came back. A picked feature arrives in degrees now, the same
coordinates it was written in.

---

## 2026-08-14 — attributes in a patch, and four patches that shipped switched on

### A patch can build the attribute dictionary, and this was not obvious

`Feature`'s `Attributes` pin wants an `ImmutableDictionary<string, object>`, and until now nothing
in a patch could produce one — which is why every example here had geometry and no attributes, and
why `LabelStyle` had no example at all: **a label names an attribute, so a patch that cannot make
attributes cannot demonstrate labels.**

The answer is `Collections.Dictionary`'s `Add`, and the part that had to be measured is what happens
to its **unconnected `Input`**. Compiled a throwaway probe rather than reasoning about it, and read
the generated C#:

```csharp
ImmutableDictionary<string, Object> Input_2 = __v_PSWf5hJTnDxqOO1xxFnlPe;
public static ImmutableDictionary<string, Object> __v_… = Dictionary._Operations_.CreateDefault<string, Object>();
var Result_5 = FeatureNodes.Feature(geometry: Geometry_4, attributes: Output_3);
```

Two facts in three lines. An unconnected `Input` is the **type's default**, an empty dictionary — so
a chain of `Add`s starts from nothing without a node to make the nothing. And VL **propagated the
expected type upstream**: nothing in the patch says `<string, object>`, the `Feature` pin does, and
the generic `Dictionary` node was resolved from the pin it feeds rather than from its own inputs.

Worth stating why the C# was read at all when the exit code was already 0: an unresolved type in a
`.vl` compiles **silently** here (2026-08-13), so an exit code proves the file parsed, not that the
node it names exists. The generated C# naming `FeatureNodes.Feature(attributes: …)` is the proof.

`HowTo Label your data.vl` came out of this — two features, one style, two labels, and the whole
point on screen: `Attribute` names a column rather than carrying text, so a third feature would
label itself.

### Four help patches shipped with `Enabled` switched on

Rule 2 of this repository is that anything which fetches ships **off**, because opening a document
in vvvv runs it. The nodes obey it — `enabled = false` in C# — but **the IOBox in the patch
overrides the node**, and four of the six patches carried `Value="True"`:

```
HowTo Draw your own shapes.vl   True     <- and its own description says "Enabled starts OFF"
HowTo Label your data.vl        True
HowTo Show a map.vl             True
HowTo Stack several layers.vl   True
```

**The capital `T` is the tell.** Every pad written by hand in this repository says `false`; vvvv
writes `True`. So this was not a decision anyone made — it is a GUI round switching the map on to
look at it, and vvvv saving that along with the window positions. The same mechanism that rewrites
`NugetDependency` versions on save, which `tools\Normalize-HelpPatches.ps1` already existed to undo.

Fixed there rather than by hand, because a hand fix would last exactly until the next GUI round.
`Comment="Enabled"` is the tile-layer toggle in every patch here and nothing else, so the rule can
be that precise. **Negative-tested in the order that proves anything:** `-Check` was run *before*
the fix and printed the four files and exited 1; after the fix it exits 0.

### The headless compile needs two things lined up, and only ever had one

Every help patch failed to compile this round, all seven identically, and the package had not
changed. Two different errors depending on what was passed:

```
--package-repositories dist        NU1101: package VL.Mapsui not found      (sources: nuget.org, …)
--package-repositories dist\feed   VL.Lang.CompileException: Missing package: VL.Mapsui
```

They are not two attempts at one setting; they are **two mechanisms that both have to be satisfied**.
`--package-repositories` is how *vvvv* finds a package **folder** (`dist\VL.Mapsui\`). vvvvc then
generates a `.csproj` with a `PackageReference` and runs an ordinary **NuGet restore**, which knows
nothing about that flag and needs the **nupkg** (`dist\feed\`).

**It only ever appeared to work because of a stale package.** Restore was quietly satisfied by
`%USERPROFILE%\.nuget\packages\vl.mapsui`, left over from an earlier `pack.ps1`. `build.ps1` evicts
that on purpose — it is what once made vvvvc insist a node did not exist hours after it was
written — so running `build.ps1` without `pack.ps1` removed the only thing that had been holding
the compile up. A green check resting on a cache nobody named is the same class of false proof this
repository keeps finding.

Fixed by `tools\Compile-HelpPatches.ps1`, which passes `dist\` as the repository and drops a
`NuGet.config` pointing at `dist\feed\` at the output root, where restore finds it by walking up
from the generated project. Both mechanisms, named, in one place.

### Two mistakes of my own, both caught by `vvvvc` rather than by me

- `[Pin(Name = "URL Template")]`. Without it the pin reads **`Url Template`** — VL builds a pin name
  by splitting the C# parameter at its capitals, and `urlTemplate` cannot carry an acronym through
  that. The patch named the pin correctly and the compile failed on the node not having it.
- `Result`, not `Output`. A `[ProcessNode]`'s return pin is `Result`; `Output` is what a fluent
  static operation returns. Written from memory, wrong, and the compile said so.

Both are in the class this repository keeps re-learning: **the pin names in a hand-written `.vl` are
a claim about the C#, and only a compile checks the claim.**

---

## 2026-08-14 — a shape on a map, and three defects the screen found first

`HowTo Draw your own shapes.vl` draws a polygon over OpenStreetMap, the shape stays on its ground
while the map is dragged and zoomed, and `Layers Built` stays at 1 throughout. The geometry comes
from **VL.NetTopologySuite**, a sibling package: `Read WKT` turns a string into an NTS `Geometry`,
`Feature` carries it, `FeatureLayer` draws it. **Nothing in VL.Mapsui creates geometry**, and that
boundary held — the example needed a second package rather than a shortcut node.

Every one of the three defects below was found by looking at the screen, and each was invisible to a
green test suite.

### 1. The map flickered, and the cause was a missing value semantics

`Feature` is a static node, so VL evaluates it every frame and it returns a **new object every
frame**. `FeatureLayer` compared features by reference, so every frame looked like a change: the
layer was rebuilt, the `Map` was handed a new layer and rebuilt in turn, and the whole map
flickered.

**Why the old `Geometry` node never had this:** it compared *geometries*, and
`NetTopologySuite.Geometries.Geometry` **overrides `Equals` with value semantics**.
`NetTopologySuite.Features.Feature` does not. Moving the pipeline from geometries to features
silently dropped the comparison that had been holding it up.

Fixed two ways at once, and both were needed:

- **compare by value** — `Geometry.EqualsExact` plus the attributes, which is far cheaper than
  reprojecting and rebuilding Mapsui's features
- **keep the layer object and replace its contents** — `MemoryLayer.Features` is settable, and the
  layer's *identity* is what a `Map` compares. `Layers Built` now stays at 1 for the life of the
  patch and `Features Sets Built` counts content changes separately

### 2. A test that did not test its own fix

Reverting the value comparison left **all 115 tests green**. Keeping the layer alive makes
`LayersBuilt` 1 whatever the comparison does, so the assertion was measuring the wrong thing. Only
after the assertion moved to `FeatureSetsBuilt` did the negative test fail as it should.

*A check that has never gone red is not a check* — and this time the check went red, was fixed, and
still tested nothing. Run the negative test **after** the fix, not only before it.

### 3. The example contradicted itself

The patch pinned the view to Kyoto with `CenterOn` while the polygon sat in **Tokyo, 350 km away**,
in a window about 8 km wide. The shape was simply off screen whenever the basemap was on — which
read on screen as "the basemap follows the zoom and the geometry does not", and as "toggling the
tile layer fixes it" (it changes the layer set, which calls `Map.Refresh`).

Two theories were killed cheaply before that was understood, and are recorded so nobody re-opens
them: `MemoryLayer.Extent` is `Features.GetExtent()`, recomputed on every access, so replacing
features in place cannot leave a stale extent; and `MapRenderer` holds no viewport-keyed cache of
rendered geometry.

**`CenterOn` and `ZoomToLevel` are operations, so a patch holding them re-pins the view every
frame and the map cannot be dragged at all.** They are the lesson in `HowTo Show a map`; they have
no place in an example whose whole claim is that a shape stays glued to the ground. The starting
view now comes from the `Map` node's `Initial` pins, applied once through `Home`, and the patch
carries `Drag` and `ZoomByWheel` so there is something to test the claim with.

### Using nodes from another package, measured

- **A document must declare `NetTopologySuite` itself** to use NTS nodes. VL.Mapsui declaring it is
  what lets *our* node signatures name NTS types; it does not extend to a patch. Without the line
  the node is `Not found`; with it, it resolves.
- Six rounds of hand-written XML for raw NTS types ended at `The reference is ambiguous` —
  `WKTReader` has three constructors and hand-written XML cannot pick one. **Static members work
  and their output pin is named after the member** (`GeometryFactory.Default`'s pin is `Default`,
  not `Result`). The sibling package made all of it unnecessary: its help patches were placed in the
  GUI, so their node XML is correct by construction and was copied verbatim.
- **VL.Mapsui's nuspec now depends on VL.NetTopologySuite.** Surveyed first: 25+ shipped packs
  declare VL-to-VL dependencies, *and* help patches routinely reference packs their nuspec does not
  (VL.Skia's help uses VL.ImGui; VL.Audio declares no VL dependency at all and its help uses
  VL.Stride). The second only works because those ship inside vvvv. Ours does not, and a missing
  document dependency is **not** fetched automatically — The Gray Book's referencing page says it
  shows red and offers to install on rightclick.

### Still missing, and every geometry example will want it

**There is no way to say "put the view where the data is".** Mapsui has `ZoomToBox` and a layer
knows its `Extent`. Next navigation node.

---

## 2026-08-14 — geometry, style and layer become three things

An ecosystem architecture arrived in writing, and the audit against it found one node genuinely
wrong-shaped: `Geometry` did geometry, style and layer in a single node. It is now three, and the
old node is the three composed rather than a fourth implementation of the same thing.

```
NTS Geometry ─┐
              ├──► Feature ──┐
attributes  ──┘              ├──► FeatureLayer ──► Map
             VectorStyle ────┘
```

### The feature type is NetTopologySuite's, and that was a decision not a default

`NetTopologySuite.Features.Feature` — geometry plus an `AttributesTable`, nothing about rendering —
already existed, is mature, and was **already shipping transitively in `deps\` as 2.1.0** without
being declared anywhere. Inventing a `VLFeature` would have made this package the definition of the
whole domain; using Mapsui's own feature would have made the renderer the definition.

Declaring it mattered and is the reason to write this down: **compiling against a transitively
present assembly proves nothing about whether VL can resolve the type.** It needs the package
declared in the csproj, the nuspec *and* `VL.Mapsui.vl`'s `NugetDependency` list, or the node is
built with no working pins and every link to it is dropped in silence. Verified the only way that
counts — by reading the generated C# of a patch that uses it:

```csharp
using n15 = e232::NetTopologySuite.Features;
var Result_29 = n14.FeatureNodes.Feature(geometry: Output_27, attributes: Attributes_28);
n17._Operations_.Cons<n15.Feature>(…) → Spread<n15.Feature>
var Result_42 = FeatureLayer_40.Update(features: Features_34, style: Result_39, …);
```

Attributes arrive as `ImmutableDictionary<string, Object>`, which is what VL's own `Dictionary` is
underneath — also read off the generated code rather than assumed.

### A third reason for a node to hold state

The rule was "anything holding a resource is a process node". `VectorStyle` holds nothing and is
one anyway, because **its identity is compared downstream**:

- a layer treats a new style object as a change and rebuilds
- Mapsui keys its rendered-geometry cache on the style object — `IFeature.RenderedGeometry` is an
  `IDictionary<IStyle, object>`, so a fresh style every frame is a fresh key every frame, on every
  feature

Negative-tested by removing the cache so a new style is built each frame: **7 tests red**, including
all three feature-count ones.

### Feature counts, which the architecture document asked for

100 / 1,000 / 10,000 features, 60 frames each: one layer built, one style built, at every size. The
point is not speed — it is that a lifecycle mistake only becomes visible when the count is large
enough to hurt, and by then it looks like "the map is slow" rather than like a bug.

### `[SkipCategory]`, not `[Name("")]`

A named static class becomes a category level of its own, so naming the feature node's class would
have put the node one level away from where it belongs and it would have failed to resolve — the
trap already recorded for `MapInfoNodes`, walked into again and caught by reading that note.

### Also settled

- `docs/ARCHITECTURE.md` now exists: the pipeline, the NTS boundary, the dependency direction, and
  the three reasons a node holds state. It was the one document genuinely missing.
- The ecosystem decision: **VL.GIS is frozen** — no new features there, contents move to focused
  packages over time, and the published `0.2.0-alpha` stays where it is because a published version
  can never be deleted.
- Read "MapControl" in that document as "`ToSkiaLayer` + VL.Skia's `Renderer`". `Mapsui.UI.*` are
  the WPF / Avalonia / MAUI hosts; **vvvv is the host here**, which is why they are on the
  will-not-wrap list.

---

## 2026-08-14 — widgets, and a click that had to be watched rather than argued about

Three widget nodes: `ScaleBar`, `Attribution`, `ZoomButtons`. All three confirmed on screen, and
**the zoom buttons respond to a click** — which is the part that was worth the care, because it was
the only claim in the batch that could not be settled by a test.

### What the probe answered before any code was written

Whether a widget draws at all depends on the renderer having one registered, and that **cannot be
asked in PowerShell** — constructing a `MapRenderer` needs SkiaSharp's native library. The test
project can, so the first thing written was the question:

```
WidgetRenders: 9
    BoxWidget  ButtonWidget  EditingWidget  Hyperlink  MapInfoWidget
    MouseCoordinatesWidget  ScaleBarWidget  TextBox  ZoomInOutWidget
```

**`PerformanceWidget` is not among them**, which contradicts what `docs/MAPSUI-SURFACE.md` claimed
("every one below has a Skia renderer") and is now corrected there. Wrapping it means registering a
renderer by hand — the reason it is not in this batch.

### The trap, and the shape of the test that catches it

`Map.Widgets` is a `ConcurrentQueue<IWidget>`: append only, no removal. A widget node written as a
static operation would enqueue sixty widgets a second and **nothing could ever take them out**. So
every widget test is a frame loop that counts what ended up on the map, the same shape as the tile
layer tests. Negative-tested by making the enqueue unconditional: 3 tests red immediately.

`Enabled` is therefore how a widget goes away, not removal — which is worth saying on the pin,
because it is the opposite of how everything else in a patch behaves.

### Clicks: two inferences that agreed, and one reading that settled it

A widget draws itself where only the renderer knows, so only the host can route a press to it.
Whether our press arrived in the right units was **inference from two independent directions**:
`IProjectionSpace.MapFromPixels` documents a notification's position as being in pixels, and
`DragNode` says "a position in view pixels", consumes `MouseState.Position`, and pans correctly.

Both pointed the same way and neither is a reading. The overlay now prints

```
widgets    3, 3 placed by the renderer
last press 412, 88  taken by a widget
```

which separates the three ways a button can look dead: the notification never arrived, it arrived
in the wrong space, or the renderer had not laid the widget out yet (`Envelope` is null until it
has drawn once). Confirmed in the GUI: the buttons zoom, and dragging away from them still pans —
the second half matters just as much, because a widget that swallowed every press would break the
map quietly.

### Corrected the same day: the press is wired, not swallowed

The first version handled the press inside `MapsuiLayer.Notify` and offered it to the widgets. It
worked, and it was wrong — **it decided for every patch that a left press is what clicking a widget
means**, which is the item this repository's own rules list as never to be bundled, next to what the
mouse means for panning. Written down, then broken in the same file that argues against it.

The reference that settles it is in vvvv itself, in `VL.Skia\help\Overview\Explanation Mouse and
Keyboard.vl`, on a comment pad:

> *"The Mouse and Keyboard nodes need to be connected to the Renderer they want to interact with"*
> *"Mouse's 'World Position' is used to translate the Layer."*

The mouse is a value you wire. VL.ImGui does swallow notifications inside its layer — checked, its
`ToSkiaLayer.Update` has pins for Widget, Fonts, Style and no input pin at all — but that is a GUI
toolkit whose whole purpose is to consume input, not a map that a patch drives.

So `Click [Mapsui.Widgets]` takes `Map, X, Y, Pressed`, the same shape as `Drag`, and
`MapsuiLayer.Notify` returns false again.

**`Handled` is what earns the node.** With the press swallowed, a patch could not know a click had
hit a button, so pressing zoom also started a pan and nothing said why. The patch now wires
`Left Pressed AND NOT Handled` into `Drag.Dragging`, and that decision is visible on the canvas.

The pins deliberately did *not* go onto `ZoomButtons` itself: it would have reached six inputs, past
the point `docs/RULES.md` calls two decisions wearing one node, and every clickable widget would
repeat them. One node decides what a press is; the widgets stay at three pins.

Only the rising edge routes — a held press would zoom every frame, which is a fresh round of tile
requests sixty times a second. Negative-tested by routing on the level instead: 2 tests red.

### `Result`, not `Output`, for a process node

`vvvvc` rejected `Output` outright: *"ScaleBar doesn't have a pin called Output"*. The fluent rule —
return type equals the first parameter type, so the output pin is `Output` — **applies to static
operations only**. A `[ProcessNode]` returning its own first argument still gets `Result`, exactly
as `OpenStreetMap` does. Established the same way the rule itself was: by being told.

Also worth keeping: the out parameter has to come *after* the map, not before. `Update(out string,
Map)` is not the fluent shape and would not sit in a chain.

### Help stopped being one patch that teaches everything

`HowTo Show a map.vl` had grown a cache story, a navigation story and then widgets. Split:

- `Explanation Overview of available nodes.vl` — **the front door, and we had none**; vvvv's own
  packs ship 57 of them
- `HowTo Add widgets to the map.vl` — its own topic, with the mouse wiring copied verbatim from the
  mouse patch so the buttons can actually be clicked
- `Help.xml` — ordering and search tags. **It needs its own line in the nuspec**: the existing glob
  takes `**\*.vl` and nothing else, so it would have shipped unordered and untagged with no warning.
  Verified by reading the built `.nupkg` rather than by assuming.

A new document copied from an existing one needs **a new Document Id and nothing else renumbered** —
element ids are scoped by document. Two ids were hand-typed in the first draft rather than generated,
which is exactly the rule `tools\New-VLId.ps1` exists for; both replaced.

---

## 2026-08-14 — an empty Path IOBox is not empty

The stray tiles from the entry below are explained, and the explanation was **read off a pin, not
reasoned out**. Three values from the patch that produced them:

| read | what it says |
|---|---|
| `Cache Folder` IOBox showed `D:\2026_Projects\vvvv-gis\examples` | the "empty" Path IOBox was not handing the node an empty value |
| `Cache Status` showed `D:\2026_Projects\vvvv-gis\examples — 1 tiles, 0.0 MB` | the node was using it, and counting the `.vl` itself as a tile |
| the `CacheFolder` node showed `%LOCALAPPDATA%\VL.Mapsui\tiles`, 1165 tiles | its input was **unconnected**, so C# got `null` and the default applied |

Same `Resolve`, two results, and the difference is only how the pin was reached.

**`Value=""` in a `.vl` does not mean empty. It means "the path relative to this document", and the
empty relative path is the document's own folder.** `vvvvc` compiles the pin to

```csharp
public static n11.Path __slot_SZONokgOOw3PKrH0lXmVdd =
    n10.CompilationHelper.Deserialize<n11.Path>(@"", false, @"I4hIadDDdoVyqg12xj3ejr", @"…");
```

— the document id is passed in, and VL resolves against it. So the node received a rooted, existing,
writable folder and every guard agreed: `IsPathRooted` passed, `CreateDirectory` succeeded, and the
status pin reported the folder honestly. **Nothing was broken except the assumption that a pin can
be empty.** `"empty means the default"` holds for a `string` pin and cannot hold for a `Path` one.

The timeline had said so before the measurement did: `%LOCALAPPDATA%` stopped receiving tiles at
**21:18 on 8-13**, and `d3b9bf5` — which replaced `string cacheFolder = ""` with a
`VL.Lib.IO.Path` pin — landed at **21:53 that evening**. The pin's type changed and the tiles moved.

### What was ruled out first, offline, and why that mattered

Before opening anything, a throwaway probe asked what is attached when we attach nothing:
`BruTile.Cache.NullCache`, and across Mapsui, Mapsui.Tiling, Mapsui.Rendering.Skia and BruTile
there are exactly **three cache-typed statics, all null**. So no third party was writing. Two of
those findings are now tests (`ForeignCacheDefaultsTests`) because
`Mapsui.Tiling.OpenStreetMap.DefaultCache` is public and static: anything loaded into the same vvvv
could set it and silently redirect every tile.

Ruling that out is what made "it was us, handed the wrong folder" a conclusion rather than a guess.

### The fix: the cache is a value, and one node owns it

Two places could set the folder — the layer node's pin and a separate `CacheFolder` node — and they
had no way to agree. Now `TileCache` produces a `TileDiskCache` and `OpenStreetMap` consumes it:

```
TileCache [Mapsui.Layers]                OpenStreetMap [Mapsui.Layers]
  in : Enabled, Folder                     in : Enabled, Cache
  out: Result, Status, Tiles, Size MB      out: Result, Layers Built, Cache Status
```

The layer node has **no Path pin at all** now, and none of the three patches contains a Path IOBox.
`Cache To Disk` is gone as a pin: the cache node has its own `Enabled`.

**Off is a value, and so is "that folder did not work".** Both were `null` in the first attempt, and
a test caught what that costs immediately: a folder that failed came back as null, the layer read
that as "nothing connected", and fell back to the default — silently, which is the one thing this
package promises not to do. An unconnected pin, a switched-off cache and a broken folder have to be
three different things, or the layer cannot tell "nobody said anything" from "somebody said no".
That is the same ambiguity as the empty IOBox, one level up.

### Measured after the fix

Launched from a scratch directory, so the working directory was neither a repository nor the
document's folder — the two coincided in both earlier incidents and had never been told apart:

| | before | after |
|---|---|---|
| `help\VL.Mapsui\` | 2 files | **2** |
| `vvvv-gis\examples\` | 1 file | **1** |
| vvvv's working directory | 0 files | **0** |
| `%LOCALAPPDATA%\VL.Mapsui\tiles` | 1165 tiles | **1184** |

`Layers Built` stayed at 1. Both status pins read
`C:\Users\laval\AppData\Local\VL.Mapsui\tiles — 1184 tiles, 25.2 MB`, and they cannot disagree
because there is one cache object behind both.

### Two guards, both made to go red first

- **A test**: with nothing connected, the `FileCache` attached to the `HttpTileSource` must have
  `DefaultDirectory` as its root — read out of its private field, because the folder is not exposed
  and taking it on trust is what this whole entry is about. Negative-tested by pointing the default
  at `Directory.GetCurrentDirectory()`: red immediately.
- **`Test-VLPackage.ps1` check 11**: no `{zoom}\{x}\{y}.png` under `help\` or `dist\`. A planted
  file made it fail with `found 1 file(s) shaped like cached map tiles`; removing it returned
  `ok no {zoom}\{x}\{y}.png`. Every other check in that file asks whether what should be there is
  there; this is the first that asks whether something else turned up.

80 tests, up from 75.

### A stale cache that made a good build look broken

The first `vvvvc` run after the change failed with *"type TileCacheNode does not exist"* against a
dll that plainly contained it. **A version number is immutable to every cache, and this repository
rebuilds `0.0.1-alpha` over and over.** `pack.ps1` evicted the NuGet one; nobody evicted
`C:\Program Files\vvvv\…\package-cache\VL.Mapsui.0.0.1-alpha`, which is the one that matters for
opening a patch straight after a build. `build.ps1` now evicts both.

Worth knowing for the next headless verification: an exported project restores `VL.Mapsui` as a
real NuGet package, so `dist\feed` has to be a source. Evicting the global cache without packing
first turns the compile into `NU1101 package not found` — correct, and nothing to do with the code.

---

## 2026-08-14 — geometry on the map, and a cache that writes where it likes

The two packages compose now. VL.GIS dropped BruTile, which was the entire conflict, and both load
into one vvvv with the map rendering. `Mapsui.Layers.Geometry` takes NetTopologySuite geometry and
returns a layer, so **they meet through NTS rather than through each other** — neither references
the other, and the same node draws geometry from any source.

### The design I got wrong first

My first version of the overlay read Mapsui's viewport, converted its resolution to a zoom level,
built a VL.GIS `MapView`, turned the geometry into an `SKPath` in pixels, and drew that above the
map through `WithinCommonSpace`. Nine nodes, two coordinate systems held in step by hand, and
nothing on screen. The user asked why the circle was not simply a layer on the map — which is what
Mapsui is for. Four nodes now, and the example patch dropped from 190 ids to 154.

Worth keeping from the wrong path: `ViewportNodes.MercatorResolution` and
`ZoomFromMercatorResolution` in VL.GIS, and the trap they exist to name. VL.GIS's `Resolution`
reports *ground* metres at the centre latitude and carries a cos(latitude) factor; a map engine's
resolution is *projection* metres and does not. Swapping them leaves an overlay 19% out at Tokyo,
31% at Berlin — drifting with latitude, and looking merely a little misaligned.

Unexplained and left alone: `DrawPath`'s output disappeared downstream of `WithinCommonSpace`. The
branch is gone from the example, so the symptom is no longer on any path. **Not diagnosed, and not
guessed at.**

### The cache writes next to the document — still open

444 stray tiles across the two repositories, in `{z}/{x}/{y}.png` form:

| where | count | when |
|---|---|---|
| `vvvv-gis\examples\` | 366 | the two runs of the example patch |
| `vl-mapsui\help\VL.Mapsui\` | 78 | the coexistence test |

In the same window the real cache under `%LOCALAPPDATA%\VL.Mapsui\tiles` gained **nothing**. So the
cache root became the directory vvvv was launched from. `Cache Status` did not report it and the
relative-path guard in `TileCache.TryCreate` did not fire, which means the explanation is not the
obvious one and **must be measured rather than reasoned about**: open the patch and read the pin.

This is precisely the failure the `Cache Folder` design was written against — "files appearing
somewhere nobody asked for, with nothing to say so". Three things made it worse than one bug:

- **38 of them were committed**, in `d3b9bf5`, because I ran `git add -A` without looking.
- `build.ps1` had already staged them into `dist\`, one `pack.ps1` from shipping inside the package.
- `Test-VLPackage.ps1` passed throughout. It has no idea what does not belong in a package.

Fixed so far: removed, and `.gitignore` covers the shape in both repositories. The pattern was
wrong on the first attempt — one containing a slash is anchored to the repository root — and only
planting a file and watching git ignore it caught that. **A check that has never gone red is not a
check.**

### I deleted both help patches

While removing the stray tiles I wrote `$_` where I meant `$d` inside a `foreach`. In PowerShell
`$_` is not the loop variable there, so the path collapsed to the help folder itself and the
command removed both hand-arranged patches. Recovered whole from the index with `git checkout`,
verified by BOM, XML parse and node count.

The lesson is not "be careful with `$_`". It is that **a destructive command should name its
targets explicitly and refuse anything that does not match the shape it expects** — the retry built
the list of directory names first and threw on anything that was not all digits.

### Also settled

- `Map.Widgets` is a `ConcurrentQueue<IWidget>`: append only, no removal. Every widget node must
  therefore be a `[ProcessNode]` that enqueues once and then drives `Enabled`.
- Mapsui's whole surface is now written down in [docs/MAPSUI-SURFACE.md](docs/MAPSUI-SURFACE.md):
  **306 public types**, of which we wrap a few dozen. `Mapsui.Nts` carries a **Shapefile reader**
  and Mapsui carries **WMS and WFS providers** — one of which VL.GIS had on its roadmap as a
  reason to take on GDAL.
- The rules carried over from VL.GIS now live in [docs/RULES.md](docs/RULES.md) rather than behind
  relative paths into the other repository, so a standalone clone is not missing half its
  instructions.

---

## 2026-08-13 — Mapsui is not blocked for a standalone package

VL.GIS's `CLAUDE.md` says "Wrapping Mapsui is not currently possible". **That verdict was
correct for its question and wrong for this one.** It was measured on 2026-08-10 against the
premise of folding Mapsui *into* VL.GIS. A separate package removes the premise.

The BruTile constraint lives in exactly one sub-package:

| sub-package | constraint | vs vvvv 7.4 | vs VL.GIS |
|---|---|---|---|
| `Mapsui` | none at all | ✅ | ✅ |
| `Mapsui.Rendering.Skia` | SkiaSharp `[2.88.9, 3.0.0)` | ✅ | ✅ |
| `Mapsui.NTS` | NetTopologySuite `[2.5, 3.0)` | ✅ | ✅ VL.GIS is on 2.6.0 |
| **`Mapsui.Tiling`** | **BruTile `[5.0.6, 6.0.0)`** | ✅ | ❌ VL.GIS is on 6 |

So VL.Mapsui works on its own and cannot be loaded next to VL.GIS. Accepted for now. It
dissolves by itself when vvvv moves to SkiaSharp 3 and Mapsui 5 becomes usable — 5.x already
matches VL.GIS exactly (BruTile 6, NTS 2.6, GeoJSON4STJ 4).

### Assembly identity, which is what actually decides

vvvv substitutes its own copy of anything it ships, so the question is never "which version
does NuGet restore" but "does the CLR see one identity". **File version is the wrong thing to
look at** and would have produced a false alarm here:

| assembly | vvvv file ver | Mapsui wants | **assembly version** | |
|---|---|---|---|---|
| SkiaSharp | 2.88.8 | ≥ 2.88.9 | `2.88.0.0` both | ✅ |
| HarfBuzzSharp | 7.3.0.1 | ≥ 7.3.0.3 | `1.0.0.0` both | ✅ |
| SkiaSharp.HarfBuzz | 2.88.7 | ≥ 2.88.9 | `2.88.0.0` both | ✅ |
| Topten.RichTextKit | 0.4.167 | ≥ 0.4.166 | — | ✅ satisfied outright |
| Svg.Skia | not shipped | ≥ 1.0.0.3 | — | must be packed, conflicts with nothing |

Consequence for the csproj: **do not pin SkiaSharp.** Pinning vvvv's 2.88.8 fails restore with
NU1605 because Mapsui.Rendering.Skia asks for more. Letting it resolve to 2.88.9 is correct.

### The integration point exists

- `VL.Skia.CallerInfo` (in `VL.Core.Skia.dll`, and `VL.Core.Skia` is on nuget.org) exposes
  `Canvas`, `Surface`, `GRContext`, `Transformation`, `ViewportBounds`
- `VL.Skia.ILayer` is `Render(CallerInfo)`, `Notify(INotification, CallerInfo)`, and
  `Bounds` — which returns **`RectangleF?`**, not an `SKRect`. `null` means "no natural extent"
- `Mapsui.Rendering.Skia.MapRenderer.Render(canvas, viewport, layers, widgets, background)`
- `Mapsui.Navigator` has `SetSize`, `CenterOn`, `ZoomToLevel`, and already has `Drag` and
  `MouseWheelZoom` for when interaction gets wired up

Precedent to copy rather than reinvent: **`VL.ImGui.ToSkiaLayer` implements `ILayer`** and
solves the identical problem of a pixel-based third-party renderer drawing into VL.Skia. Its
shape is `canvas.Save()` → `canvas.SetMatrix(...)` → draw → `canvas.Restore()`.

### Two silent failures found while bringing the spike up

**1. VL builds no node for a method whose signature names a type it has not imported.**

`DiagnosticsLayer()` returned `VL.Skia.ILayer` and worked. `CreateOpenStreetMap()` returned
`Mapsui.Map` and `ToSkiaLayer(Mapsui.Map)` took one, and both were greyed out. The dividing line
was exactly "does the signature mention a Mapsui type", which is what gave it away.

What "greyed out" actually means here: the node is **absent from the compiled program**, and
every link to it is dropped. The compiled export showed
`Renderer_20.Update(Input_In: Input_21, ...)` — a default local — where the map layer should
have been, while the working renderer had `Input_In: Result_7`. No error, no red node, nothing
in the log.

VL learns a foreign library's types from a `<NugetDependency>` in the `.vl`. This spike is
loaded through a `ProjectDependency` and declares none, so the fix for now is to keep Mapsui
types out of public signatures. Exposing `Map` is the better API and returns with the nuspec —
that is how VL.GIS surfaces BruTile's `IHttpTileSource`.

Worth noting what was *not* the cause: a first guess blamed missing assemblies and added
`CopyLocalLockFileAssemblies`. It changed nothing — Mapsui.dll was in the export all along.
Keep the setting anyway, since a class library otherwise emits its assembly alone.

**2. `Mapsui.Map.Home` is the host's job, and there is no host here.**

Mapsui's own `MapControl` calls `Home` once the viewport has a size; `Home` carries the initial
centre and zoom, and cannot run earlier because a zoom level is meaningless without a size. With
nobody calling it the map renders at the default resolution, which shows nothing at all. The
layer now does what a host does: `SetSize` → `Home` once guarded by `HomeIsCalledOnce` →
`OnViewportSizeInitialized` → `Refresh`, then `UpdateAnimations` every frame.

### The real blocker was five months of leftovers, not Mapsui

With both of the above fixed the node finally ran, and threw the exact ABI break from 2026-08-10:

```
TypeLoadException: Could not load type 'BruTile.Attribution' from assembly
'Mapsui.Tiling, Version=4.1.9.0' due to value type mismatch.
```

Our output folder held the correct BruTile 5.0.6, and so did the `vvvvc` export. The BruTile 6
came from `%LOCALAPPDATA%\vvvv\gamma\nugets\BruTile.6.0.0`.

**That folder is flat — one version of each library, shared by everything vvvv loads — and it
wins over a copy sitting next to your own assembly.** It got there on 2026-02-28 when VL.GIS was
installed from nuget.org, together with `BruTile.MbTiles.6.0.0` and an SQLite stack, because
VL.GIS's first build declared MbTiles before commit `c75f12f` removed it five minutes earlier.

**Uninstalling a package does not remove its dependencies.** VL.GIS itself was long gone from
that folder; its dependencies were still sitting there with nothing referencing them. Both
BruTile packages were moved to `_nugets-backup-VL.GIS\` (moved, not deleted).

Checked while we were there: on all of nuget.org the only `VL.*` package that touches BruTile is
VL.GIS, and vvvv's own install directory contains no BruTile at all. There is **no official vvvv
map or GIS pack** — nothing here is duplicating work upstream.

## 2026-08-13 — the incident, and the tests that lock it out

The map node was `public static`, which in VL is a stateless operation evaluated **every frame**.
At 60fps it built a fresh `Map` and tile layer sixty times a second and released none:

```
17,085 TCP connections   87,202 handles   1,294 threads   3.1 GB   in 13 minutes
```

The machine's ephemeral port range is 49152–65535 — 16,384 ports for the whole system. Once
exhausted, every program on it lost DNS. **It took the author's home network down**, and it
breached OpenStreetMap's tile usage policy, which forbids bulk downloading from donated
hardware.

**The same bug is why nothing ever rendered.** Tiles requested on frame N arrived after frame
N's map was already garbage, so the layer stayed permanently busy and permanently blank. Worth
generalising: *a resource bug usually breaks the feature too, so a mysterious blank is a reason
to look at lifetime.*

The evidence had been on screen for an hour. The stack read
`at VL.Mapsui.MapNodes.OpenStreetMapLayer(...)` / `at ...Update__TRACE__(...)` — and
`Update__TRACE__` is the evaluation context, not decoration. **Read a vvvv stack for which
method it was called from**, not only where it threw.

Fixed by making it a `[ProcessNode]` (`VL.Core.Import.ProcessNodeAttribute`, which vvvv itself
uses in VL.Skia, VL.CoreLib and — the precedent for anything networked — VL.IO.Redis). Plus a
second, smaller leak hiding behind the first: `MapsuiLayer` called `Navigator.SetSize` every
frame, and each call raises `ViewportChanged`, which Mapsui answers with a refresh.

Proven from the C# `vvvvc` generates, before any window was opened: `new OpenStreetMapNode()`
appears in `Create` and is held as state, `Update` runs per frame on that instance.

### 15 tests, and they were negative-tested

`dotnet test` — about a second, no network, no vvvv. Every test is a frame loop, because that is
the shape of the failure. Reverting the guard so the map rebuilds unconditionally fails 6 of 15,
so the suite does catch the thing it was written for.

Confirmed no network by watching the machine's TCP connections across a run: 948 before, 948
after.

### The disk cache, measured

`%LOCALAPPDATA%\VL.Mapsui\tiles`, laid out as `{zoom}/{x}/{y}.png`, expiring after 7 days —
the floor OSM's policy sets for a cache that cannot read HTTP headers, which a file cache
cannot.

**Only tiles that were drawn are stored.** That is what the policy asks for; what it forbids is
the opposite, "any pre-emptive fetching of tiles other than those a user is actively viewing".
Before the cache existed we refetched the same view on every restart, which was the
non-compliant behaviour.

Measured after a session that toggled Enabled several times at zoom 12 over Tokyo:

```
16 tiles   736 KB   average 46 KB each   zoom levels 10, 11, 12
```

Under a megabyte. Zoom 10 and 11 appear because Mapsui draws lower-resolution tiles as a
stand-in while the target level loads. For scale, the whole world at zoom 12 would be 16.7
million tiles and hundreds of gigabytes, and is exactly what the policy forbids.

The overlay prints the live count and size, so the number is never something to be taken on
trust. Computing it walks a directory, which is cheap once and ruinous sixty times a second, so
it is throttled to once every two seconds — the same mistake in different clothes — and a test
asserts 10,000 calls stay under 200 ms.

### Panning moves the navigator; it does not rebuild the map

Toggling Enabled by hand turned the runaway counter orange-red, which was a false alarm: a
deliberate rebuild is fine. That exposed something worse waiting for the interaction work.
**Dragging a map changes the centre on every frame**, and the node rebuilt whenever the centre
changed — so adding drag would have re-created the per-frame rebuild by a different route.

Now only a change to what the tile source *is* rebuilds; a change to where the map looks calls
`Navigator.CenterOn` / `ZoomToLevel` and keeps the layer, its memory cache and every tile
already fetched. `A_centre_that_moves_every_frame_still_builds_one_map` pushes 200 frames of
movement through it; under the old design that number was 200.

The alarm was rewritten to match: a count above one proves nothing, since toggling by hand
raises it. **Rebuilding on two consecutive frames** is what no hand can do, and that is what
turns the line red now.

### Also settled today

- `%LOCALAPPDATA%\vvvv\gamma\nugets\` **survives a vvvv reinstall** — it lives in the user
  profile, not the install directory. That is why five-month-old orphans were still shadowing our
  BruTile after a fresh install of vvvv 7.4.
- A globally configured Stride feed timed out for 100s per package and failed a restore with
  NU1301. `NuGet.config` now pins sources to nuget.org, so a restore here does not depend on
  what a machine happens to have configured.

## 2026-08-13 — what VL needs before it will resolve a foreign type

The single most expensive finding of the day, and it wore three disguises before it was caught.

**An upstream library has to be present as a package in a package repository, not merely
restorable as an assembly.** Without that, VL cannot resolve its types — and the failure is the
quiet kind. The node is *constructed*; none of its pins connect; every link to it is dropped;
the compiled program simply does not contain the call. `vvvvc` exits 0. No red node, nothing in
the log.

What made it hard was that three plausible explanations each looked confirmed while the real
cause was still in place:

| what it looked like | what it actually was |
|---|---|
| "VL cannot build a pin for `IEnumerable<>` of a foreign interface" | It builds `Sequence<ILayer>` fine. A single layer was being wired into a spread input, which the compiler said plainly *once types resolved*: `ILayer is no Sequence<ILayer>!` |
| "VL.GIS's BruTile pins were broken all along" | They were fine. Moving `BruTile.6.0.0` out of vvvv's shared `nugets\` that morning is what broke them — my own control experiment was contaminated by my own earlier action |
| "no package sets `IsForward` outside its own wrapper" (written in VL.GIS's notes) | `VL.Rhino.3dm` does: `<NugetDependency Location="Rhino3dm" IsForward="true" />`. The survey behind that claim only looked at `PlatformDependency` |

**Once the types resolved, vvvv's error messages became precise immediately.** Every silent
failure that day traced back to the same unresolved-type root.

The evidence that settled it was a pair of probe nodes differing in exactly one thing:

```csharp
ILayer? Update(int input)               // Update called, wired to the Renderer   ✅
ILayer? Update(global::Mapsui.Map? map) // Update never called, links dropped     ❌
```

A real install gets this for free: NuGet pulls VL.Mapsui's dependencies into
`%LOCALAPPDATA%\vvvv\gamma\nugets\` beside it, which is why `Rhino3dm`, `AssimpNet`,
`OpenCvSharp4` and `BruTile` are all sitting in there. `build.ps1` now reproduces that into
`deps\`, transitively, discovered from each `.vl`'s own NugetDependency lines.

`deps\` is separate from `dist\` because `--package-repositories` takes a semicolon-separated
list, and pointing it at a directory that also holds the document being compiled makes `vvvvc`
treat that document as a package: *"Entry point for document X.vl not found"*.

Missing a transitive dependency has a different and louder signature: `Mapsui.Rendering.Skia`
needs `Mapsui.Nts`, and leaving it out threw `FileNotFoundException` from inside a frame, every
frame, filling the log faster than a window can be closed.

## 2026-08-13 — the mouse, and three guesses that were each wrong

Interaction is wired in the patch, not inside a node: `Console` (a layer, because notifications
travel through the Skia layer graph) exposes `Mouse`, `MouseState` turns that into `Position`,
`Left Pressed` and `Wheel State`, and those drive `Mapsui.Navigate`.

Getting the wheel working took three rounds, and **each round was a link in the chain where I
had inserted a guess instead of a fact**:

1. **"Windows sends 120 per notch, so `Notch Size` defaults to 120."** VL sends **1**. The
   symptom: the wheel turned, the map did not move, nothing on screen said why. `WheelSteps(1,
   120)` is 0. My own test data had `[InlineData(1f, 120f, 0)]` commented "a source that reports
   1, misread as Windows: no movement" — the design was right and the default was wrong.
2. **"Mapsui reads the delta the way Windows sends it."** It reads only the **sign**:
   `MouseWheelAnimation.GetResolution` compares against an epsilon and asks for the next
   resolution in or out, discarding the magnitude. Multiplying by 120 was cargo cult, and
   harmless only because the sign survived it.
3. **"`Map.UpdateAnimations()` drives the viewport animation."** It does not — read it and it is
   a `foreach` over `Layers` and nothing else. The viewport animation lives on the Navigator, so
   `MouseWheelZoom` started an animation nobody advanced. This is why the bang nodes worked while
   the wheel did not: `Navigator.ZoomIn()` lands immediately.

**The methodological lesson is sharper than "search more".** I did search — every shipped patch,
for what `Wheel State` connects to — and found `FrameDifference`, which correctly told me the pin
accumulates. **I stopped at one hop.** One link further in that same patch sat
`FrameDifference → Sign`: vvvv's own answer being that the magnitude is not meaningful at all.
The thing I guessed was two links from the thing I read.

### Three kinds of test, each catching something different

Worth keeping as a pattern:

| | caught |
|---|---|
| Read the upstream source | that only the sign is used |
| `MouseWheelAnimation.Duration = 0`, assert the resolution moved | that the node's own logic is right (50 tests) |
| **Default duration, drive frames like the patch does** | **the actual bug** — it separates "the call never reached Mapsui" from "it reached it and the animation never advanced" |

The third one is the one that mattered, and it turned a problem that took two rounds of clicking
in the GUI into a red test that fixes itself in one. Its runtime went from 2 seconds (waiting out
a timeout) to 92 ms once the fix landed.

### Also settled

- **Fluent nodes' output pin is `Output`, not `Result`.** A static operation whose return type
  equals its first parameter — `CenterOn(Map, …) -> Map` — gets `Output`. `vvvvc` rejects
  `Result` outright, which is how this was established rather than guessed.
- A `Map` takes a **spread** of layers, so a single one is wrapped with `Cons`
  (`Collections.Spread`, 264 uses in shipped patches).
- The generators under `tools/legacy/` are retired: the checked-in `.vl` is the source of truth
  now. Regenerating overwrote node positions someone had arranged by hand.

## 2026-08-13 — the cache folder pin, and what a pin's type is worth

The pin started as `string cacheFolder = ""`, empty meaning the default location. The question
that improved it was **"shouldn't the default path *be* the initial value?"** Two layers of answer,
and the first is a hard stop.

**It cannot be.** A C# default parameter value must be a compile-time constant, and the folder is
built from `Environment.GetFolderPath(LocalApplicationData)` at runtime:

```
error CS1736: Default parameter value for 'folder' must be a compile-time constant
```

Measured with a three-line throwaway project rather than recalled, because the whole point of the
question was whether the current shape was a choice or a constraint.

**It also should not be.** Hardcoding a literal would ship *this machine's* path inside the node
definition. vvvv's own packs hold the counterexample: of the 815 `.vl` files shipped with 7.4,
`VL.Audio.vl` has a `Filename` pin whose initial value is `C:\temp\foo.wav`.

### What vvvv does instead: a node that yields it

`SystemFolder` in category `IO` (`CoreLibBasics.vl`) takes a `VL.Lib.IO.SpecialFolder` and outputs
a `VL.Lib.IO.Path`. **A machine-dependent path is produced by a node, not pre-filled in a pin.**
`Mapsui.Layers.CacheFolder` is the same move: empty in, default out, plus `Tiles` and `Size MB`. It
reads the disk and never the network, so it answers "where do tiles go, and how much is there?"
without switching a tile layer on.

### The larger find: a path in VL is a type, not a string

`VL.Lib.IO.Path` — 54 members of VL.CoreLib take it. It has a public `(string)` ctor, `.Value`,
`Path.Default`, and `IsRooted` / `Exists` / `Parent` / `Children`. The pin is now `VLPath?` with
`= null`, which is legal precisely because `null` *is* a compile-time constant.

Worth knowing: **no C# assembly shipped with vvvv 7.4 uses `Path` as a node parameter** — every
precedent is in `.vl`-defined nodes — so this was verified rather than assumed. `vvvvc`'s generated
C# shows the type flowing end to end:

```csharp
n11.Path __pad_SZONokgOOw3PKrH0lXmVdd_3 = __slot_SZONokgOOw3PKrH0lXmVdd;
var Result_12 = OpenStreetMap_11.Update(…, cacheFolder: __pad_SZONokgOOw3PKrH0lXmVdd_3);
var Output_49 = n17.CacheNodes.CacheFolder(folder: Folder_48, tiles: out int Tiles_50, …);
```

The payoff is in the editor: a Path IOBox opens a **file chooser on rightclick and a directory
chooser on SHIFT+rightclick**, set by
`<p:pathtype p:Assembly="VL.Core" p:Type="VL.Core.PathType">Directory</p:pathtype>`. A string pin
makes the author type the path out. The IOBox XML was copied verbatim from vvvv's own
`Example Sound particles.vl` rather than composed.

### A trap the Gray Book states outright

> "Path IOBoxes always store relative paths if possible but actually hide this fact from you!"

Its own advice for a guaranteed absolute path is a string IOBox plus `ToPath [IO]`. A relative path
reaching a node that writes files **cannot be honestly rooted** — relative to the document, to
vvvv's install folder, to whatever the working directory happens to be? `CreateDirectory` silently
picks the last, and tiles land somewhere nobody could predict. So `TileCache.TryCreate` refuses a
non-rooted path and says why, the same rule as never falling back to the default when a folder is
unusable.

### The gap that made the previous round untestable

The pin existed for a whole test round with **no IOBox connected to it**, so the three things I
asked to be checked could not be typed into at all. A pin with no pad is invisible in a patch:
`vvvvc` compiled it happily as `string Cache_Folder_11 = @"";`. **Wiring is part of adding a pin;
the compile proving the pin exists proves nothing about whether anyone can reach it.**

63 tests. Five new: a relative folder is refused rather than guessed at; `CacheFolder` reports the
default when given nothing, echoes what it is given, measures what is there, and — because it is a
static method, evaluated every frame in every patch that holds it — does not walk the disk 10,000
times in 300 ms.

### Still open

- nuget.org has nothing newer: Mapsui tops out at 4.1.9 and 5.1.0
- **Unverified: does a map actually render inside vvvv?** That is what `spike\Spike.vl` is for.
  A console program rendering a PNG does *not* count — that draws onto a bare `SKCanvas` and
  bypasses VL's coordinate space, which is the only part that can plausibly break. VL.GIS made
  exactly that mistake and lost a day to it.
- `VL.Skia.Sizing` documents one unit as **100 actual pixels**, which contradicts what VL.GIS's
  notes currently claim about `DIPTopLeft`. Measured so far, in the spike's left window:
  `Normalized` gives Pos (-1.267297, -1), Size (2.594595, 2.00) — height is always 2 and width
  is 2 × aspect ratio. `DIPTopLeft` is still unmeasured; switching the Space dropdown and
  reading `ClientBounds` settles it, and VL.GIS's docs should be corrected either way.
- The layer resets the canvas matrix itself rather than trusting `Space`, and that was confirmed
  the way it should be: changing the dropdown does not move the diagnostics box.
