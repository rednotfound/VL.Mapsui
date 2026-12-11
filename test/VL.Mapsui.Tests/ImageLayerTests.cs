using System;
using System.IO;
using System.Linq;
using NetTopologySuite.Geometries;
using SkiaSharp;
using Xunit;

using RasterFeature = global::Mapsui.Layers.RasterFeature;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;

namespace VL.Mapsui.Tests;

/// <summary>
/// ImageLayer: a picture over a geometry's bounding box. Frame loops, as every node test here.
/// </summary>
public class ImageLayerTests : IDisposable
{
    // as ImageReader hands it out: one SKImage, the same reference every frame
    readonly SKImage _picture = SKImage.FromEncodedData(RasterRenderingFacts.RedOverBlue());

    static readonly GeometryFactory LonLat = new(new PrecisionModel(), 4326);

    static Polygon Box(double w, double s, double e, double n, GeometryFactory? f = null)
        => (f ?? LonLat).CreatePolygon(new[]
        {
            new Coordinate(w, s), new Coordinate(e, s), new Coordinate(e, n), new Coordinate(w, n), new Coordinate(w, s),
        });

    SKImage Png => _picture;

    static RasterFeature? Raster(global::Mapsui.Layers.ILayer layer)
        => ((MemoryLayer)layer).Features.OfType<RasterFeature>().SingleOrDefault();

    [Fact]
    public void The_picture_lies_over_the_bounding_box_in_web_mercator()
    {
        using var node = new ImageLayerNode();
        var layer = node.Update(out _, out var status, Png, Box(0, 0, 10, 10));

        var r = Raster(layer)!.Raster!;
        var (maxX, maxY) = global::Mapsui.Projections.SphericalMercator.FromLonLat(10, 10);
        Assert.Equal(0, r.MinX, 3);
        Assert.Equal(0, r.MinY, 3);
        Assert.Equal(maxX, r.MaxX, 3);
        Assert.Equal(maxY, r.MaxY, 3);
        Assert.Equal("", status);
    }

    [Fact]
    public void It_draws_where_it_is_put()
    {
        // Through the renderer: the extent of RasterRenderingFacts, given as Web Mercator metres.
        using var node = new ImageLayerNode();
        var layer = node.Update(out _, out _, Png, Box(-5000, -5000, 5000, 0, new GeometryFactory(new PrecisionModel(), 3857)));

        using var bmp = RasterRenderingFacts.Render(layer);
        Assert.True(bmp.GetPixel(50, 55).Red > 200);
        Assert.True(bmp.GetPixel(50, 70).Blue > 200);
        Assert.Equal(SKColors.White, bmp.GetPixel(50, 40));
    }

    [Fact]
    public void A_hundred_frames_encode_the_image_once_and_place_it_once()
    {
        using var node = new ImageLayerNode();
        // A new but equal Bounds every frame, as a static node upstream hands out.
        for (int frame = 0; frame < 100; frame++)
            node.Update(out _, out _, Png, Box(0, 0, 10, 10));

        Assert.Equal(1, node.ImagesEncoded);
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
            var layer = node.Update(out _, out _, Png, Box(-5000 + 10 * i, -5000, 5000 + 10 * i, 0, metres));
            using var drawn = RasterRenderingFacts.Render(layer);
        }

        Assert.Equal(100, node.RastersBuilt);
        Assert.Equal(1, node.ImagesEncoded);
        Assert.True(node.Style.TileCache.Count <= 1, $"{node.Style.TileCache.Count} bitmaps kept");
    }

    [Fact]
    public void A_new_image_is_placed_again()
    {
        // ImageReader hands out a new SKImage when the file changes
        using var node = new ImageLayerNode();
        using var other = SKImage.FromEncodedData(RasterRenderingFacts.RedOverBlue());
        node.Update(out _, out _, Png, Box(0, 0, 10, 10));
        node.Update(out _, out _, other, Box(0, 0, 10, 10));

        Assert.Equal(2, node.ImagesEncoded);
        Assert.Equal(2, node.RastersBuilt);
    }

    [Fact]
    public void Enabled_off_hides_without_rebuilding()
    {
        using var node = new ImageLayerNode();
        node.Update(out _, out _, Png, Box(0, 0, 10, 10));
        var layer = node.Update(out _, out _, Png, Box(0, 0, 10, 10), enabled: false);

        Assert.False(layer.Enabled);
        Assert.Equal(1, node.RastersBuilt);
    }

    [Fact]
    public void Nothing_connected_draws_nothing_and_is_no_failure()
    {
        using var node = new ImageLayerNode();
        var layer = node.Update(out var success, out var status);

        Assert.Null(Raster(layer));
        Assert.True(success);
        Assert.Equal("", status);
    }

    [Fact]
    public void Each_unusable_input_says_why_and_takes_the_picture_away()
    {
        using var node = new ImageLayerNode();
        node.Update(out _, out _, Png, Box(0, 0, 10, 10));

        // Bounds unconnected is nothing connected: no picture, and no failure either.
        var layer = node.Update(out var noBoundsOk, out var noBounds, Png, null);
        Assert.Null(Raster(layer));
        Assert.True(noBoundsOk);
        Assert.Equal("", noBounds);

        node.Update(out _, out var flat, Png, LonLat.CreateLineString(new[] { new Coordinate(0, 0), new Coordinate(10, 0) }));
        Assert.Equal("not drawn: Bounds has no area", flat);

        node.Update(out _, out var srid, Png, Box(0, 0, 10, 10, new GeometryFactory(new PrecisionModel(), 25832)));
        Assert.Equal("not drawn: Bounds is in EPSG:25832", srid);

        // Image unconnected - ImageReader without a file gives none - is nothing connected too
        layer = node.Update(out var noImageOk, out var noImage, null, Box(0, 0, 10, 10));
        Assert.Null(Raster(layer));
        Assert.True(noImageOk);
        Assert.Equal("", noImage);

        // and back: the picture returns
        layer = node.Update(out _, out _, Png, Box(0, 0, 10, 10));
        Assert.NotNull(Raster(layer));
    }

    [Fact]
    public void The_layer_has_an_extent_to_frame()
    {
        // ZoomToLayer reads the layer's extent; a raster feature gives it one.
        using var node = new ImageLayerNode();
        var layer = node.Update(out _, out _, Png, Box(0, 0, 10, 10));

        Assert.NotNull(layer.Extent);
        Assert.True(layer.Extent!.Width > 1_000_000);
    }

    public void Dispose() => _picture.Dispose();
}
