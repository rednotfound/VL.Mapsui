using System.Collections.Generic;
using SkiaSharp;
using Stride.Core.Mathematics;
using Xunit;
using Xunit.Abstractions;

using IStyle = global::Mapsui.Styles.IStyle;
using MapsuiColor = global::Mapsui.Styles.Color;
using ColorBlend = global::Mapsui.Styles.Thematics.ColorBlend;
using GradientTheme = global::Mapsui.Styles.Thematics.GradientTheme;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using ILayer = global::Mapsui.Layers.ILayer;
using IFeature = global::Mapsui.IFeature;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using Viewport = global::Mapsui.Viewport;
using WKTReader = NetTopologySuite.IO.WKTReader;

namespace VL.Mapsui.Tests;

// docs/PLAN-NODES.md 2.1: a choropleth through more than two colours. Mapsui's GradientTheme has a
// FillColorBlend (ColorBlend: colours at positions 0..1) that overrides the fill it would otherwise
// interpolate between the two styles. Rendered first, as every Mapsui property here is.

/// <summary>
/// StyleByValue's Colors: the fill follows a ramp of colours from Min to Max.
/// </summary>
public class ColorRampTests
{
    readonly ITestOutputHelper _out;
    public ColorRampTests(ITestOutputHelper output) => _out = output;

    static IStyle Grey() => new VectorStyleNode().Update(fillColor: new Color4(0.5f, 0.5f, 0.5f, 1f), lineColor: new Color4(0.5f, 0.5f, 0.5f, 1f), lineWidth: 1f);
    static IStyle Grey2() => new VectorStyleNode().Update(fillColor: new Color4(0.4f, 0.4f, 0.4f, 1f), lineColor: new Color4(0.4f, 0.4f, 0.4f, 1f), lineWidth: 1f);

    internal static SKColor CentrePixel(IStyle style, double pop)
    {
        var f = new GeometryFeature { Geometry = new WKTReader().Read("POLYGON ((-60 -60, 60 -60, 60 60, -60 60, -60 -60))") };
        f["pop"] = pop;
        using var surface = SKSurface.Create(new SKImageInfo(400, 400));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(
            surface.Canvas, new Viewport(0, 0, 1, 0, 400, 400),
            new List<ILayer> { new MemoryLayer { Features = new[] { (IFeature)f }, Style = style } },
            new List<global::Mapsui.Widgets.IWidget>(), MapsuiColor.White);
        using var image = surface.Snapshot();
        using var bmp = SKBitmap.FromImage(image);
        return bmp.GetPixel(200, 200);
    }

    static void Near(SKColor expected, SKColor actual, int tolerance = 12)
    {
        Assert.True(System.Math.Abs(expected.Red - actual.Red) <= tolerance
                 && System.Math.Abs(expected.Green - actual.Green) <= tolerance
                 && System.Math.Abs(expected.Blue - actual.Blue) <= tolerance,
            $"expected about {expected}, drew {actual}");
    }

    [Fact]
    public void Mapsui_GradientTheme_fills_from_its_FillColorBlend()
    {
        var theme = new GradientTheme("pop", 0, 100, Grey(), Grey2())
        {
            FillColorBlend = new ColorBlend(
                new[] { MapsuiColor.Red, MapsuiColor.Green, MapsuiColor.Blue },
                new[] { 0.0, 0.5, 1.0 }),
        };

        var low = CentrePixel(theme, 0);
        var mid = CentrePixel(theme, 50);
        var high = CentrePixel(theme, 100);
        _out.WriteLine($"0: {low}  50: {mid}  100: {high}");

        Near(new SKColor(255, 0, 0), low);
        Near(new SKColor(0, 128, 0), mid);   // Mapsui's Green is 0,128,0
        Near(new SKColor(0, 0, 255), high);
    }

    static readonly Color4[] RGB = { new(1f, 0f, 0f, 1f), new(0f, 1f, 0f, 1f), new(0f, 0f, 1f, 1f) };

    [Fact]
    public void StyleByValue_draws_its_Colors_from_Min_to_Max()
    {
        var style = new StyleByValueNode().Update("pop", 0, 100, Grey(), Grey2(), RGB);

        var low = CentrePixel(style, 0);
        var mid = CentrePixel(style, 50);
        var quarter = CentrePixel(style, 25);
        var high = CentrePixel(style, 100);
        _out.WriteLine($"0: {low}  25: {quarter}  50: {mid}  100: {high}");

        Near(new SKColor(255, 0, 0), low);
        Near(new SKColor(0, 255, 0), mid);
        Near(new SKColor(0, 0, 255), high);
        Assert.True(quarter.Red > 60 && quarter.Green > 60 && quarter.Blue < 12, $"25 should be between red and green, drew {quarter}");
    }

    [Fact]
    public void Fewer_than_two_colors_blend_the_two_styles_as_before()
    {
        var red = new VectorStyleNode().Update(fillColor: new Color4(1f, 0f, 0f, 1f), lineColor: new Color4(1f, 0f, 0f, 1f), lineWidth: 1f);
        var blue = new VectorStyleNode().Update(fillColor: new Color4(0f, 0f, 1f, 1f), lineColor: new Color4(0f, 0f, 1f, 1f), lineWidth: 1f);
        var style = new StyleByValueNode().Update("pop", 0, 100, red, blue, new[] { new Color4(0f, 1f, 0f, 1f) });

        Near(new SKColor(255, 0, 0), CentrePixel(style, 0));
        Near(new SKColor(0, 0, 255), CentrePixel(style, 100));
    }

    [Fact]
    public void A_hundred_frames_of_equal_colors_build_one_theme()
    {
        var node = new StyleByValueNode();
        var a = Grey(); var b = Grey2();
        IStyle? first = null;
        for (int i = 0; i < 100; i++)
        {
            var colors = new List<Color4>(RGB);   // a fresh spread every frame, same content
            var s = node.Update("pop", 0, 100, a, b, colors);
            first ??= s;
            Assert.Same(first, s);
        }
        Assert.Equal(1, node.StylesBuilt);

        node.Update("pop", 0, 100, a, b, new[] { RGB[0], RGB[2] });
        Assert.Equal(2, node.StylesBuilt);
    }
}
