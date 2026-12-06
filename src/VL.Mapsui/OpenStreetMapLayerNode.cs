using System;
using VL.Core.Import;

// global:: throughout this file: our own namespace is VL.Mapsui, so a bare "Mapsui.Tiling"
// binds to VL.Mapsui.Tiling and does not exist.
using ILayer = global::Mapsui.Layers.ILayer;
using TileLayer = global::Mapsui.Tiling.Layers.TileLayer;
using OpenStreetMap = global::Mapsui.Tiling.OpenStreetMap;

// A path in VL is its own type, not a string: 54 members of VL.CoreLib take VL.Lib.IO.Path, and a
// Path IOBox opens a directory chooser on SHIFT+rightclick. A string pin would make the author type
// it out.
using VLPath = VL.Lib.IO.Path;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// A process node, and that is not a style choice. A tile layer owns HTTP connections and a disk
// cache. As a plain static method it would be evaluated once per frame, which is how an earlier
// version of this package built sixty tile layers a second, exhausted a machine's ephemeral ports
// and took a home network down.
//
// Hand the output to a Map node. Two of them can go into one map, and a patch can put its own
// layers alongside; that is the point of it being a separate node rather than something hidden
// inside a single map-shaped thing. Uses Mapsui and BruTile.

/// <summary>
/// Shows OpenStreetMap tiles as a map layer.
/// </summary>
/// <remarks>
/// Nothing is fetched until Enabled is switched on.
/// Tiles are © OpenStreetMap contributors (ODbL).
/// </remarks>
[ProcessNode(Name = "OpenStreetMap", Category = "Mapsui.Layers")]
public class OpenStreetMapLayerNode : IDisposable
{
    // OSM's tile usage policy requires a User-Agent naming the application. The default one is
    // not acceptable for anything beyond a first trial. Shared with the XYZ node: any tile server
    // deserves to know who is asking, and a shared constant means one place to change it.
    internal const string UserAgent = "VL.Mapsui/0.0.6-alpha (+https://github.com/rednotfound/VL.Mapsui)";

    // The disk folder key for OSM's standard tiles. Shared with OsmBasemap (the GeometryEditor's
    // basemap), so a place seen on a map is in the editor offline, and the other way round.
    internal const string CacheKey = "https://tile.openstreetmap.org/standard";

    TileLayer? _layer;
    TileDiskCache? _attached;
    string _status = "off - switch Enabled on to fetch";

    /// <summary>
    /// The OSM tile source, built once and reused for every layer this node makes.
    /// </summary>
    /// <remarks>
    /// See <c>XyzTileLayerNode</c> for the full reason. Short version: every
    /// <c>HttpTileSource</c> owns an <c>HttpClient</c>, BruTile's source is not
    /// <c>IDisposable</c>, and so nothing ever releases it. One source per node, not one per
    /// rebuild.
    /// </remarks>
    global::BruTile.ITileSource? _source;

    /// <summary>Layers built by this node.</summary>
    internal int LayersBuilt { get; private set; }

    /// <summary>Where this layer's tiles go, or why they are not kept.</summary>
    /// <remarks>
    /// Read every frame rather than remembered from the build, so the count grows while tiles
    /// arrive. The disk walk behind it is throttled to once every couple of seconds.
    /// </remarks>
    internal string CacheStatus => _layer is not null && _attached is { IsOn: true }
        ? TileCache.Describe(_attached.Folder)
        : _status;

    // Enabled defaults to off because opening a document in vvvv runs it. A layer that fetches the
    // moment a patch is opened gives whoever opened it no chance to decline.
    //
    // Cache takes the output of a TileCache node, and nothing else decides where tiles go. Leave it
    // unconnected for the default location; wire a TileCache node to move the folder or switch
    // caching off. Keeping tiles that were drawn is what OSM's policy asks for; what it forbids is
    // the opposite, fetching tiles nobody is looking at.
    //
    // There is no folder pin here on purpose. It used to be one, typed as a Path, with "leave it
    // empty for the default" written on it - and an empty Path IOBox is not empty. VL resolves it
    // against the document and hands the node the patch's own folder, so 444 tiles were written
    // next to two repositories while every guard reported success. A folder is now decided in one
    // place, by a node whose whole job that is.
    //
    // Cache Status reports the folder this layer actually writes to and how much is in it, or the
    // reason nothing is kept. A folder that cannot be used does NOT silently fall back to the
    // default: files appearing somewhere nobody asked for, with nothing to say so, is the worse
    // outcome.
    //
    // Layers Built should settle at 1 and stay there. A number that climbs frame after frame means
    // an input is changing every frame, and every rebuild starts a fresh round of tile requests -
    // the failure that once exhausted a machine's ephemeral ports and took a home network down. It
    // is an output pin rather than something hidden in an overlay so a patch can watch it, or act
    // on it.

    // ENABLED IS OFF BY DEFAULT again since 2026-12-05 (docs/PLAN-NODES.md 1.3), the maintainer's
    // decision of 2026-11-28 for the whole family ("我以为xyz什么的默认也是关的，只有render默认是开就行"),
    // measured against vvvv's own packs: UdpClient, VideoPlayer, SerialPort and the like are off,
    // renderers are on. From 2026-11-15 to 12-05 it was on, by the map libraries' habit. Opening a
    // document runs it, and whoever opened it has agreed to nothing yet. Status says how to switch
    // it on. What protects OSM's servers once it is on is unchanged: one tile source per node however
    // often the layer is rebuilt, only drawn tiles requested, a week's disk cache, a User-Agent
    // naming this package.
    //
    // Opacity and Name are set on the layer every frame rather than rebuilt: they are properties,
    // and a rebuild is a new round of tile requests.

