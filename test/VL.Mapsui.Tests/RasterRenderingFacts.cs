using System.Collections.Generic;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;

using ILayer = global::Mapsui.Layers.ILayer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using RasterFeature = global::Mapsui.Layers.RasterFeature;
using MRaster = global::Mapsui.MRaster;
using MRect = global::Mapsui.MRect;
using RasterStyle = global::Mapsui.Styles.RasterStyle;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using Viewport = global::Mapsui.Viewport;

namespace VL.Mapsui.Tests;

// Rendered before wrapping (docs/PLAN-NODES.md 2.8): a picture as a RasterFeature with a RasterStyle,
// stretched over an extent in map units. What has to be right is where it lands and which way up.

/// <summary>
/// Mapsui draws a raster feature over its extent, north up.
/// </summary>
public class RasterRenderingFacts
{
    readonly ITestOutputHelper _out;
    public RasterRenderingFacts(ITestOutputHelper output) => _out = output;

    /// <summary>A 4 x 4 PNG, red in its top half and blue in its bottom half.</summary>
    internal static byte[] RedOverBlue()
    {
        using var bmp = new SKBitmap(4, 4);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                bmp.SetPixel(x, y, y < 2 ? SKColors.Red : SKColors.Blue);
        using var image = SKImage.FromBitmap(bmp);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>Renders the layer at centre 0,0, 200 m per pixel, 100 x 100 px, over white.</summary>
    internal static SKBitmap Render(ILayer layer)
    {
        using var surface = SKSurface.Create(new SKImageInfo(100, 100));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(
            surface.Canvas, new Viewport(0, 0, 200, 0, 100, 100),
            new List<ILayer> { layer }, new List<global::Mapsui.Widgets.IWidget>(),
            global::Mapsui.Styles.Color.White);
        using var image = surface.Snapshot();
        return SKBitmap.FromImage(image);
    }

    [Fact]
    public void A_raster_fills_its_extent_north_up_and_nothing_else()
    {
        // Extent x -5000..5000, y -5000..0: pixels x 25..75, y 50..75 (pixel y grows southwards).
        var layer = new MemoryLayer
        {
            Features = new[] { new RasterFeature(new MRaster(RedOverBlue(), new MRect(-5000, -5000, 5000, 0))) },
            Style = new RasterStyle(),
        };

        using var bmp = Render(layer);
        SKColor north = bmp.GetPixel(50, 55), south = bmp.GetPixel(50, 70), above = bmp.GetPixel(50, 40), beside = bmp.GetPixel(10, 60);
        _out.WriteLine($"north {north}, south {south}, above {above}, beside {beside}");

        Assert.True(north.Red > 200 && north.Blue < 60, $"the top of the extent should be red, was {north}");
        Assert.True(south.Blue > 200 && south.Red < 60, $"the bottom of the extent should be blue, was {south}");
        Assert.Equal(SKColors.White, above);
        Assert.Equal(SKColors.White, beside);
    }
}
