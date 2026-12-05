using System.Collections.Generic;
using System.Text;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;

using IStyle = global::Mapsui.Styles.IStyle;
using MapsuiColor = global::Mapsui.Styles.Color;
using MapsuiSymbolStyle = global::Mapsui.Styles.SymbolStyle;
using BitmapRegistry = global::Mapsui.Styles.BitmapRegistry;
using Offset = global::Mapsui.Styles.Offset;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using ILayer = global::Mapsui.Layers.ILayer;
using IFeature = global::Mapsui.IFeature;
using PointFeature = global::Mapsui.Layers.PointFeature;
using Viewport = global::Mapsui.Viewport;

namespace VL.Mapsui.Tests;

// docs/PLAN-NODES.md 2.3. What Mapsui 4.1.9 draws for a SymbolStyle with a BitmapId, measured before
// the node. One point at world 0,0 = pixel 200,200 (resolution 1, 400 x 400).

/// <summary>
/// Facts about image symbols, rendered.
/// </summary>
public class ImageSymbolFacts
{
    readonly ITestOutputHelper _out;
    public ImageSymbolFacts(ITestOutputHelper output) => _out = output;

    // A 20 x 40 PNG: top half red, bottom half blue, so an offset shows which way is which.
    internal static byte[] Png()
    {
        using var bmp = new SKBitmap(20, 40);
        using (var c = new SKCanvas(bmp))
        {
            c.Clear(SKColors.Red);
            using var p = new SKPaint { Color = SKColors.Blue };
            c.DrawRect(0, 20, 20, 20, p);
        }
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    internal const string Svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"30\" height=\"30\"><rect width=\"30\" height=\"30\" fill=\"#00ff00\"/></svg>";

    internal static SKBitmap Render(IStyle style)
    {
        using var surface = SKSurface.Create(new SKImageInfo(400, 400));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(
            surface.Canvas, new Viewport(0, 0, 1, 0, 400, 400),
            new List<ILayer> { new MemoryLayer { Features = new[] { (IFeature)new PointFeature(0, 0) }, Style = style } },
            new List<global::Mapsui.Widgets.IWidget>(), MapsuiColor.White);
        using var image = surface.Snapshot();
        return SKBitmap.FromImage(image);
    }

    // first and last row (pixel y) holding a colour near c in column 200
    internal static (int top, int bottom) Rows(SKBitmap b, System.Func<SKColor, bool> c)
    {
        int top = -1, bottom = -1;
        for (int y = 0; y < 400; y++) if (c(b.GetPixel(200, y))) { if (top < 0) top = y; bottom = y; }
        return (top, bottom);
    }

    static bool Red(SKColor c) => c.Red > 200 && c.Green < 60 && c.Blue < 60;
    static bool Blue(SKColor c) => c.Blue > 200 && c.Red < 60 && c.Green < 60;
    static bool Green(SKColor c) => c.Green > 200 && c.Red < 60 && c.Blue < 60;

    [Fact]
    public void A_registered_png_is_drawn_centred_on_the_point()
    {
        var id = BitmapRegistry.Instance.Register(Png());
        var bmp = Render(new MapsuiSymbolStyle { BitmapId = id });
        var red = Rows(bmp, Red); var blue = Rows(bmp, Blue);
        _out.WriteLine($"red rows {red}, blue rows {blue}");
        Assert.InRange(red.top, 178, 182);
        Assert.InRange(blue.bottom, 217, 221);
        Assert.True(red.bottom < blue.top);   // the image is not flipped
    }

    // TRUE IN THIS TEST HOST ONLY. Inside vvvv 7.4 the same call throws MissingMethodException in
    // the renderer every frame: Mapsui's SvgHelper wants ExCSS 4.2, vvvv loads its own 4.0.5
    // (NOTES.md 2026-12-05). Kept as the record of what Mapsui itself does.
    [Fact]
    public void A_registered_svg_string_is_drawn()
    {
        var id = BitmapRegistry.Instance.Register(Svg);
        var bmp = Render(new MapsuiSymbolStyle { BitmapId = id });
        var g = Rows(bmp, Green);
        _out.WriteLine($"green rows {g}");
        Assert.InRange(g.top, 183, 187);
        Assert.InRange(g.bottom, 213, 216);
    }

    [Fact]
    public void A_relative_offset_of_half_up_puts_the_bottom_edge_on_the_point()
    {
        // for a map pin, whose tip is at the bottom of the image
        var id = BitmapRegistry.Instance.Register(Png());
        var bmp = Render(new MapsuiSymbolStyle { BitmapId = id, SymbolOffset = new Offset(0, 0.5, true) });
        var red = Rows(bmp, Red); var blue = Rows(bmp, Blue);
        _out.WriteLine($"offset (0, 0.5) relative: red {red}, blue {blue}");
        Assert.InRange(blue.bottom, 197, 201);
    }

    [Fact]
    public void Scale_and_rotation_apply()
    {
        var id = BitmapRegistry.Instance.Register(Png());
        var big = Rows(Render(new MapsuiSymbolStyle { BitmapId = id, SymbolScale = 2 }), Red);
        var turned = Render(new MapsuiSymbolStyle { BitmapId = id, SymbolRotation = 180 });
        _out.WriteLine($"scale 2 red {big}; rotated 180 red {Rows(turned, Red)}, blue {Rows(turned, Blue)}");
        Assert.InRange(big.top, 158, 162);
        Assert.True(Rows(turned, Blue).bottom < Rows(turned, Red).top);
    }
}
