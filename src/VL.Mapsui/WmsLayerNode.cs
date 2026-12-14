using System;
using System.Collections.Generic;
using System.Linq;
using VL.Core.Import;

using ILayer = global::Mapsui.Layers.ILayer;
using YAxis = BruTile.YAxis;
using WmscRequest = BruTile.Wmsc.WmscRequest;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser. The reasoning lives here.
//
// WMS is the public-authority raster standard: a server draws a map for any rectangle it is asked
// for. This node asks for one 256 px picture per Web Mercator tile, the shape of Leaflet's
// tileLayer.wms and OpenLayers' TileWMS (the maintainer's choice, 2026-12-05, docs/PLAN-NODES.md
// 2.6), so a WMS layer is cached, attributed and fetched like XYZ: only drawn tiles, one source per
// identity, the same UrlTileLayer. Not Mapsui's WmsProvider: that reads GetCapabilities first and
// asks for one image per view, re-requested on every pan; its disk cache (IUrlPersistentCache) is off
// unless one is handed in, and keyed by whole-view URLs (Mapsui 4.1.9 WmsProvider.cs).
//
// Fixed inside: WMS 1.1.1 with SRS=EPSG:3857 and 256 px tiles, as Leaflet's defaults (leaflet 1.9.4
// TileLayer.WMS.js: version '1.1.1', the map's CRS), and PNG - our choice, for transparency; Leaflet's
// default is 'image/jpeg'. A server that does
// not offer EPSG:3857 answers with an error image or nothing: Error Message cannot know which, the map shows it.
// On a map with another SRID (phase 3) the SRS is the map's: the server draws in that CRS.
//
// STYLES is always sent, empty when no style is named. WMS 1.1.1 makes the parameter mandatory and
// terrestris's server refused a request without it ("missing parameters ['styles']", 2026-12-05);
// BruTile's WmscRequest omits it when the list is empty, so an empty list is passed as one "".

/// <summary>
/// Shows a WMS service's map as a layer, asked for tile by tile.
/// </summary>
/// <remarks>
/// Nothing is fetched until Enabled is switched on.
/// The service must offer the map's CRS (EPSG:3857 unless Map's SRID says otherwise).
/// Layers names what to draw, as its GetCapabilities lists them.
/// </remarks>
[ProcessNode(Name = "WMS", Category = "Mapsui.Layers")]
public class WmsLayerNode : IDisposable
{
    readonly UrlTileLayer _tiles = new("WMS");

    // Parameters this node writes into every GetMap. A URL copied from a browser often carries some
    // of them already (a GetCapabilities link, a GetMap of one picture); kept, they would be sent
    // twice with different values, so they are taken out. Anything else - MapServer's map=..., a key -
    // stays.
    static readonly HashSet<string> Written = new(StringComparer.OrdinalIgnoreCase)
    {
        "service", "request", "version", "layers", "styles", "srs", "crs", "bbox",
        "width", "height", "format", "transparent",
    };

    /// <summary>Layers built by this node. It should reach 1 and stay there.</summary>
    internal int LayersBuilt => _tiles.LayersBuilt;

    /// <summary>What keeps tiles from being drawn or kept, or null.</summary>
    internal string? Error => _tiles.Error;

    /// <summary>
    /// Configures the WMS layer.
    /// </summary>
    /// <remarks>
    /// Off until Enabled is switched on; then asks for the tiles a drawn map shows.
    /// A URL that is not http(s), or an empty Layers, is refused; Error Message says which.
    /// </remarks>
    /// <param name="layersBuilt">How many times the layer was built. It should stay at 1 until an input changes.</param>
    /// <param name="success">False while the inputs are refused or the cache folder cannot be used.</param>
    /// <param name="errorMessage">Why no tiles are fetched or kept; empty otherwise. Layers as GetCapabilities lists them.</param>
    /// <param name="url">The service address, e.g. https://ows.terrestris.de/osm/service</param>
    /// <param name="layers">The service's layer names to draw, comma separated, bottom first.</param>
    /// <param name="styles">One style name per layer, comma separated. Empty uses the service's default.</param>
    /// <param name="transparent">Asks for a transparent background, for a layer drawn over another.</param>
    /// <param name="attribution">The credit the service requires. It is printed bottom right on the map.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as LayerInfo reports it.</param>
    /// <param name="cache">The output of a TileCache node. Unconnected uses the default folder.</param>
    /// <param name="enabled">Fetches tiles while on. Off gives no layer.</param>
    /// <returns>The layer, for a Map's Layers, or nothing while Enabled is off or the inputs are unusable.</returns>
    public ILayer? Update(
        out int layersBuilt,
        out bool success,
        out string errorMessage,
        [Pin(Name = "URL")] string url = "",
        string layers = "",
        string styles = "",
        bool transparent = false,
        string attribution = "",
        float opacity = 1f,
        string name = "WMS",
        TileDiskCache? cache = null,
        bool enabled = false)
    {
        var baseUrl = BaseUrl(url, out var problem);
        var layerList = List(layers);
        // Styles pair with layers by position, so an empty entry ("a,,b": the second layer's
        // default) is kept; only a wholly empty pin means "no styles named".
        var styleList = string.IsNullOrWhiteSpace(styles)
            ? Array.Empty<string>()
            : styles.Split(',', StringSplitOptions.TrimEntries);
        if (problem is null && layerList.Length == 0)
            problem = "Layers is empty";

        var credit = attribution ?? string.Empty;
        var layersText = string.Join(",", layerList);
        var stylesText = string.Join(",", styleList);
        var transparentText = transparent ? "TRUE" : "FALSE";

        // \n cannot occur in any part, so the parts cannot run into each other.
        var key = string.Join("\n", baseUrl, layersText, stylesText, transparentText, credit);
        // A URL with a fragment, so the cache folder starts with the host and the rest tells layers apart.
        var cacheKey = $"{baseUrl}#wms|{layersText}|{stylesText}|{transparentText}";

        var layer = _tiles.Update(problem, key, cacheKey, credit, YAxis.OSM, "image/png",
            schema => new WmscRequest(baseUrl, schema, layerList,
                styles: styleList.Length == 0 ? new[] { "" } : styleList,
                customParameters: new Dictionary<string, string> { ["TRANSPARENT"] = transparentText },
                version: "1.1.1"),
            opacity, name, cache, enabled, followsMap: true);

        layersBuilt = LayersBuilt;
        Outcome.Set(Error, out success, out errorMessage);
        return layer;
    }

    /// <summary>The service address without the parameters this node writes, or why there is none.</summary>
    internal static string BaseUrl(string? url, out string? problem)
    {
        problem = null;
        var text = (url ?? string.Empty).Trim();

        // "" for no URL at all: nothing connected, which is not an error (UrlTileLayer).
        if (text.Length == 0)
        {
            problem = "";
            return string.Empty;
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            problem = "the URL is not http:// or https://";
            return string.Empty;
        }

        var kept = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !Written.Contains(p.Split('=', 2)[0]))
            .ToArray();

        var path = uri.GetLeftPart(UriPartial.Path);
        return kept.Length == 0 ? path : path + "?" + string.Join("&", kept);
    }

    static string[] List(string? text) => (text ?? string.Empty)
        .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Releases the layer and aborts any tile fetch still in flight.</summary>
    public void Dispose() => _tiles.Dispose();
}
