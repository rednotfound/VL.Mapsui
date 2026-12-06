using System;
using System.Collections.Generic;

using TileLayer = global::Mapsui.Tiling.Layers.TileLayer;
using HttpTileSource = BruTile.Web.HttpTileSource;
using BasicRequest = BruTile.Web.BasicRequest;
using IRequest = BruTile.Web.IRequest;
using ITileSchema = BruTile.ITileSchema;
using GlobalSphericalMercator = BruTile.Predefined.GlobalSphericalMercator;
using YAxis = BruTile.YAxis;
using BruTileAttribution = BruTile.Attribution;

namespace VL.Mapsui;

// The tile layer behind XYZ, TMS and WMS: one HTTP tile source over Web Mercator, built once and
// rebuilt only when what the source IS changes. The nodes differ only in how a tile becomes a URL -
// a template read top-down (XYZ) or bottom-up (TMS, TmsAxisFacts), or a WMS GetMap per tile
// (WmsTileFacts) - so they share this rather than each carrying a copy of the lifetime rules below.
// Two copies would drift, and the cost of drift here is rule 1's incident.
//
// On a map with another SRID (Map's SRID, phase 3): XYZ and TMS are cut in Web Mercator and draw
// nothing there (CrsTileLayer refuses the fetch by the map's own FetchInfo.CRS); WMS follows the map
// and asks the server for its SRID - the tile grid is only numbers, a GetMap takes any BBOX. The map's
// SRID reaches this node through MapCrs; the last one heard is kept (MapCrs.TryOf), so switching
// Enabled off and on again on such a map builds one layer for its SRID, not a 3857 one first.
//
// Internal on purpose: no node is made of it (ImportAsIs imports public types only).
internal sealed class UrlTileLayer : IDisposable
{
    internal const string Off = "off - switch Enabled on to fetch";

    readonly string _kind;

    TileLayer? _layer;
    TileDiskCache? _attached;
    string _key = string.Empty;
    string _status = Off;
    int _mapSrid = MapCrs.WebMercator;

    // One tile source per identity this layer has been given, kept for reuse.
    //
    // Layers are cheap and sources are not, and only the expensive half needs keeping.
    // `new TileLayer(existingSource)` is legal and a source may back several layers, whereas every
    // HttpTileSource constructs its own HttpClient - and BruTile's HttpTileSource is NOT IDisposable,
    // so nothing ever releases it. Rebuilding the source on every switch therefore leaked one
    // connection pool per switch: this package's 17,000-connection incident at a slower clock.
    //
    // Per node instance rather than static, deliberately: PersistentCache is settable on the source,
    // so two nodes on the same URL but given different TileCache folders would fight over one source.
    //
    // The key includes the attribution because BruTile bakes it into the source at construction, so
    // a source reused under a different credit would carry the old one.
    readonly Dictionary<string, HttpTileSource> _sources = new(StringComparer.Ordinal);

    /// <param name="kind">"XYZ", "TMS" or "WMS" - the source's name and the layer's default name.</param>
    internal UrlTileLayer(string kind) => _kind = kind;

    internal int LayersBuilt { get; private set; }

    /// <summary>Where this layer's tiles go, or why they are not kept.</summary>
    internal string CacheStatus => _layer is not null && _offMap is { } off
        ? off
        : _layer is not null && _attached is { IsOn: true }
        ? TileCache.Describe(_attached.Folder)
        : _status;

    string? _offMap;

    /// <param name="problem">Why the inputs cannot address tiles, or null when they can.</param>
    /// <param name="key">What the source IS: an equal key reuses the layer, a new one rebuilds it.</param>
    /// <param name="cacheKey">Names the source's folder in the disk cache; a URL, so the folder starts with its host.</param>
    /// <param name="request">Turns a tile into its URL. Called only when no source exists for the key yet.</param>
    /// <param name="followsMap">WMS: the tiles are asked for in the map's SRID. Otherwise they are Web Mercator's.</param>
    internal TileLayer? Update(string? problem, string key, string cacheKey, string attribution,
        YAxis axis, string format, Func<ITileSchema, IRequest> request,
        float opacity, string? name, TileDiskCache? cache, bool enabled, bool followsMap = false)
    {
        if (MapCrs.TryOf(_layer, out var heard)) _mapSrid = heard;
        var tileSrid = followsMap ? _mapSrid : MapCrs.WebMercator;
        if (!MapCrs.IsWebMercator(tileSrid))
        {
            // Another source and another folder per SRID; on 3857 both stay as they always were.
            key += "\n" + tileSrid;
            cacheKey += "|" + MapCrs.Code(tileSrid);
        }
        _offMap = tileSrid != _mapSrid ? MapCrs.OffMap(_kind, _layer) : null;

        if (!enabled)
        {
            Release();
            return null;
        }

        if (problem is not null)
        {
            Release();
            _status = problem;
            return null;
        }

        var wanted = cache ?? TileCache.Default();

        // What the tile source *is* rebuilds it; where the map looks never reaches this node.
        if (_layer is null
            || !ReferenceEquals(wanted, _attached)
            || !string.Equals(key, _key, StringComparison.Ordinal))
        {
            Release();
            _layer = Build(key, cacheKey, attribution, axis, format, request, wanted, tileSrid, out _status);
            _attached = wanted;
            _key = key;
            LayersBuilt++;
        }

        _layer.Opacity = Math.Clamp(opacity, 0f, 1f);
        var wantedName = name ?? _kind;
        if (_layer.Name != wantedName) _layer.Name = wantedName;
        return _layer;
    }

