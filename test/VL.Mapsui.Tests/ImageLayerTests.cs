using System;
using System.IO;
using System.Linq;
using NetTopologySuite.Geometries;
using SkiaSharp;
using Xunit;

using VLPath = VL.Lib.IO.Path;
using RasterFeature = global::Mapsui.Layers.RasterFeature;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;

namespace VL.Mapsui.Tests;

/// <summary>
/// ImageLayer: a picture over a geometry's bounding box. Frame loops, as every node test here.
/// </summary>
public class ImageLayerTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "vl-mapsui-image-" + Guid.NewGuid().ToString("N"));
    readonly string _png;

    public ImageLayerTests()
    {
        Directory.CreateDirectory(_dir);
        _png = Path.Combine(_dir, "red-over-blue.png");
        File.WriteAllBytes(_png, RasterRenderingFacts.RedOverBlue());
    }

    static readonly GeometryFactory LonLat = new(new PrecisionModel(), 4326);

    static Polygon Box(double w, double s, double e, double n, GeometryFactory? f = null)
        => (f ?? LonLat).CreatePolygon(new[]
        {
            new Coordinate(w, s), new Coordinate(e, s), new Coordinate(e, n), new Coordinate(w, n), new Coordinate(w, s),
        });

    VLPath Png => new(_png);

    static RasterFeature? Raster(global::Mapsui.Layers.ILayer layer)
        => ((MemoryLayer)layer).Features.OfType<RasterFeature>().SingleOrDefault();

    [Fact]
    public void The_picture_lies_over_the_bounding_box_in_web_mercator()
    {
        using var node = new ImageLayerNode();
        var layer = node.Update(out var status, Png, Box(0, 0, 10, 10));

        var r = Raster(layer)!.Raster!;
        var (maxX, maxY) = global::Mapsui.Projections.SphericalMercator.FromLonLat(10, 10);
        Assert.Equal(0, r.MinX, 3);
        Assert.Equal(0, r.MinY, 3);
        Assert.Equal(maxX, r.MaxX, 3);
        Assert.Equal(maxY, r.MaxY, 3);
        Assert.StartsWith("red-over-blue.png, 4 x 4 px, over x 0..10°, y 0..10°", status);
    }

    [Fact]
    public void It_draws_where_it_is_put()
    {
        // Through the renderer: the extent of RasterRenderingFacts, given as Web Mercator metres.
        using var node = new ImageLayerNode();
        var layer = node.Update(out _, Png, Box(-5000, -5000, 5000, 0, new GeometryFactory(new PrecisionModel(), 3857)));

        using var bmp = RasterRenderingFacts.Render(layer);
        Assert.True(bmp.GetPixel(50, 55).Red > 200);
        Assert.True(bmp.GetPixel(50, 70).Blue > 200);
        Assert.Equal(SKColors.White, bmp.GetPixel(50, 40));
    }

    [Fact]
    public void A_hundred_frames_read_the_file_once_and_place_it_once()
    {
        using var node = new ImageLayerNode();
        // A new but equal Bounds every frame, as a static node upstream hands out.
        for (int frame = 0; frame < 100; frame++)
            node.Update(out _, Png, Box(0, 0, 10, 10));

        Assert.Equal(1, node.FilesRead);
        Assert.Equal(1, node.RastersBuilt);
    }

    [Fact]
    public void Moving_the_picture_keeps_one_decoded_bitmap_not_thirty_two()
    {
        // Mapsui's RasterStyle keeps up to 32 decoded bitmaps; a large picture moved 100 times would
        // keep 32 copies. The node empties the cache on every new placement.
        // Metres inside the rendered viewport (centre 0,0, 20 km across): a box outside it is never
        // drawn, never decoded, and the test would pass on the old code - its first version did.
        var metres = new GeometryFactory(new PrecisionModel(), 3857);
        using var node = new ImageLayerNode();
        for (int i = 0; i < 100; i++)
        {
            var layer = node.Update(out _, Png, Box(-5000 + 10 * i, -5000, 5000 + 10 * i, 0, metres));
            using var drawn = RasterRenderingFacts.Render(layer);
        }

        Assert.Equal(100, node.RastersBuilt);
        Assert.Equal(1, node.FilesRead);
        Assert.True(node.Style.TileCache.Count <= 1, $"{node.Style.TileCache.Count} bitmaps kept");
    }

    [Fact]
    public void A_changed_file_is_read_again()
    {
        using var node = new ImageLayerNode();
        node.Update(out _, Png, Box(0, 0, 10, 10));
        File.SetLastWriteTimeUtc(_png, DateTime.UtcNow.AddMinutes(1));
        node.Update(out _, Png, Box(0, 0, 10, 10));

        Assert.Equal(2, node.FilesRead);
        Assert.Equal(2, node.RastersBuilt);
    }

    [Fact]
    public void Enabled_off_hides_without_rebuilding()
    {
        using var node = new ImageLayerNode();
        node.Update(out _, Png, Box(0, 0, 10, 10));
        var layer = node.Update(out _, Png, Box(0, 0, 10, 10), enabled: false);

        Assert.False(layer.Enabled);
        Assert.Equal(1, node.RastersBuilt);
    }

    [Fact]
    public void Nothing_connected_draws_nothing_and_says_why()
    {
        using var node = new ImageLayerNode();
        var layer = node.Update(out var status);

        Assert.Null(Raster(layer));
        Assert.StartsWith("nothing drawn: connect a Path", status);
    }

    [Fact]
    public void Each_unusable_input_says_why_and_takes_the_picture_away()
    {
        using var node = new ImageLayerNode();
        node.Update(out _, Png, Box(0, 0, 10, 10));

        var layer = node.Update(out var noBounds, Png, null);
        Assert.Null(Raster(layer));
        Assert.StartsWith("nothing drawn: connect a geometry to Bounds", noBounds);

        node.Update(out var flat, Png, LonLat.CreateLineString(new[] { new Coordinate(0, 0), new Coordinate(10, 0) }));
        Assert.StartsWith("nothing drawn: Bounds has no area", flat);

        node.Update(out var srid, Png, Box(0, 0, 10, 10, new GeometryFactory(new PrecisionModel(), 25832)));
        Assert.Contains("SRID 25832", srid);

        var notPng = Path.Combine(_dir, "x.png");
        File.WriteAllText(notPng, "not a picture");
        node.Update(out var bad, new VLPath(notPng), Box(0, 0, 10, 10));
        Assert.StartsWith("nothing drawn: cannot read x.png", bad);

        // the file's name first: vvvv's Status box showed only "nothing drawn: C:" for a full path
        node.Update(out var missing, new VLPath(Path.Combine(_dir, "missing.png")), Box(0, 0, 10, 10));
        Assert.StartsWith("nothing drawn: missing.png does not exist in ", missing);

        // and back: the picture returns
        layer = node.Update(out _, Png, Box(0, 0, 10, 10));
        Assert.NotNull(Raster(layer));
    }

    [Fact]
    public void The_layer_has_an_extent_to_frame()
    {
        // ZoomToLayer reads the layer's extent; a raster feature gives it one.
        using var node = new ImageLayerNode();
        var layer = node.Update(out _, Png, Box(0, 0, 10, 10));

        Assert.NotNull(layer.Extent);
        Assert.True(layer.Extent!.Width > 1_000_000);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }
}
