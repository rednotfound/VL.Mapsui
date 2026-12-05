using System;
using System.Collections.Generic;

using TileLayer = global::Mapsui.Tiling.Layers.TileLayer;
using HttpTileSource = BruTile.Web.HttpTileSource;
using GlobalSphericalMercator = BruTile.Predefined.GlobalSphericalMercator;
using YAxis = BruTile.YAxis;
using BruTileAttribution = BruTile.Attribution;

namespace VL.Mapsui;

// The tile layer behind XYZ and TMS: one URL template, one attribution, one cache, built once and
// rebuilt only when what the source IS changes. The two nodes differ in one thing, the direction rows
// are counted in (TmsAxisFacts), so they share this rather than each carrying a copy of the lifetime
// rules below - two copies of those would drift, and the cost of drift here is rule 1's incident.
//
// Internal on purpose: no node is made of it (ImportAsIs imports public types only).
internal sealed class UrlTileLayer : IDisposable
{
    internal const string Off = "off - switch Enabled on to fetch";

    readonly YAxis _axis;
    readonly string _kind;

    TileLayer? _layer;
    TileDiskCache? _attached;
    string _url = string.Empty;
    string _attribution = string.Empty;
    string _status = Off;

    // One tile source per URL this layer has been given, kept for reuse.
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
    // Keyed on URL AND attribution because BruTile bakes the attribution into the source at
    // construction, so a source reused under a different credit would carry the old one.
    readonly Dictionary<string, HttpTileSource> _sources = new(StringComparer.Ordinal);

    /// <param name="axis">Which way tile rows are counted: OSM from the top, TMS from the bottom.</param>
    /// <param name="kind">"XYZ" or "TMS" - the source's name and the layer's default name.</param>
    internal UrlTileLayer(YAxis axis, string kind)
    {
        _axis = axis;
        _kind = kind;
    }

    internal int LayersBuilt { get; private set; }

    /// <summary>Where this layer's tiles go, or why they are not kept.</summary>
    internal string CacheStatus => _layer is not null && _attached is { IsOn: true }
        ? TileCache.Describe(_attached.Folder)
        : _status;

    internal TileLayer? Update(string? urlTemplate, string? attribution, float opacity, string? name,
        TileDiskCache? cache, bool enabled)
    {
        if (!enabled)
        {
            Release();
            return null;
        }

        var wanted = cache ?? TileCache.Default();
        var url = Normalize((urlTemplate ?? string.Empty).Trim());
        var credit = attribution ?? string.Empty;

        if (!IsUsable(url, out var problem))
        {
            Release();
            _status = problem!;
            return null;
        }

        // What the tile source *is* rebuilds it; where the map looks never reaches this node.
        if (_layer is null
            || !ReferenceEquals(wanted, _attached)
            || !string.Equals(url, _url, StringComparison.Ordinal)
            || !string.Equals(credit, _attribution, StringComparison.Ordinal))
        {
            Release();
            _layer = Build(url, credit, wanted, out _status);
            _attached = wanted;
            _url = url;
            _attribution = credit;
            LayersBuilt++;
        }

        _layer.Opacity = Math.Clamp(opacity, 0f, 1f);
        var wantedName = name ?? _kind;
        if (_layer.Name != wantedName) _layer.Name = wantedName;
        return _layer;
    }

    // JOSM's imagery index, QGIS and OpenLayers write a bottom-up row as {-y}. In a TMS layer that is
    // exactly what {y} already means, so a URL copied from them is read as it stands. In an XYZ layer
    // it is not translated but refused with a pointer to TMS: silently flipping the axis would make
    // the two nodes the same node under two names.
    string Normalize(string url)
        => _axis == YAxis.TMS ? url.Replace("{-y}", "{y}", StringComparison.Ordinal) : url;

    // Deliberately not silent, and deliberately not clever: this checks that the three placeholders
    // are present, not that the server exists. A wrong host fails visibly on the first fetch; a
    // template with no placeholders fails invisibly, forever - every tile is the same URL.
    internal static bool IsUsable(string url, out string? problem)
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

    TileLayer Build(string url, string attribution, TileDiskCache cache, out string status)
    {
        // \n cannot occur in either half, so the pair cannot be ambiguous.
        var key = url + "\n" + attribution;
        if (!_sources.TryGetValue(key, out var source))
        {
            source = new HttpTileSource(
                new GlobalSphericalMercator(_axis),
                url,
                name: _kind,
                attribution: new BruTileAttribution(attribution),
                userAgent: OpenStreetMapLayerNode.UserAgent);
            _sources[key] = source;
        }

        var layer = new TileLayer(source) { Name = _kind };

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

        // Keyed on the template, so two services - or two styles from one service - never read each
        // other's tiles (TileDiskCache.CacheFor). A TMS key carries its axis as well, as a URL fragment so the folder still starts with the host: the same
        // template read top-down and bottom-up names different tiles by the same z/x/y, and BruTile's
        // FileCache stores a tile by nothing but those three numbers. XYZ keeps the bare template, so
        // the folders it has already filled stay valid.
        source.PersistentCache = cache.CacheFor(_axis == YAxis.TMS ? url + "#tms" : url)!;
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
        _url = string.Empty;
        _attribution = string.Empty;
        _status = Off;
    }

    public void Dispose() => Release();
}
