using System;
using VL.Core.Import;

using ILayer = global::Mapsui.Layers.ILayer;
using YAxis = BruTile.YAxis;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser. The reasoning lives here.
//
// TMS (OSGeo's Tile Map Service) numbers tile rows from the bottom of the world, XYZ from the top.
// Everything else - the template, the cache, the attribution, Enabled off by default - is XYZ's, and
// both nodes run the same UrlTileLayer; only the axis differs (TmsAxisFacts: the tile just north of
// Buenos Aires is row 616 from the top, 407 from the bottom).
//
// A node of its own rather than {-y} in XYZ: the maintainer's choice, 2026-12-05, against the survey
// (OpenLayers, QGIS and JOSM write {-y} in an XYZ URL; Leaflet has `tms: true` on its TileLayer,
// MapLibre `scheme: "tms"` on a raster source; none has a separate TMS layer). docs/PLAN-NODES.md 2.5.
// {-y} is still read here, as {y}, so a URL copied from JOSM's imagery index works as it stands.
//
// Not Mapsui's TmsTileSourceBuilder, which reads the service's TileMap document first: that is a
// second request and a wait before the first tile, for an extent and zoom range the map does not
// need - this map is Web Mercator, and a server that has no tile answers 404 for it.

/// <summary>
/// Shows tiles from a TMS URL template, rows counted from the bottom, as a map layer.
/// </summary>
/// <remarks>
/// Nothing is fetched until Enabled is switched on.
/// The template uses {z}, {x} and {y}; {y} counts from the bottom, and {-y} is read the same.
/// </remarks>
[ProcessNode(Name = "TMS", Category = "Mapsui.Layers")]
public class TmsTileLayerNode : IDisposable
{
    readonly UrlTileLayer _tiles = new("TMS");

    /// <summary>Layers built by this node. It should reach 1 and stay there.</summary>
    internal int LayersBuilt => _tiles.LayersBuilt;

    /// <summary>What keeps tiles from being drawn or kept, or null.</summary>
    internal string? Error => _tiles.Error;

    /// <summary>
    /// Configures the TMS tile layer.
    /// </summary>
    /// <remarks>
    /// Off until Enabled is switched on; then fetches the tiles a drawn map shows.
    /// A template without {x}, {y} and {z} is refused.
    /// </remarks>
    /// <param name="layersBuilt">How many times the layer was built. It should stay at 1 until an input changes.</param>
    /// <param name="success">False while the template is refused or the cache folder cannot be used.</param>
    /// <param name="errorMessage">Why no tiles are fetched or kept; empty otherwise.</param>
    /// <param name="urlTemplate">The tile URL with {z}, {x} and {y} placeholders; {y} counts from the bottom.</param>
    /// <param name="attribution">The credit the tile service requires. It is printed bottom right on the map.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as LayerInfo reports it.</param>
    /// <param name="cache">The output of a TileCache node. Unconnected uses the default folder.</param>
    /// <param name="enabled">Fetches tiles while on. Off gives no layer.</param>
    /// <returns>The layer, for a Map's Layers, or nothing while Enabled is off or the template is unusable.</returns>
    public ILayer? Update(
        out int layersBuilt,
        out bool success,
        out string errorMessage,
        [Pin(Name = "URL Template")] string urlTemplate = "",
        string attribution = "",
        float opacity = 1f,
        string name = "TMS",
        TileDiskCache? cache = null,
        bool enabled = false)
    {
        var layer = _tiles.UpdateTemplate(urlTemplate, attribution, YAxis.TMS, opacity, name, cache, enabled);
        layersBuilt = LayersBuilt;
        Outcome.Set(Error, out success, out errorMessage);
        return layer;
    }

    /// <summary>Releases the layer and aborts any tile fetch still in flight.</summary>
    public void Dispose() => _tiles.Dispose();
}
