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
// else is not drawn and Status names it. The picture is stretched in Web Mercator, as Leaflet does, so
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
/// PNG or JPG; Status says what was read or why nothing is drawn.
/// </remarks>
[ProcessNode(Name = "ImageLayer", Category = "Mapsui.Layers")]
public class ImageLayerNode : IDisposable
{
    readonly MemoryLayer _layer = new() { Name = "ImageLayer", Style = new RasterStyle() };
    string _fileKey = "";
    byte[]? _bytes;
    string _picture = "";
    MRect? _extent;
    string _status = "";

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
    /// <param name="status">The picture and where it lies, or why nothing is drawn.</param>
    /// <param name="path">A PNG or JPG file.</param>
    /// <param name="bounds">A geometry whose bounding box the picture covers, in longitude and latitude.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as Pick and LayerInfo report it.</param>
    /// <param name="enabled">Hides the layer while off, without rebuilding it.</param>
    /// <returns>The layer, for a Map's Layers.</returns>
    public ILayer Update(
        out string status,
        VLPath? path = null,
        Geometry? bounds = null,
        float opacity = 1f,
        string name = "ImageLayer",
        bool enabled = true)
    {
        // On a map with another SRID (MapCrs, one frame late) Bounds is read in that SRID.
        var mapSrid = MapCrs.Of(_layer);
        var problem = ReadFile(path);
        var extent = problem is null ? ExtentOf(bounds, mapSrid, out problem) : null;

        if (problem is not null)
        {
            if (_layer.Features is not null && _extent is not null) Place(null);
            _extent = null;
            _status = problem;
        }
        else if (_extent is null || !Same(_extent, extent!) || _placedKey != _fileKey)
        {
            _extent = extent;
            Place(new RasterFeature(new MRaster(_bytes!, extent!)));
            _status = $"{_picture}, over {Describe(bounds!, extent!)}";
        }
        MapCrs.MarkBuilt(_layer, mapSrid);

        _layer.Opacity = Math.Clamp(opacity, 0f, 1f);
        _layer.Enabled = enabled;
        if (_layer.Name != name) _layer.Name = name;

        status = _status;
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
            return problem!.Replace("no image:", "nothing drawn:");
        }
        if (key == _fileKey && _bytes is not null) return null;

        try
        {
            FilesRead++;
            var bytes = File.ReadAllBytes(file);
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data);
            if (codec is null) throw new InvalidDataException("not a picture Skia can read (PNG, JPG, WebP, GIF, BMP)");
            _bytes = bytes;
            _picture = $"{Path.GetFileName(file)}, {codec.Info.Width} x {codec.Info.Height} px";
            _fileKey = key;
            return null;
        }
        catch (Exception e)
        {
            _fileKey = "";
            _bytes = null;
            return $"nothing drawn: cannot read {Path.GetFileName(file)}: {e.Message}";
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
            problem = "nothing drawn: connect a geometry to Bounds - the picture covers its bounding box";
            return null;
        }
        if (!GeometryLayerNode.CanDraw(bounds, mapSrid))
        {
            problem = MapCrs.IsWebMercator(mapSrid)
                ? $"nothing drawn: Bounds has SRID {bounds.SRID} - give it in longitude/latitude (4326) or Web Mercator (3857)"
                : $"nothing drawn: Bounds has SRID {bounds.SRID} - the map draws in {MapCrs.Code(mapSrid)}: Reproject it to {mapSrid}";
            return null;
        }

        // The envelope's four numbers, projected - not a projected copy of the geometry, which would
        // allocate every frame for a Bounds rebuilt upstream every frame.
        var e = bounds.EnvelopeInternal;
        if (e.Width == 0 || e.Height == 0)
        {
            problem = "nothing drawn: Bounds has no area - a point or a straight line covers nothing";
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

    static string Describe(Geometry bounds, MRect extent)
    {
        var e = bounds.EnvelopeInternal;
        var metres = !GeometryLayerNode.IsLonLat(bounds.SRID);
        var unit = metres ? " m" : "°";
        string F(double v) => v.ToString(metres ? "0" : "0.####", CultureInfo.InvariantCulture);
        return $"x {F(e.MinX)}..{F(e.MaxX)}{unit}, y {F(e.MinY)}..{F(e.MaxY)}{unit}";
    }

    /// <summary>Releases the decoded picture.</summary>
    public void Dispose()
    {
        Place(null);
        _layer.Dispose();
    }
}
