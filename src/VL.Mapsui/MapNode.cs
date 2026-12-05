using System;
using System.Collections.Generic;
using System.Linq;
using Mapsui;
using Mapsui.Layers;
using Mapsui.Limiting;
using Mapsui.Projections;
using NetTopologySuite.Geometries;
using VL.Core.Import;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// A process node because the map owns its layers, and those own connections and caches.
//
// The Initial pins are named that way because they mean it. They are applied once, when the
// viewport first has a size - a zoom level means nothing before then - and ignored on every frame
// after. Reading them continuously would undo any navigation on the very next frame, so dragging a
// map would be impossible.
//
// The mouse moves the map once ToSkiaLayer draws it (2026-11-15, MapInteraction). The nodes in
// Mapsui.Navigate are for moving it from the patch - an LFO, a button, or a patch's own idea of the
// mouse.
//
// No default basemap. One was built on 2026-11-15 (Layers unconnected gave OpenStreetMap) and
// withdrawn by the maintainer the same day: OpenStreetMap is a layer like any other, added by the
// patch, and basemap and data are not two kinds of thing here. NOTES.md has what was measured.
//
// The limits (PLAN-NODES 2.10, 2026-12-05) are pins of the map, as MapLibre's minZoom / maxZoom /
// maxBounds, Leaflet's and OpenLayers' View options, and VL.Globe's GlobeCamera Min/Max Height are.
// Optional pins (shown from the node's menu), so the node a patch first meets keeps its four. Max
// Bounds keeps the WHOLE view inside (the maintainer's choice; Mapsui's ViewportLimiterKeepWithinExtent,
// MapLibre's and Leaflet's maxBounds), not only its centre. 0 on a zoom limit means "as far as the
// layers go", which is Mapsui's own default; unconnected Max Bounds is the whole Web Mercator world, the
// pan bounds Home has always set. Rotation was not added: a 2D map has no use for it yet (the
// maintainer, 2026-12-05), and Mapsui's keep-within limiter does not support it.
// "Max Bounds", not "Bounds": in vvvv Bounds is a window's rectangle (Skia's Renderer, MapWindow), and
// MapLibre and Leaflet both call this maxBounds.

/// <summary>
/// A map: a stack of layers, a viewport and a navigator.
/// </summary>
/// <remarks>
/// Draw it with ToSkiaLayer; the mouse moves it, and so do the nodes in Mapsui.Navigate.
/// The Initial pins are applied once, when the map first has a size, so they never undo navigation.
/// The limits (optional pins) hold for the mouse and every navigation node.
/// </remarks>
[ProcessNode(Name = "Map", Category = "Mapsui")]
public class MapNode : IDisposable
{
    readonly Map _map = new();
    ILayer[] _current = Array.Empty<ILayer>();

    // The limits as last applied, to change the navigator only when they change.
    Geometry? _bounds;
    MRect? _panBounds;
    string? _boundsProblem;
    (int min, int max, int layerLevels) _zoom = (0, 0, -1);
    static readonly MRect World = new(
        -20037508.342789244, -20037508.342789244,
         20037508.342789244,  20037508.342789244);

    /// <summary>Maps built by this node. Always one: the map outlives every layer change.</summary>
    internal int MapsBuilt { get; private set; }

