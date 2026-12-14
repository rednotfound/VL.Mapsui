using System;
using SkiaSharp;
using VL.Core.Import;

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
// bitmaps it has drawn, at least 32 of them (Math.Max(used * 3, 32)), keyed by raster (Mapsui's
// RasterStyle.RemovedUnusedBitmapsFromCache). Every rebuild makes a new raster, so a node that kept one
// style would keep 32 or more decoded copies
// of a large picture alive; each rebuild therefore empties the style's cache and disposes what it held.
// Only a new file or new Bounds rebuild; moving Bounds every frame decodes the picture every frame.
//
// THE PICTURE COMES IN AS AN SKImage (2026-12-12, the maintainer): in vvvv a Path belongs on a reader
// node, and Skia's ImageReader is that node. Mapsui's MRaster wants encoded bytes, so a new image (a new
// reference; ImageReader hands one out when the file changes) is encoded to PNG once, here. An image
// changed every frame is encoded every frame.
//
// Enabled is ON by default, as on Geometry: the node fetches nothing.

/// <summary>
/// Shows a picture stretched over a place on the map.
/// </summary>
/// <remarks>
/// The picture covers the bounding box of Bounds, read in longitude and latitude.
/// Read the file with ImageReader; Error Message says why nothing is drawn.
/// </remarks>
[ProcessNode(Name = "ImageLayer", Category = "Mapsui.Layers")]
public class ImageLayerNode : IDisposable
{
    readonly MemoryLayer _layer = new() { Name = "ImageLayer", Style = new RasterStyle() };
    SKImage? _image;
    byte[]? _bytes;
    int _imageVersion;
    MRect? _extent;

    // Not shown: it stands for "Image or Bounds not connected", which draws nothing and is no failure.
    static readonly string NothingConnected = new('-', 1);

    /// <summary>How many times the picture was placed. It should settle at 1.</summary>
    internal int RastersBuilt { get; private set; }

    /// <summary>How many times a picture was encoded for Mapsui.</summary>
    internal int ImagesEncoded { get; private set; }

    internal RasterStyle Style => (RasterStyle)_layer.Style!;

    /// <summary>
    /// Configures the image layer.
    /// </summary>
    /// <remarks>
    /// A new image or new Bounds places the picture again; build Bounds once rather than every frame.
    /// </remarks>
    /// <param name="success">False while a connected picture cannot be drawn.</param>
    /// <param name="errorMessage">Why the picture is not drawn; empty when it is. Bounds in SRID 4326 or 3857.</param>
    /// <param name="image">The picture, e.g. from ImageReader.</param>
    /// <param name="bounds">A geometry whose bounding box the picture covers, in longitude and latitude.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as Pick and LayerInfo report it.</param>
    /// <param name="enabled">Hides the layer while off, without rebuilding it.</param>
    /// <returns>The layer, for a Map's Layers.</returns>
    public ILayer Update(
        out bool success,
        out string errorMessage,
        SKImage? image = null,
        Geometry? bounds = null,
        float opacity = 1f,
        string name = "ImageLayer",
        bool enabled = true)
    {
        // On a map with another SRID (MapCrs, one frame late) Bounds is read in that SRID.
        var mapSrid = MapCrs.Of(_layer);
        var problem = Encode(image);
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
        else if (_extent is null || !Same(_extent, extent!) || _placedVersion != _imageVersion)
        {
            _extent = extent;
            Place(new RasterFeature(new MRaster(_bytes!, extent!)));
        }
        MapCrs.MarkBuilt(_layer, mapSrid);

        _layer.Opacity = Math.Clamp(opacity, 0f, 1f);
        _layer.Enabled = enabled;
        if (_layer.Name != name) _layer.Name = name;

        // A missing Image or Bounds is nothing connected, not a failure (the marker string is ours).
        Outcome.Set(ReferenceEquals(problem, NothingConnected) ? null : problem, out success, out errorMessage);
        return _layer;
    }

    int _placedVersion = -1;

    void Place(RasterFeature? feature)
    {
        // The style's cache holds the decoded picture of every raster it drew; the old raster is
        // never drawn again, so its bitmap is released now rather than kept among 32.
        foreach (var bitmap in Style.TileCache.Values)
            (bitmap as IDisposable)?.Dispose();
        Style.TileCache.Clear();

        _layer.Features = feature is null ? Array.Empty<global::Mapsui.IFeature>() : new global::Mapsui.IFeature[] { feature };
        _placedVersion = feature is null ? -1 : _imageVersion;
        if (feature is not null) RastersBuilt++;
    }

    /// <summary>Encodes a new image for Mapsui; null when there is a picture.</summary>
    string? Encode(SKImage? image)
    {
        if (image is null)
        {
            _image = null;
            _bytes = null;
            return NothingConnected;
        }
        if (ReferenceEquals(image, _image) && _bytes is not null) return null;

        _image = image;
        _imageVersion++;
        ImagesEncoded++;
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        _bytes = data?.ToArray();
        return _bytes is null ? "the image cannot be encoded" : null;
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
