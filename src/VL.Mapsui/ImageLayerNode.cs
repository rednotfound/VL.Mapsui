using System;
using System.Globalization;
using System.IO;
using SkiaSharp;
using VL.Core.Import;

using VLPath = VL.Lib.IO.Path;
using Geometry = NetTopologySuite.Geometries.Geometry;
using ILayer = global::Mapsui.Layers.ILayer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using RasterFeature = global::Mapsui.Layers.RasterFeature;
using MRaster = global::Mapsui.MRaster;
using MRect = global::Mapsui.MRect;
using RasterStyle = global::Mapsui.Styles.RasterStyle;
using SphericalMercator = global::Mapsui.Projections.SphericalMercator;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser. The reasoning lives here.
//
// A picture stretched over a place: a scanned old map, a drone photo, a floor plan. The shape of
// Leaflet's imageOverlay(url, bounds) and OpenLayers' ImageStatic(url, imageExtent); MapLibre's image
// source takes four corners, which would also rotate - not offered, a rectangle covers the common case.
// docs/PLAN-NODES.md 2.8.
//
// Bounds is a geometry because that is how this family passes a place: VL.NetTopologySuite's
// Rectangle (Join Points) makes one from two corners, and any shape's bounding box works. Its SRID is
// read as Geometry reads it: 0 and 4326 are longitude/latitude, 3857 is metres as they are, anything
// else is not drawn and Error Message names it. The picture is stretched in Web Mercator, as Leaflet does, so
// a picture spanning many degrees of latitude is not a true projection of itself.
//
// Mapsui draws a RasterFeature with a RasterStyle (RasterRenderingFacts). The style keeps the decoded
// bitmaps it has drawn, up to 32 of them, keyed by raster (Mapsui's RasterStyle.RemovedUnusedBitmapsFromCache).
// Every rebuild makes a new raster, so a node that kept one style would keep up to 32 decoded copies
// of a large picture alive; each rebuild therefore empties the style's cache and disposes what it held.
// Only a new file or new Bounds rebuild; moving Bounds every frame decodes the picture every frame.
//
// Enabled is ON by default, as on Geometry: the node reads a local file and fetches nothing.

/// <summary>
/// Shows a picture stretched over a place on the map.
/// </summary>
/// <remarks>
/// The picture covers the bounding box of Bounds, read in longitude and latitude.
/// PNG or JPG; Error Message says why nothing is drawn.
/// </remarks>
[ProcessNode(Name = "ImageLayer", Category = "Mapsui.Layers")]
public class ImageLayerNode : IDisposable
{
    readonly MemoryLayer _layer = new() { Name = "ImageLayer", Style = new RasterStyle() };
    string _fileKey = "";
    byte[]? _bytes;
    MRect? _extent;

    // Not shown: it stands for "Path or Bounds not connected", which draws nothing and is no failure.
    static readonly string NothingConnected = new('-', 1);

    /// <summary>How many times the picture was placed. It should settle at 1.</summary>
    internal int RastersBuilt { get; private set; }

    /// <summary>How many times the file was read.</summary>
    internal int FilesRead { get; private set; }

    internal RasterStyle Style => (RasterStyle)_layer.Style!;

    /// <summary>
    /// Configures the image layer.
    /// </summary>
    /// <remarks>
    /// A new file or new Bounds places the picture again; build Bounds once rather than every frame.
    /// </remarks>
    /// <param name="success">False while a connected picture cannot be drawn.</param>
    /// <param name="errorMessage">Why the picture is not drawn; empty when it is. PNG or JPG, Bounds in SRID 4326 or 3857.</param>
    /// <param name="path">A PNG or JPG file.</param>
    /// <param name="bounds">A geometry whose bounding box the picture covers, in longitude and latitude.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as Pick and LayerInfo report it.</param>
    /// <param name="enabled">Hides the layer while off, without rebuilding it.</param>
    /// <returns>The layer, for a Map's Layers.</returns>
    public ILayer Update(
        out bool success,
        out string errorMessage,
        VLPath? path = null,
        Geometry? bounds = null,
        float opacity = 1f,
        string name = "ImageLayer",
        bool enabled = true)
    {
        // On a map with another SRID (MapCrs, one frame late) Bounds is read in that SRID.
        var mapSrid = MapCrs.Of(_layer);
        var problem = ReadFile(path);
        MRect? extent = null;
        if (problem is null)
        {
            extent = ExtentOf(bounds, mapSrid, out var boundsProblem);
            if (boundsProblem is not null)
                problem = ReferenceEquals(boundsProblem, NothingConnected) ? boundsProblem : "not drawn: Bounds " + boundsProblem;
        }

        if (problem is not null)
        {
            if (_layer.Features is not null && _extent is not null) Place(null);
            _extent = null;
        }
        else if (_extent is null || !Same(_extent, extent!) || _placedKey != _fileKey)
        {
            _extent = extent;
            Place(new RasterFeature(new MRaster(_bytes!, extent!)));
        }
        MapCrs.MarkBuilt(_layer, mapSrid);

        _layer.Opacity = Math.Clamp(opacity, 0f, 1f);
        _layer.Enabled = enabled;
        if (_layer.Name != name) _layer.Name = name;

        // A missing Path or Bounds is nothing connected, not a failure (the marker string is ours).
        Outcome.Set(ReferenceEquals(problem, NothingConnected) ? null : problem, out success, out errorMessage);
        return _layer;
    }