    /// <summary>The XYZ / TMS case: a URL template, rows counted along the given axis.</summary>
    internal TileLayer? UpdateTemplate(string? urlTemplate, string? attribution, YAxis axis,
        float opacity, string? name, TileDiskCache? cache, bool enabled)
    {
        var url = (urlTemplate ?? string.Empty).Trim();
        // JOSM's imagery index, QGIS and OpenLayers write a bottom-up row as {-y}; in a TMS layer
        // that is exactly what {y} already means, so a URL copied from them is read as it stands.
        if (axis == YAxis.TMS) url = url.Replace("{-y}", "{y}", StringComparison.Ordinal);
        var credit = attribution ?? string.Empty;
        IsUsableTemplate(url, out var problem);

        // A TMS cache key carries its axis, as a URL fragment so the folder still starts with the
        // host: the same template read top-down and bottom-up names different tiles by the same
        // z/x/y, and BruTile's FileCache stores a tile by nothing but those three numbers. XYZ keeps
        // the bare template, so the folders it has already filled stay valid.
        var cacheKey = axis == YAxis.TMS ? url + "#tms" : url;

        // \n cannot occur in either half, so the pair cannot be ambiguous.
        return Update(problem, url + "\n" + credit, cacheKey, credit, axis, "png",
            _ => new BasicRequest(url), opacity, name, cache, enabled);
    }

    // Deliberately not silent, and deliberately not clever: this checks that the three placeholders
    // are present, not that the server exists. A wrong host fails visibly on the first fetch; a
    // template with no placeholders fails invisibly, forever - every tile is the same URL.
    //
    // XYZ refuses {-y} with a pointer to TMS (which reads it before calling this): silently flipping
    // the axis would make the two nodes the same node under two names.
    internal static bool IsUsableTemplate(string url, out string? problem)
    {
        problem = null;

        if (string.IsNullOrWhiteSpace(url))
        {
            problem = "off - no URL template";
            return false;
        }

        if (url.Contains("{-y}", StringComparison.Ordinal))
        {
            problem = $"cannot use {url}: {{-y}} counts rows from the bottom - use the TMS node, where {{y}} does";
            return false;
        }

        foreach (var placeholder in new[] { "{x}", "{y}", "{z}" })
            if (!url.Contains(placeholder, StringComparison.Ordinal))
            {
                problem = $"cannot use {url}: the template needs {{x}}, {{y}} and {{z}} - without them every tile is the same URL";
                return false;
            }

        return true;
    }

    TileLayer Build(string key, string cacheKey, string attribution, YAxis axis, string format,
        Func<ITileSchema, IRequest> request, TileDiskCache cache, int tileSrid, out string status)
    {
        if (!_sources.TryGetValue(key, out var source))
        {
            // The grid's numbers are Web Mercator's either way; Srs is what a WMS request names.
            var schema = new GlobalSphericalMercator(format, axis, minZoomLevel: 0, maxZoomLevel: 19) { Srs = MapCrs.Code(tileSrid) };
            source = new HttpTileSource(
                schema,
                request(schema),
                name: _kind,
                attribution: new BruTileAttribution(attribution),
                userAgent: OpenStreetMapLayerNode.UserAgent);
            _sources[key] = source;
        }

        var layer = new CrsTileLayer(source, MapCrs.Code(tileSrid)) { Name = _kind };

        // PersistentCache is assigned on EVERY build, both branches, because a reused source
        // arrives carrying whatever cache it was given last time. Returning early here without
        // clearing it would leave the old FileCache attached, so switching the cache off would
        // quietly keep writing - a setting that reports "off" and is not.
        if (!cache.IsOn)
        {
            source.PersistentCache = new BruTile.Cache.NullCache();
            status = TileCache.Describe(cache);
            return layer;
        }

        // Keyed per source, so two services - or two styles from one service - never read each
        // other's tiles (TileDiskCache.CacheFor).
        source.PersistentCache = cache.CacheFor(cacheKey)!;
        status = cache.Folder;      // CacheStatus re-reads the size every frame from here on
        return layer;
    }

    void Release()
    {
        // AbortFetch before Dispose. AbortFetch does not cancel a download - BruTile calls
        // GetByteArrayAsync with no CancellationToken - but it drains the QUEUE (up to 128 tiles) and
        // shrinks the window on a real hazard: BruTile's MemoryCache.Add never checks _disposed, so a
        // worker landing after Dispose silently refills a cache that will never be emptied again.
        //
        // The sources in _sources are NOT released here: they are reused across rebuilds, and
        // BruTile offers no way to release one anyway.
        _layer?.AbortFetch();
        _layer?.Dispose();
        _layer = null;
        _attached = null;
        _key = string.Empty;
        _status = Off;
    }

    public void Dispose() => Release();
}
