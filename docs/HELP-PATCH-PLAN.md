# Help patch plan — 2026-09-24

The help patches are this package's second test suite: `dotnet test` proves the arithmetic, a help
patch proves the *design* — whether a node can be reached, wired and understood by someone who did
not write it. This plan says what exists, what VL.NetTopologySuite settled the same day that
transfers here, what is different about a map, and the order of work. It is a plan, so every row
below is either "done" with a date or a to-do; nothing in it is a measurement.

> **Status 2026-09-25: complete, and shipping with `0.0.1-alpha`.** 19 patches for 32 nodes (36
> until ToFeatures, ZoomAt and Refresh were removed after the patches showed nobody could use
> them, and Attribution on 2026-09-26 after the user saw the credit drawn without it), every one hand-arranged by the user in the GUI, then compiled, validated, opened in vvvv
> and photographed maximized. The section below is the starting point this plan was written
> against, kept as it was.
>
> **Now (2026-12-20): 29 patches (an overview and 28 HowTos) for 41 nodes**, listed in
> `help\VL.Mapsui\Help.xml`; every one walked by the maintainer in vvvv 8.0 between 2026-12-09 and 12-20.

## Where we are

Eleven `HowTo`s and one `Explanation`, all written 2026-08-13 … 2026-09-24, none seen through the
style measured in vl-nettopologysuite's `docs/HELP-PATCH-STYLE.md`:

| symptom | measured here | community median |
|---|---|---|
| one prose box per patch | 1 400 – 6 400 characters | 34 characters per note, 3 notes |
| body font | unset (vvvv default 12) | 9pt, heading 14–20pt |
| `HelpFocus` flags | **0** in 12 documents | 511 of 689 shipped patches carry them |
| nodes-on-canvas Explanation | four essays, no nodes | VL.IO.Redis: the nodes, one line each |

So **F1 opens nothing for any node in this package**, and every patch reads as an essay. Both are the
same two findings NTS made on its first fifteen and fixed the same day.

**The "before", from the carried `tools\Test-VLPatch.ps1` on 2026-09-24** (kept because the old
validator here reported all twelve documents valid): 0 of 36 nodes open a help patch on F1; **four
duplicate IDs** in `HowTo Draw many features`; an **annotation box not set to `Comment`** in that
patch and in `HowTo Label your data` (it renders as a one-line value box); the same **dangling
IOBox** shipped in `HowTo Add widgets to the map` and `HowTo Drive the map with the mouse`; and
label-strip collisions in nine of eleven HowTos. Every prose box exceeds the fit budget. None of
this was visible to `Test-VLPackage.ps1`, which checks the package and not the patch.

**How other libraries organize theirs** is measured in `docs/HELP-PATCH-STYLE.md`, "How the
community organizes a help folder". The three findings that shaped this plan: the host is always in
the patch and is *not* what makes a patch long (VL.Skia's HowTos carry a `Renderer` 46 times out of
48 and still have a median of 10 nodes); topics are domain words and each HowTo is one node group;
and vvvv teaches *driving a view* with a node that reads the mouse itself (`Camera [Skia]`,
`OrbitCamera [Stride]`), with the wiring form one patch over as an Explanation.

### Node coverage (grep of `OperationCallFlag` / `ProcessAppFlag` names over `help\`)

36 public nodes. Never used in any help patch: **`Geometry`** (the rung-1 layer — the simplest way to
see a shape, and no patch shows it), `XYZ` appears once inside the layer-stacking patch, and none of
`ZoomAt`, `Refresh`, `DragBetween`, `ZoomToLayers`, `WorldToScreen`, `LayerInfo`, `DiagnosticsLayer`
appear anywhere. `TileCache` appears in 7 patches, none of them about the cache.

### The boilerplate problem, which is ours and not NTS's

Eight of eleven patches carry the same fourteen nodes before their topic starts: `Renderer`,
`MouseState`, `Console`, `FrameDifference`, `Vector`, `Group`, `Cons`, `Drag`, `ZoomByWheel`,
`OpenStreetMap`, `TileCache`, `Map`, `ToSkiaLayer`, `ViewportInfo`. That is the dataflow equivalent
of the essay: a patch about `LabelStyle` is 45 KB, and the label is one node of twenty. It also makes
every patch a network patch, so every GUI check waits on tiles and every first-time reader sees a
blank window until they find `Enabled`.

## What transfers from VL.NetTopologySuite unchanged

Carried verbatim, because they are measurements of the community and of vvvv, not opinions:

