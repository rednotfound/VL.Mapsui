using System.Collections.Generic;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;

using ILayer = global::Mapsui.Layers.ILayer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using IFeature = global::Mapsui.IFeature;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using Viewport = global::Mapsui.Viewport;
using WKTReader = NetTopologySuite.IO.WKTReader;

namespace VL.Mapsui.Tests;

// Rendered before wrapping, as every Mapsui property here is: three have turned out inert or other
// than their name (MAPSUI-SURFACE.md). This one is `BaseLayer.Opacity`, wrapped on 2026-12-05 as
// the Opacity pin of every layer node (docs/PLAN-NODES.md 1.1).

/// <summary>
/// Mapsui's Skia renderer honours a layer's Opacity.
/// </summary>
public class OpacityRenderingFacts
{
    readonly ITestOutputHelper _out;
    public OpacityRenderingFacts(ITestOutputHelper output) => _out = output;

    static MemoryLayer Square(double opacity) => new()
    {
        Features = new[]
        {
            (IFeature)new GeometryFeature
            {
                Geometry = new WKTReader().Read("POLYGON ((-5000 -5000, 5000 -5000, 5000 5000, -5000 5000, -5000 -5000))"),
            },
        },
        Style = new VectorStyleNode().Update(fillColor: new Stride.Core.Mathematics.Color4(0f, 0f, 0f, 1f)),
        Opacity = opacity,
    };

    /// <summary>The red channel of the centre pixel over white: 255 is nothing drawn, 0 is opaque black.</summary>
    internal static int CentreRed(ILayer layer)
    {
        using var surface = SKSurface.Create(new SKImageInfo(100, 100));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(
            surface.Canvas, new Viewport(0, 0, 200, 0, 100, 100),
            new List<ILayer> { layer }, new List<global::Mapsui.Widgets.IWidget>(),
            global::Mapsui.Styles.Color.White);
        using var image = surface.Snapshot();
        using var bmp = SKBitmap.FromImage(image);
        return bmp.GetPixel(50, 50).Red;
    }

    [Fact]
    public void A_layer_at_opacity_one_half_and_zero_draws_black_grey_and_nothing()
    {
        int full = CentreRed(Square(1)), half = CentreRed(Square(0.5)), none = CentreRed(Square(0));
        _out.WriteLine($"red at opacity 1: {full}, 0.5: {half}, 0: {none}");

        Assert.True(full < 10, $"opaque black should be near 0, was {full}");
        Assert.InRange(half, 110, 145);
        Assert.Equal(255, none);
    }
}
