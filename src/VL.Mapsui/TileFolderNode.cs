using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VL.Core.Import;

using VLPath = VL.Lib.IO.Path;
using ILayer = global::Mapsui.Layers.ILayer;
using TileLayer = global::Mapsui.Tiling.Layers.TileLayer;
using FileCache = BruTile.Cache.FileCache;
using GlobalSphericalMercator = BruTile.Predefined.GlobalSphericalMercator;
using ITileProvider = BruTile.ITileProvider;
using TileInfo = BruTile.TileInfo;
using TileSource = BruTile.TileSource;
using YAxis = BruTile.YAxis;
using BruTileAttribution = BruTile.Attribution;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser. The reasoning lives here.
//
// docs/PLAN-NODES.md 2.16, the maintainer's (2026-12-05): maps offline, and a big picture cut into
// tiles - gdal2tiles writes {z}/{x}/{y}.png and numbers rows TMS-style by default, hence the TMS
// switch (TileFolderFacts: the same four files drawn the other way up). The open answer once MBTiles
// (Mapbox's) was refused. Enabled is ON, as on Geometry and ImageLayer: it reads a local folder and
// fetches nothing.
//
// Measured before wrapping (TileFolderFacts, 2026-12-06):
// - BruTile's FileCache CREATES its folder when it is missing. A node handed a typo would make a new
//   empty folder on disk and report nothing. So the folder is checked here first, and a missing one
//   is refused by name - the same family of mistake as rule 8's 444 stray tiles.
// - BruTile's FileTileProvider throws for every missing tile. The provider here answers null instead,
//   and the layer goes idle without asking again.
// - The schema ends at the deepest level found in the folder: past it, Mapsui draws those tiles larger
//   (overzoom) instead of asking for tiles that are not there.
//
// Only a change to what the folder IS (path, format, axis, credit) rebuilds; the folder is read for its
// levels then, not per frame. A tile source here owns no connection, so a rebuild leaks nothing.

/// <summary>
/// Shows tiles from a folder on disk, as {z}/{x}/{y}.png, as a map layer.
/// </summary>
/// <remarks>
/// For maps offline or a big picture cut into tiles (gdal2tiles: switch TMS on).
/// Min and Max Zoom Level say which levels the folder holds; Error Message why nothing is drawn.
/// </remarks>
[ProcessNode(Name = "TileFolder", Category = "Mapsui.Layers")]
public class TileFolderNode : IDisposable
{
    TileLayer? _layer;
    string _key = "";
    string? _error;
    (int min, int max) _levels;

    /// <summary>Layers built by this node. It should settle at 1.</summary>
    internal int LayersBuilt { get; private set; }

    internal TileLayer? Layer => _layer;

    /// <summary>
    /// Configures the tile folder layer.
    /// </summary>
    /// <param name="minZoomLevel">The lowest zoom level folder found, e.g. for Map's Min Zoom Level; 0 while none is.</param>
    /// <param name="maxZoomLevel">The highest zoom level folder found, e.g. for Map's Max Zoom Level; 0 while none is.</param>
    /// <param name="success">False while a connected folder cannot be drawn.</param>
    /// <param name="errorMessage">Why the folder is not drawn; empty otherwise. A whole path to {z}/{x}/{y} tiles.</param>
    /// <param name="folder">The folder holding the zoom level folders 0, 1, 2 ...</param>
    /// <param name="format">The tiles' file extension: png, jpg or webp.</param>
    /// <param name="tms">On for rows counted from the bottom, as gdal2tiles writes them.</param>
    /// <param name="attribution">The credit the tiles' source requires. It is printed bottom right on the map.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as LayerInfo reports it.</param>
    /// <param name="enabled">Hides the layer while off, without rebuilding it.</param>
    /// <returns>The layer, for a Map's Layers, or nothing while no folder of tiles is given.</returns>
    public ILayer? Update(
        out int minZoomLevel,
        out int maxZoomLevel,
        out bool success,
        out string errorMessage,
        VLPath? folder = null,
        string format = "png",
        [Pin(Name = "TMS")] bool tms = false,
        string attribution = "",
        float opacity = 1f,
        string name = "TileFolder",
        bool enabled = true)
    {
        var problem = Check(folder, format, out var path, out var extension);
        if (problem is not null)
        {
            Release();
            (minZoomLevel, maxZoomLevel) = (0, 0);
            // "" stands for no folder at all: nothing connected, no failure.
            Outcome.Set(problem.Length == 0 ? null : problem, out success, out errorMessage);
            return null;
        }

        var key = string.Join("\n", path!.ToLowerInvariant(), extension, tms ? "tms" : "xyz", attribution ?? "");
        if (_layer is null || key != _key)
        {
            Release();
            _layer = Build(path!, extension!, tms, attribution ?? "", out _error, out _levels);
            _key = key;
            if (_layer is not null) LayersBuilt++;
        }

        (minZoomLevel, maxZoomLevel) = _levels;
        Outcome.Set(MapCrs.OffMap("TileFolder", _layer) ?? _error, out success, out errorMessage);
        if (_layer is null) return null;

        _layer.Opacity = Math.Clamp(opacity, 0f, 1f);
        if (_layer.Name != name) _layer.Name = name;
        _layer.Enabled = enabled;
        return _layer;
    }