    /// <summary>
    /// Configures the map with its layers.
    /// </summary>
    /// <param name="layers">The layers, bottom first.</param>
    /// <param name="initialCenterLongitude">Longitude of the centre when the map first appears.</param>
    /// <param name="initialCenterLatitude">Latitude of the centre when the map first appears.</param>
    /// <param name="initialZoomLevel">Zoom level when the map first appears.</param>
    /// <param name="minZoomLevel">The map never zooms out further than this level. 0: as far as the layers go.</param>
    /// <param name="maxZoomLevel">The map never zooms in further than this level. 0: as far as the layers go.</param>
    /// <param name="maxBounds">The view stays inside this geometry's bounding box, in longitude/latitude or Web Mercator. Unconnected: the whole world.</param>
    /// <param name="status">Why a limit is not applied, or what holds the view.</param>
    /// <returns>The map, ready for the navigation and drawing nodes.</returns>
    public Map Update(
        out string status,
        IEnumerable<ILayer>? layers = null,
        double initialCenterLongitude = 139.7,
        double initialCenterLatitude = 35.68,
        int initialZoomLevel = 12,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] int minZoomLevel = 0,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] int maxZoomLevel = 0,
        [Pin(Visibility = VL.Model.PinVisibility.Optional)] Geometry? maxBounds = null)
    {
        if (MapsBuilt == 0)
        {
            MapsBuilt = 1;

            // Home runs once the viewport has a size, which the renderer sets. Calling the
            // navigator here would be a no-op, and skipping Home altogether leaves the map at a
            // default resolution that shows nothing at all - no error, just an empty window.
            var center = SphericalMercator.FromLonLat(initialCenterLongitude, initialCenterLatitude);
            _map.Home = navigator =>
            {
                // Without this, CenterOn is silently clamped to the extent of the layers - the
                // default pan bounds. A tile map's schema extent is the whole world, so nobody
                // saw it there; a feature-only map is clamped to its own features, and a map
                // whose only layer was a single point near (0,0) swallowed its Initial Center
                // whole (found by vl-overworld Tutorial 01, 2026-09-23: zoom applied, centre
                // ignored, no error). The override IS the tile-world extent, so every map pans
                // the same whether or not tiles are present.
                // With Max Bounds connected, its box instead (ApplyLimits), so the initial centre lands
                // inside it as MapLibre's does.
                navigator.OverridePanBounds = _panBounds ?? World;
                navigator.CenterOn(center.x, center.y);

                // ZoomToLevel looks the level up in the navigator's resolutions list, and that
                // list comes from a tile layer's schema. A map WITHOUT a tile layer has an empty
                // list, and Mapsui answers with a log line and no zoom at all - the viewport
                // stays at its default resolution of 1 metre per pixel, a few hundred metres
                // wide, which on a feature map looks like one polygon's fill filling the window.
                // Found by the first offline help patch, 2026-08-23: a full-screen solid colour
                // with every readout healthy. The fallback is the number the list would have
                // held: the standard WebMercator resolution for that level, 256-pixel tiles.
                // The same fallback ZoomToLevel uses, from one place (ZoomLadder): the two drifted
                // apart once, and ZoomToLevel stayed broken on tile-less maps for a month.
                ZoomLadder.ZoomToLevel(navigator, initialZoomLevel);
            };
        }

        // Only touch the collection when the set of layers actually changed. Clearing and
        // re-adding every frame would discard each layer's fetched tiles, which is the same
        // per-frame-rebuild mistake one level up.
        var incoming = (layers ?? Enumerable.Empty<ILayer>()).Where(l => l is not null).ToArray();
        if (!incoming.SequenceEqual(_current))
        {
            _map.Layers.Clear();
            foreach (var l in incoming) _map.Layers.Add(l);
            _current = incoming;

            // A new layer holds nothing until someone asks it to fetch, and Mapsui expects its
            // host to do the asking. Without this the map stays empty after Enabled is switched
            // on: Home already ran, on a map that had no layers at the time, and nothing else
            // ever triggers a fetch. The same omission is what left panning on stale tiles until
            // the navigation nodes started calling Refresh.
            _map.Refresh();
        }

        status = ApplyLimits(minZoomLevel, maxZoomLevel, maxBounds);

        // The frame tick Mapsui's own hosts give it. **Both calls are needed and they do
        // different things.** Map.UpdateAnimations only walks the layers - read it in Mapsui
        // 4.1.9 and it is a foreach over Layers and nothing else. The viewport's own animation,
        // which is what MouseWheelZoom and FlyTo start, lives on the Navigator.
        //
        // Calling only the first is why wheel zoom did nothing for a round while the bang nodes
        // worked: Navigator.ZoomIn lands immediately, whereas MouseWheelZoom eases over
        // MouseWheelAnimation.Duration and an animation nobody advances never arrives.
        _map.UpdateAnimations();
        _map.Navigator.UpdateAnimations();

        return _map;
    }

    // Sets the navigator's limits when they changed, then clamps the view that is already there:
    // Mapsui limits only the viewports it is asked to set (LimitFacts), so a lowered Max Zoom Level
    // would otherwise wait for the next wheel turn.
    string ApplyLimits(int minZoomLevel, int maxZoomLevel, Geometry? bounds)
    {
        var navigator = _map.Navigator;
        bool changed = false;

        if (!ReferenceEquals(bounds, _bounds))
        {
            _bounds = bounds;
            _boundsProblem = null;
            MRect? extent = null;
            if (bounds is { IsEmpty: true })
                _boundsProblem = "Max Bounds not applied: the geometry is empty";
            else if (bounds is not null)
            {
                // ImageLayer reads a box from a geometry the same way: SRID 0/4326 or 3857, an area.
                extent = ImageLayerNode.ExtentOf(bounds, out var problem);
                if (problem is not null) _boundsProblem = "Max Bounds not applied: " + problem.Replace("nothing drawn: Bounds", "it");
            }
            // A Max Bounds rebuilt upstream every frame is a new geometry every frame: compare the box.
            if (!SameRect(extent, _panBounds))
            {
                _panBounds = extent;
                changed = true;
                // The whole view inside Max Bounds; the centre only inside the world, as before.
                navigator.Limiter = _panBounds is null ? new ViewportLimiter() : new ViewportLimiterKeepWithinExtent();
                if (_map.HomeIsCalledOnce) navigator.OverridePanBounds = _panBounds ?? World;
            }
        }

        // The layers' own levels set the defaults a 0 stands for; they change with the layers.
        int layerLevels = navigator.Resolutions.Count;
        var zoomProblem = ZoomProblem(minZoomLevel, maxZoomLevel);
        if ((minZoomLevel, maxZoomLevel, layerLevels) != _zoom)
        {
            _zoom = (minZoomLevel, maxZoomLevel, layerLevels);
            MMinMax? zoomBounds = null;
            if (zoomProblem is null && (minZoomLevel > 0 || maxZoomLevel > 0))
            {
                // Mapsui's MMinMax is in resolutions: Min is the deepest zoom, Max the furthest out.
                double deepest = maxZoomLevel > 0 ? ZoomLadder.Resolution(maxZoomLevel)
                    : layerLevels > 0 ? navigator.Resolutions.Min() : 0;
                double furthest = minZoomLevel > 0 ? ZoomLadder.Resolution(minZoomLevel)
                    : layerLevels > 0 ? navigator.Resolutions.Max() : double.MaxValue;
                zoomBounds = new MMinMax(deepest, furthest);
            }
            // Only a different range re-limits the view: SetViewport ends a running wheel animation,
            // and the layers' level count changes with every layer added, limits or not.
            var old = navigator.OverrideZoomBounds;
            if (!(old is null ? zoomBounds is null : zoomBounds is not null && old.Min == zoomBounds.Min && old.Max == zoomBounds.Max))
            {
                navigator.OverrideZoomBounds = zoomBounds;
                changed = true;
            }
        }

        if (changed && _map.HomeIsCalledOnce && navigator.Viewport.Width > 0)
            navigator.SetViewport(navigator.Viewport);

        return zoomProblem ?? _boundsProblem ?? Describe(minZoomLevel, maxZoomLevel);
    }

    static string? ZoomProblem(int minZoomLevel, int maxZoomLevel)
        => minZoomLevel < 0 || maxZoomLevel < 0 ? "zoom limits not applied: a zoom level is 0 or more"
         : maxZoomLevel > 0 && minZoomLevel > maxZoomLevel ? $"zoom limits not applied: Min Zoom Level {minZoomLevel} is above Max Zoom Level {maxZoomLevel}"
         : null;

    string Describe(int minZoomLevel, int maxZoomLevel)
    {
        var zoom = minZoomLevel > 0 || maxZoomLevel > 0
            ? $"zoom {(minZoomLevel > 0 ? minZoomLevel.ToString() : "layers'")}..{(maxZoomLevel > 0 ? maxZoomLevel.ToString() : "layers'")}"
            : "zoom as the layers allow";
        return _panBounds is null ? $"{zoom}, the whole world" : $"{zoom}, view kept inside Max Bounds";
    }

    static bool SameRect(MRect? a, MRect? b)
        => a is null ? b is null
         : b is not null && a.MinX == b.MinX && a.MinY == b.MinY && a.MaxX == b.MaxX && a.MaxY == b.MaxY;

    // Not the layers: those belong to the nodes that made them, and VL disposes those separately.

    /// <summary>Releases the map.</summary>
    public void Dispose()
    {
        _map.Layers.Clear();
        _map.Dispose();
    }
}