1. **The style** — `docs/HELP-PATCH-STYLE.md` (copy, with the appendix so it can be re-measured).
   Heading 20pt one line → optional 9pt intro under 260 characters → wired nodes → `< notes` under
   150 characters beside the thing they describe. *(Superseded 2026-12-14: one introduction and no
   notes; HELP-PATCH-STYLE.md, top.)* No "One idea:", no design paragraphs; those go to
   `docs/ARCHITECTURE.md` and `docs/MAPSUI-SURFACE.md`, which already hold them.
2. **Help flags** — one `High` per node across the library, `Low` where it is merely used. F1 works
   through nothing else.
3. **`Help.xml` orders by Topic**, files carry a prefix and never a number.
4. **The tooling** — `HelpPatchGen.ps1` (scaffold; already handles `ProcessAppFlag`, regions and
   `Set-HelpFlags`), `Test-VLPatch.ps1` (BOM, IDs, dangling links, unwired label pads, label-strip
   overlap, annotation fit, help-flag audit, `Help.xml` ↔ disk in both directions). Both take the
   package name as the only edit; the geojson and NTS copies differ by 65 lines of exactly that.
5. **The gate per patch**, in this order and never combined with the commit:
   `Test-VLPatch` → `pack.ps1` → `Compile-HelpPatches -Patch` and **read the C#** (every
   `[ProcessNode]` constructed in `Create`, every wired pin present, no `default(...)` where a value
   was meant) → GUI through `tools\Open-HelpPatch.ps1`, screenshot by `PrintWindow` → close vvvv →
   `Normalize-HelpPatches` → commit. F1 on the flagged node is the last check, and needs `build.ps1`
   to have restaged `dist\` first.

## What is different here, and the decisions it forces

Decisions D1–D5 were put to the user on 2026-09-24 with these recommendations and the go-ahead was
given the same day ("准备好了的话我们就开干"); D5's premise (no patch here was hand-arranged) is
what `git log -- help/` shows and was not contradicted.

**D1. A patch shows its topic and nothing else. Mouse driving is a topic, not a preamble.**
`HowTo Drive the map with the mouse` and `HowTo Pick what you clicked` need the mouse; `Add widgets`
needs `Click`. Every other patch gets its view from `CenterOn` + `ZoomToLevel` or `ZoomToLayer` and
carries no `MouseState`. This halves most patches and is itself a design test: a topic that cannot
be shown without the mouse is a topic with a hidden dependency.

**D2. Offline by default.** A patch about a style, a layer, a label, picking, or the viewport draws on
a `Graticule` (or on nothing) and issues no request. Only the patches whose topic *is* tiles
(`Show a map`, `Use any tile service`, `Cache tiles`, `Add widgets` for the attribution) carry
`OpenStreetMap` or `XYZ`, with `Enabled` off and the first note saying so. Cheaper GUI rounds, and
the reader sees something at once.

**D3. Every node gets one home.** The table below assigns the `High` flag; a node used elsewhere is
`Low` there. The audit in `Test-VLPatch` turns red for a node with no `High` anywhere, which is how
`Geometry` would have been noticed a month ago.

**D4. Long patches split by node group, the way NTS split by node group.** `Stack several layers`
teaches order, `Enabled`, `XYZ`, `VisibleRange` and `ZoomToLayer` in one 48 KB document; that is four
patches. `Draw many features` stays one — the record is its subject. (It was built around
`ToFeatures`, which was removed on 2026-09-25; it now builds each `Feature` in a `ForEach`.)

**D5. Edit in place where the layout was arranged by hand; regenerate where it was not.** `git log
-- help/` shows every patch here authored by the tooling on 2026-08-13 … 09-24 and none hand-tidied
in the GUI, unlike vl-overworld's. So regenerating from `HelpPatchGen` is safe here **once the user
confirms none was rearranged by hand** — after which the `.vl` is the truth again.

## Target set — 20 documents for 36 nodes

Topics are `Help.xml` topics. **bold** = the node's `High` flag lives here. ★ = new patch.

| Topic | patch | High flags | offline? |
|---|---|---|---|
| Start here | Explanation Overview of available nodes | nodes on canvas by category, one `<` line each; `High` for nothing that has a HowTo, `High` for `DiagnosticsLayer`, `LayerInfo` | yes |
| A map on screen | HowTo Show a map | **OpenStreetMap, Map, ToSkiaLayer, ViewportInfo** | no |
| | ★ HowTo Cache tiles | **TileCache** — folder, size, `IsOn`; unconnected means default | no |
| | ★ HowTo Use any tile service | **XYZ** — the URL template, attribution text, a second source beside OSM | no |
| | HowTo Draw a graticule | **Graticule** | yes |
| Your data on the map | ★ HowTo Draw a geometry | **Geometry** — a WKT, one colour, the shortest chain there is | yes |
| | HowTo Draw your own shapes | **FeatureLayer, VectorStyle** — the same shape gains a name | yes |
| | HowTo Label your data | **LabelStyle** | yes |
| | HowTo Draw many features | **SymbolStyle** (ToFeatures until its removal, 2026-09-25) | yes |
| Styling | HowTo Style mixed geometry | **StyleByGeometry** | yes |
| | HowTo Style by a value | **StyleByValue** | yes |
| Layers | ~~HowTo Stack several layers~~ - removed 2026-12-14 (the maintainer: draw order = Cons order is vvvv common knowledge; the one Mapsui fact, labels covered by a later layer, is a note in Label your data) | order = spread order, `Enabled` as the switch (no High of its own) | removed |
| | ★ HowTo Show a layer only at some zooms | **VisibleRange** | yes |
| | ★ HowTo Frame your data | **ZoomToLayer, ZoomToLayers** | yes |
| Where the map looks | ★ HowTo Set the view | **CenterOn, ZoomToLevel** (ZoomAt, Refresh until their removal, 2026-09-25) | yes |
| | HowTo Drive the map with the mouse | **Drag, ZoomByWheel, ZoomIn, ZoomOut, DragBetween** | yes |
| Asking the map | HowTo Pick what you clicked | **Pick** (+ `Split` from NTS, Low) | yes |
| | ★ HowTo Convert screen and world | **ScreenToWorld, WorldToScreen** — cursor → lon/lat, lon/lat → a Skia circle on the map | yes |
| Widgets | HowTo Add widgets to the map | **ScaleBar, Attribution, ZoomButtons, Click** | no |

Twenty against thirty-six nodes is 55 % — above NTS's 38 % because a map has more process nodes with
behaviour to show, and inside the 16–24 %-of-node-count band only if node count were four times
larger. That ratio is a reason to keep patches short, not to write fewer.

Not a patch: `Refresh`'s `continuous` pin, the diagnostics overlay's smoke-alarm line, the OSM
User-Agent. Each is one `< note` in the patch that already has the node.

## What the patches are expected to find (the "test the design" half)

Written down before starting, so the finding can be compared with the prediction:

- **`ZoomByWheel` has five inputs** and is already on RULES.md's to-do list. Writing its note will
  say whether `notchSize` should be a pin at all.
- **The mouse chain is fourteen nodes**, most of them VL.Skia's. If D1 leaves `Drive the map with
  the mouse` still needing all fourteen, that is the number to put beside vvvv's own answer, which
  the survey found to be **a node, not wiring**: `Camera [Skia]` and `OrbitCamera [Stride]` read the
  host's mouse themselves and expose only `Initial …` pins, and their help patch is three nodes and
  one note listing the gestures. RULES.md concluded the opposite for this package after the
  all-in-one node incident, and the two are not the same claim — the incident was a node that
  *rebuilt the map* on movement, not a node that *interpreted the mouse*. The rewrite measures the
  wiring form first; whether a `MouseNavigate`-style node follows is a RULES.md decision to take
  with that number in hand, not here.
- **`Geometry` versus `FeatureLayer`**: whether a reader can tell from two adjacent patches when to
  climb the rung. If the notes need more than one line each to say so, the split needs a rethink.
- **`Enabled` off + `Cache` unconnected**: the first thing a reader of `Show a map` sees is a blank
  window. The first note must be the switch, and the patch must say what the window shows before
  it is on.
- **Whether any node needs a value the patch cannot produce without a second package.** That is a
  node designed for VL.Overworld rather than for this package, and the answer is a move, not a
  dependency.

## Order of work

| step | what | gate |
|---|---|---|
| 0 | **done 2026-09-24.** `HELP-PATCH-STYLE.md` carried and extended with the organization survey; `HelpPatchGen.ps1` (dependency default `VL.Mapsui.vl`, `MapWindow` for the three host nodes, `Save-Doc -Nts`), `Test-VLPatch.ps1` (36-node F1 audit) and `Compile-HelpPatches.ps1` (reads the C#, 24 process nodes must be built in `Create`; the old exit-code-only script moved to `tools\legacy\`) carried; scaffold smoke-tested (a generated graticule patch passes `Test-VLPatch`); the "before" recorded above | the audit reports 0 of 36 nodes on F1 ✅ |
| 1 | **done 2026-09-24.** The seven ★ patches, each through the gate: `Test-VLPatch` clean, all 19 documents compiled with every node resolved and every process node in `Create`, each opened in vvvv and photographed (renderer and editor), closed by pid, normalized. The two tile patches were also run as switched-on copies from the scratchpad: OpenTopoMap tiles arrived with their credit in the corner, and `TileCache`'s count rose from 3996 to 4046 while OSM drew. Not exercised by hand: the two bangs in `Frame your data` and `ZoomAt`'s Steps, which need a click in the editor. F1 coverage went from 0 to 12 of 36. Two scaffold findings: `Switch` is a PowerShell keyword (the helper is `Button`), and `Normalize-HelpPatches` switches off any pad labelled `Enabled`, so `TileCache`'s toggle is labelled `Cache Enabled` | each through the per-patch gate ✅ |
| 2 | **done 2026-09-24.** The Explanation is the 35 nodes on the canvas in three columns by category, one `<` line each, plus "Start here" and "Not here, on purpose". `ToFeatures` is named in text, not placed: it is generic over what you connect, an unwired instance cannot resolve, `vvvvc` drops it and the node greys out - the C#-reading compile caught it, the eye had not | GUI ✅ |
| 3 | **done 2026-09-24.** Ten patches regenerated, `Draw many features` restyled in place (its Record and ForEach are not the scaffold's to write; essay pad out, heading + intro + four notes in, eleven flags added, dataflow untouched, legacy layout kept). `Stack several layers` teaches only order and `Enabled`. Every one opened in vvvv and photographed; all 19 compile with every process node in `Create` | each through the gate ✅ |
| 4 | **done 2026-09-24.** `Help.xml` has eight domain topics; nuspec says nineteen. `Test-VLPatch`: **36 of 36 nodes open a help patch on F1**, 109 Low flags. F1 itself was not pressed in this round - the flags are in the files and `dist\` is restaged; pressing F1 on one node per category in a scratch document is the user's rung, and the cheapest remaining check | `Test-VLPackage`, `Test-VLPatch` green ✅ |

## What the patches found (against the predictions above)

- **The mouse chain is six nodes, not fourteen**, once the host is counted as the host: `Console`,
  `MouseState`, `Vector (Split)`, `FrameDifference`, plus `Drag` and `ZoomByWheel` themselves.
  `MapWindow -WithConsole` and `MouseXY` in the scaffold write the first three. That is the number
  to weigh against vvvv's `Camera` node; no decision taken here.
- **`Geometry` versus `FeatureLayer` reads in one line each** (`Draw a geometry`: "one layer, one
  colour, no attributes"; `Draw your own shapes`: "one rung up"). The split holds.
- **Offline by default cost nothing**: 14 of 19 patches issue no request and every GUI round opened
  in under thirty seconds. The two tile patches were also run switched on, from scratchpad copies.
- **Two scaffold traps, both fixed in the tools**: a pad labelled `Enabled` is switched off by
  `Normalize-HelpPatches` whatever it belongs to (so `TileCache`'s is `Cache Enabled`); a
  PowerShell function may not be called `Switch` or `Cat`.
- **Two validator blind spots, both fixed**: `SlotId=` counted as an Id (four false duplicates),
  and `PinReference` elements hid `Map` and `ToSkiaLayer` from the flag audit.
- **Not exercised by hand**: the bangs in `Frame your data` and `Drive the map with the mouse`,
  `ZoomAt`'s Steps, dragging, picking with the cursor over a square, and F1. All need a person at the
  editor; everything else on the gate was done by the tools. `Open-HelpPatch.cmd` (repo root) is
  the picker for doing it.

## Open items

- **Carry the dist-help junction to `vl-nettopologysuite` and `vl-geojson`** — both `build.ps1`
  still copy `help\` into `dist\` (line 151), so an edit made after F1 lands in a file their next
  build deletes. The fix and its measurements are in this repository's `build.ps1` and NOTES.md,
  2026-09-25.
- **Carry the two `Test-VLPatch` fixes to `vl-nettopologysuite`** (`(?<![A-Za-z])Id="` and the
  `PinReference` allowance in the flag audit). Its session ended before it could be told; nothing
  there is wrong today because it has no records and no pin defaults.
- ~~The `Camera`-style mouse node question~~ - decided 2026-11-15: the map reads the mouse itself, `Interactive` is the one switch (RULES.md).
- `HowTo Draw many features` was rearranged by the maintainer during the 2026-12 walk. If it is ever
  rebuilt, the scaffold needs a Record helper first.

One patch per commit. The step-1 patches also tell us whether `HelpPatchGen` needs anything a map
patch has and a geometry patch did not (a `Renderer` node, a `Group`, a `Skia` dependency line) —
find that out on a new patch, not while rewriting a working one.
