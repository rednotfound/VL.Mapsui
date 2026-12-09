using System;
using VL.Core.Import;

using ILayer = global::Mapsui.Layers.ILayer;
using YAxis = BruTile.YAxis;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// This is what stops the package being about one basemap. OpenStreetMap is a convenience for the
// most common source; this is the general one, and the architecture should not depend on any
// single provider: terrain, satellite, an authority's own service, your own server.
//
// The template takes {z} for zoom, {x} for column and {y} for row - the convention every slippy
// map uses, so a URL copied from a provider's documentation usually works unchanged, e.g.
// https://tile.opentopomap.org/{z}/{x}/{y}.png. Rows counted from the bottom are the TMS node's.
//
// Attribution is a pin rather than an afterthought. Nearly every tile service requires it, and
// this pin is the only place the credit comes from: Mapsui's renderer prints every layer's
// attribution bottom right by itself (measured 2026-09-26, AttributionRenderingFacts), and a layer
// with none prints nothing, silently. Filling it in is the difference between complying and
// appearing to.
//
// A process node for the same reason the OpenStreetMap one is: a tile layer owns HTTP connections
// and a disk cache, and a static method is evaluated every frame. The lifetime rules - one source
// per URL, kept across rebuilds, the cache reassigned on every build - live in UrlTileLayer, shared
// with TMS.
//
// Enabled defaults to off because opening a document in vvvv runs it, and whoever opened it has
// agreed to nothing yet. The comment said so from the start while the default said on (from
// 2026-11-15); both agree again since 2026-12-05 - see OpenStreetMapLayerNode.

/// <summary>
/// Shows tiles from any XYZ (slippy map) URL template as a map layer.
/// </summary>
/// <remarks>
/// Nothing is fetched until Enabled is switched on.
/// The template uses {z}, {x} and {y}, e.g. https://tile.opentopomap.org/{z}/{x}/{y}.png
/// </remarks>
[ProcessNode(Name = "XYZ", Category = "Mapsui.Layers")]
public class XyzTileLayerNode : IDisposable
{
    readonly UrlTileLayer _tiles = new("XYZ");

    /// <summary>Layers built by this node. It should reach 1 and stay there.</summary>
    internal int LayersBuilt => _tiles.LayersBuilt;

    /// <summary>What keeps tiles from being drawn or kept, or null.</summary>
    internal string? Error => _tiles.Error;

    /// <summary>
    /// Configures the XYZ tile layer.
    /// </summary>
    /// <remarks>
    /// Off until Enabled is switched on; then fetches the tiles a drawn map shows.
    /// A template without {x}, {y} and {z} is refused; one with {-y} counts rows from the bottom and belongs in TMS.
    /// </remarks>
    /// <param name="layersBuilt">How many times the layer was built. It should stay at 1 until an input changes.</param>
    /// <param name="success">False while the template is refused or the cache folder cannot be used.</param>
    /// <param name="errorMessage">Why no tiles are fetched or kept; empty otherwise.</param>
    /// <param name="urlTemplate">The tile URL with {z}, {x} and {y} placeholders.</param>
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
        // Without this the pin reads "Url Template": VL builds a pin name by splitting the
        // parameter at its capitals, and the C# name cannot carry an acronym through that.
        [Pin(Name = "URL Template")] string urlTemplate = "",
        string attribution = "",
        float opacity = 1f,
        string name = "XYZ",
        TileDiskCache? cache = null,
        bool enabled = false)
    {
        var layer = _tiles.UpdateTemplate(urlTemplate, attribution, YAxis.OSM, opacity, name, cache, enabled);
        layersBuilt = LayersBuilt;
        Outcome.Set(Error, out success, out errorMessage);
        return layer;
    }

    /// <summary>Releases the layer and aborts any tile fetch still in flight.</summary>
    public void Dispose() => _tiles.Dispose();
}