    string _placedKey = "";

    void Place(RasterFeature? feature)
    {
        // The style's cache holds the decoded picture of every raster it drew; the old raster is
        // never drawn again, so its bitmap is released now rather than kept among 32.
        foreach (var bitmap in Style.TileCache.Values)
            (bitmap as IDisposable)?.Dispose();
        Style.TileCache.Clear();

        _layer.Features = feature is null ? Array.Empty<global::Mapsui.IFeature>() : new global::Mapsui.IFeature[] { feature };
        _placedKey = feature is null ? "" : _fileKey;
        if (feature is not null) RastersBuilt++;
    }

    /// <summary>Reads the file when it is new or changed on disk; null when there is a picture.</summary>
    string? ReadFile(VLPath? path)
    {
        var key = ImageSymbolStyleNode.KeyFor(path, out var file, out var problem);
        if (file is null)
        {
            _fileKey = "";
            _bytes = null;
            return problem ?? NothingConnected;
        }
        if (key == _fileKey && _bytes is not null) return null;

        try
        {
            FilesRead++;
            var bytes = File.ReadAllBytes(file);
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data);
            if (codec is null) throw new InvalidDataException("not a picture");
            _bytes = bytes;
            _fileKey = key;
            return null;
        }
        catch (Exception e)
        {
            _fileKey = "";
            _bytes = null;
            return $"cannot read {Path.GetFileName(file)}: {e.Message}";
        }
    }

    /// <summary>The bounding box of a geometry in Web Mercator metres, or why there is none.</summary>
    internal static MRect? ExtentOf(Geometry? bounds, out string? problem) => ExtentOf(bounds, MapCrs.WebMercator, out problem);

    /// <summary>The bounding box of a geometry in the map's coordinates, or why there is none.</summary>
    internal static MRect? ExtentOf(Geometry? bounds, int mapSrid, out string? problem)
    {
        problem = null;
        if (bounds is null || bounds.IsEmpty)
        {
            problem = NothingConnected;
            return null;
        }
        // The problems are said of the geometry, without a subject: ImageLayer says "Bounds ...",
        // Map says "Max Bounds ...".
        if (!GeometryLayerNode.CanDraw(bounds, mapSrid))
        {
            problem = MapCrs.IsWebMercator(mapSrid)
                ? $"is in EPSG:{bounds.SRID}"
                : $"is in EPSG:{bounds.SRID}, the map in {MapCrs.Code(mapSrid)}";
            return null;
        }

        // The envelope's four numbers, projected - not a projected copy of the geometry, which would
        // allocate every frame for a Bounds rebuilt upstream every frame.
        var e = bounds.EnvelopeInternal;
        if (e.Width == 0 || e.Height == 0)
        {
            problem = "has no area";
            return null;
        }
        if (GeometryLayerNode.IsWebMercator(bounds.SRID) || !MapCrs.IsWebMercator(mapSrid))
            return new MRect(e.MinX, e.MinY, e.MaxX, e.MaxY);

        var (minX, minY) = SphericalMercator.FromLonLat(e.MinX, Math.Clamp(e.MinY, -85.06, 85.06));
        var (maxX, maxY) = SphericalMercator.FromLonLat(e.MaxX, Math.Clamp(e.MaxY, -85.06, 85.06));
        return new MRect(minX, minY, maxX, maxY);
    }

    static bool Same(MRect a, MRect b)
        => a.MinX == b.MinX && a.MinY == b.MinY && a.MaxX == b.MaxX && a.MaxY == b.MaxY;


    /// <summary>Releases the decoded picture.</summary>
    public void Dispose()
    {
        Place(null);
        _layer.Dispose();
    }
}