    // Every frame, so a folder deleted or renamed under a running patch is reported. Cheap: two stats.
    static string? Check(VLPath? folder, string? format, out string? path, out string? extension)
    {
        path = null;
        extension = (format ?? "").Trim().TrimStart('.').ToLowerInvariant();
        var p = folder?.ToString();
        // The folder's name only, not its path: an Error Message IOBox is narrow (ImageSymbolStyleNode.KeyFor).
        if (string.IsNullOrWhiteSpace(p)) return "";
        if (!Path.IsPathRooted(p)) return $"{p} is a relative path";
        if (File.Exists(p)) return $"{Path.GetFileName(p)} is a file, not a folder";
        if (!Directory.Exists(p)) return $"folder not found: {Path.GetFileName(p.TrimEnd('\\', '/'))}";
        if (extension.Length == 0) return "Format is empty";
        path = Path.GetFullPath(p).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return null;
    }

    static TileLayer? Build(string path, string extension, bool tms, string attribution, out string? error, out (int min, int max) levelsFound)
    {
        var levels = Directory.EnumerateDirectories(path)
            .Select(d => int.TryParse(Path.GetFileName(d), NumberStyles.None, CultureInfo.InvariantCulture, out var z) ? z : -1)
            .Where(z => z is >= 0 and <= 24)
            .OrderBy(z => z)
            .ToArray();
        levelsFound = (0, 0);
        if (levels.Length == 0)
        {
            error = $"no zoom level folders in {Path.GetFileName(path)}";
            return null;
        }

        int min = levels[0], max = levels[^1];
        levelsFound = (min, max);

        // A folder of .jpg read as png draws nothing and says nothing; say it here, from one column.
        var column = Directory.EnumerateDirectories(Path.Combine(path, max.ToString(CultureInfo.InvariantCulture))).FirstOrDefault();
        var sample = column is null ? null : Directory.EnumerateFiles(column).FirstOrDefault();
        if (sample is not null && !string.Equals(Path.GetExtension(sample).TrimStart('.'), extension, StringComparison.OrdinalIgnoreCase))
        {
            error = $"the tiles are .{Path.GetExtension(sample).TrimStart('.')}, Format is {extension}";
            return null;
        }

        // The folder exists (Check), so FileCache does not create one.
        // From level 0, not from the lowest level found: until 2026-12-11 the schema started at `min`,
        // and Mapsui made that a camera limit (14-16 held the map at 14-17; LayerZoomRangeFacts). Now Map
        // alone limits the camera; above the folder's levels this layer finds no files and draws nothing,
        // and a schema starting at 14 would have it ask for level-14 tiles across a whole-world view.
        var schema = new GlobalSphericalMercator(extension, tms ? YAxis.TMS : YAxis.OSM, 0, max);
        var source = new TileSource(new FolderTiles(new FileCache(path, extension)), schema)
        {
            Name = "TileFolder",
            Attribution = new BruTileAttribution(attribution),
        };
        error = null;
        // A CrsTileLayer: on a map with another SRID it draws nothing (phase 3; MapCrs.OffMap says so).
        return new CrsTileLayer(source, MapCrs.Code(MapCrs.WebMercator)) { Name = "TileFolder" };
    }

    // BruTile's FileTileProvider throws FileNotFoundException for every tile not on disk; a folder cut
    // from one picture has none outside it. null is "no tile" to Mapsui's fetcher (TileFolderFacts).
    sealed class FolderTiles : ITileProvider
    {
        readonly FileCache _cache;
        public FolderTiles(FileCache cache) => _cache = cache;
        public Task<byte[]?> GetTileAsync(TileInfo tileInfo) => Task.FromResult<byte[]?>(_cache.Find(tileInfo.Index));
    }

    void Release()
    {
        _layer?.AbortFetch();
        _layer?.Dispose();
        _layer = null;
        _key = "";
    }

    /// <summary>Releases the layer.</summary>
    public void Dispose() => Release();
}