    /// <summary>
    /// Configures the OpenStreetMap layer.
    /// </summary>
    /// <remarks>
    /// Off until Enabled is switched on; then fetches the tiles a drawn map shows.
    /// Tiles that were drawn are kept in %LOCALAPPDATA%\VL.Mapsui\tiles unless a TileCache node says otherwise.
    /// </remarks>
    /// <param name="layersBuilt">How many times the layer was built. It should stay at 1.</param>
    /// <param name="status">The folder tiles are kept in and how much is there, or why nothing is fetched.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as LayerInfo reports it.</param>
    /// <param name="cache">The output of a TileCache node. Unconnected uses the default folder.</param>
    /// <param name="enabled">Fetches tiles while on. Off gives no layer.</param>
    /// <returns>The layer, for a Map's Layers, or nothing while Enabled is off.</returns>
    public ILayer? Update(
        out int layersBuilt,
        out string status,
        float opacity = 1f,
        string name = "OpenStreetMap",
        TileDiskCache? cache = null,
        bool enabled = false)
    {
        if (!enabled)
        {
            Release();
            layersBuilt = LayersBuilt;
            status = CacheStatus;
            return null;
        }

        // Nothing connected means the default cache, which is the policy-compliant answer: not
        // caching would refetch the same view on every restart. A TileCache node that is switched
        // off hands over a cache that is off rather than null, so the two cases stay apart.
        var wanted = cache ?? TileCache.Default();

        // Only a change to what the tile source *is* rebuilds, and the cache is part of that: it
        // is attached at construction. Compared by reference, because that is what a cache's
        // identity is now - a node hands out the same instance every frame. Where the map looks is
        // the navigator's business and never reaches this node.
        if (_layer is null || !ReferenceEquals(wanted, _attached))
        {
            Release();
            _layer = Build(wanted, out _status);
            _attached = wanted;
            LayersBuilt++;
        }

        _layer.Opacity = Math.Clamp(opacity, 0f, 1f);
        if (_layer.Name != name) _layer.Name = name;

        layersBuilt = LayersBuilt;
        status = MapCrs.OffMap("OpenStreetMap", _layer) ?? CacheStatus;
        return _layer;
    }

    TileLayer Build(TileDiskCache cache, out string status)
    {
        // Mapsui's factory is called ONCE and the source is kept; later rebuilds wrap it in a
        // fresh layer. Every HttpTileSource constructs an HttpClient and BruTile's is not
        // IDisposable, so building a new source each time toggling Enabled rebuilt the layer
        // leaked one connection pool per toggle. Layers are cheap; sources are not.
        //
        // The layer is a CrsTileLayer (phase 3): on a map with another SRID it fetches and draws
        // nothing. Mapsui's factory still defines the source; its own layer is let go at once.
        if (_source is null)
        {
            using var made = OpenStreetMap.CreateTileLayer(UserAgent);
            _source = made.TileSource;
        }
        var layer = new CrsTileLayer(_source, MapCrs.Code(MapCrs.WebMercator)) { Name = "OpenStreetMap" };

        // Switched off, or a folder that did not work. Both arrive as a cache that is not on, and
        // both are reported rather than quietly replaced by the default.
        //
        // Mapsui's factory takes a user agent and nothing else, so the disk cache is attached
        // afterwards. Keeping Mapsui's own definition of the OSM source is worth more than
        // rebuilding one here out of BruTile primitives.
        if (layer.TileSource is not BruTile.Web.HttpTileSource http)
        {
            status = cache.IsOn ? "cannot cache: the tile source is not an HttpTileSource"
                                : TileCache.Describe(cache);
            return layer;
        }

        // Assigned on both branches: a reused source arrives carrying whatever cache it was given
        // last time, so an early return would leave the old FileCache attached and "off" would
        // quietly keep writing.
        if (!cache.IsOn)
        {
            http.PersistentCache = new BruTile.Cache.NullCache();
            status = TileCache.Describe(cache);
            return layer;
        }

        // Its own folder under the cache root. Sharing one with XYZ meant whichever source drew
        // first owned every tile, so switching basemaps did nothing at all - see TileDiskCache.CacheFor.
        http.PersistentCache = cache.CacheFor(CacheKey)!;
        status = cache.Folder;      // CacheStatus re-reads the size every frame from here on
        return layer;
    }

    void Release()
    {
        // AbortFetch before Dispose. The ORDER is right; the reason first written here was not.
        // AbortFetch does not cancel a download - BruTile calls GetByteArrayAsync with no
        // CancellationToken, so up to four in-flight requests finish regardless. What it does is
        // drain the QUEUE, which holds up to 128 tiles, and shrink the window on a real hazard:
        // BruTile's MemoryCache.Add never checks _disposed, so a worker landing after Dispose
        // silently refills a cache that will never be emptied again.
        //
        // The source is NOT released here. It is reused, and BruTile gives no way to release it.
        _layer?.AbortFetch();
        _layer?.Dispose();
        _layer = null;
        _attached = null;
        _status = "off - switch Enabled on to fetch";
    }

    /// <summary>Releases the layer and aborts any tile fetch still in flight.</summary>
    public void Dispose() => Release();
}
