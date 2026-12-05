using System.Collections.Generic;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;
using Color4 = Stride.Core.Mathematics.Color4;
using Vector2 = Stride.Core.Mathematics.Vector2;

using IStyle = global::Mapsui.Styles.IStyle;
using MapsuiColor = global::Mapsui.Styles.Color;
using MapsuiLabelStyle = global::Mapsui.Styles.LabelStyle;
using Brush = global::Mapsui.Styles.Brush;
using Pen = global::Mapsui.Styles.Pen;
using Font = global::Mapsui.Styles.Font;
using Offset = global::Mapsui.Styles.Offset;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using ILayer = global::Mapsui.Layers.ILayer;
using IFeature = global::Mapsui.IFeature;
using PointFeature = global::Mapsui.Layers.PointFeature;
using Viewport = global::Mapsui.Viewport;

namespace VL.Mapsui.Tests;

// docs/PLAN-NODES.md 2.4. What Mapsui 4.1.9 draws for a label's halo, background and offset,
// measured before any pin. One point at pixel 200,200 labelled "HHHH".

/// <summary>
/// Facts about Mapsui's LabelStyle, rendered.
/// </summary>
public class LabelRenderingFacts
{
    readonly ITestOutputHelper _out;
    public LabelRenderingFacts(ITestOutputHelper output) => _out = output;

    internal static SKBitmap Render(IStyle style)
    {
        var f = new PointFeature(0, 0);
        f["name"] = "HHHH";
        using var surface = SKSurface.Create(new SKImageInfo(400, 400));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(
            surface.Canvas, new Viewport(0, 0, 1, 0, 400, 400),
            new List<ILayer> { new MemoryLayer { Features = new[] { (IFeature)f }, Style = style } },
            new List<global::Mapsui.Widgets.IWidget>(), MapsuiColor.White);
        using var image = surface.Snapshot();
        return SKBitmap.FromImage(image);
    }

    internal static int Count(SKBitmap b, System.Func<SKColor, bool> p)
    {
        int n = 0;
        for (int y = 0; y < 400; y++) for (int x = 0; x < 400; x++) if (p(b.GetPixel(x, y))) n++;
        return n;
    }

    // centre of the black text ink
    internal static (double x, double y) InkCentre(SKBitmap b)
    {
        double sx = 0, sy = 0; int n = 0;
        for (int y = 0; y < 400; y++) for (int x = 0; x < 400; x++)
        {
            var c = b.GetPixel(x, y);
            if (c.Red < 60 && c.Green < 60 && c.Blue < 60) { sx += x; sy += y; n++; }
        }
        return n == 0 ? (double.NaN, double.NaN) : (sx / n, sy / n);
    }

    internal static bool IsRed(SKColor c) => c.Red > 180 && c.Green < 90 && c.Blue < 90;
    internal static bool IsBlue(SKColor c) => c.Blue > 180 && c.Red < 90 && c.Green < 90;

    static MapsuiLabelStyle Label() => new()
    {
        LabelColumn = "name",
        ForeColor = MapsuiColor.Black,
        Font = new Font { Size = 20 },
        BackColor = null,
        Halo = null,
    };

    [Fact]
    public void A_halo_pen_draws_around_the_text_in_its_colour_and_grows_with_its_width()
    {
        var none = Count(Render(Label()), IsRed);
        var l2 = Label(); l2.Halo = new Pen(MapsuiColor.Red, 2);
        var l6 = Label(); l6.Halo = new Pen(MapsuiColor.Red, 6);
        int thin = Count(Render(l2), IsRed), thick = Count(Render(l6), IsRed);
        _out.WriteLine($"red pixels: no halo {none}, width 2 {thin}, width 6 {thick}");
        Assert.Equal(0, none);
        Assert.True(thin > 50);
        Assert.True(thick > thin * 2);
    }

    [Fact]
    public void A_back_color_fills_a_box_behind_the_text()
    {
        var l = Label(); l.BackColor = new Brush(MapsuiColor.Blue);
        int blue = Count(Render(l), IsBlue);
        _out.WriteLine($"blue pixels with BackColor {blue}");
        Assert.True(blue > 500);
    }

    [Fact]
    public void An_absolute_offset_moves_the_label_in_pixels_y_down()
    {
        var at = InkCentre(Render(Label()));
        var l = Label(); l.Offset = new Offset(30, 40, false);
        var moved = InkCentre(Render(l));
        _out.WriteLine($"centre {at} -> offset (30, 40): {moved}");
        Assert.InRange(moved.x - at.x, 28, 32);
        Assert.InRange(moved.y - at.y, 38, 42);   // positive y is DOWN the screen
    }

    // ---------- through LabelStyle ----------

    static readonly Color4 Black = new(0f, 0f, 0f, 1f);
    static readonly Color4 RedC = new(1f, 0f, 0f, 1f);
    static readonly Color4 BlueC = new(0f, 0f, 1f, 1f);

    [Fact]
    public void LabelStyle_defaults_keep_the_white_halo_and_no_box()
    {
        var l = (MapsuiLabelStyle)new LabelStyleNode().Update(null, "name", Black, 20f)!;
        Assert.NotNull(l.Halo);
        Assert.Equal(2, l.Halo!.Width);
        Assert.Equal(255, l.Halo.Color!.R);
        Assert.Null(l.BackColor);
    }

    [Fact]
    public void LabelStyle_draws_its_halo_background_and_offset()
    {
        int halo = Count(Render(new LabelStyleNode().Update(null, "name", Black, 20f, haloColor: RedC, haloWidth: 6f)!), IsRed);
        int noHalo = Count(Render(new LabelStyleNode().Update(null, "name", Black, 20f, haloColor: RedC, haloWidth: 0f)!), IsRed);
        // the default white halo is drawn over the box, around each letter: 230 blue with it, 948 without
        int box = Count(Render(new LabelStyleNode().Update(null, "name", Black, 20f, haloWidth: 0f, backgroundColor: BlueC)!), IsBlue);
        int boxUnderHalo = Count(Render(new LabelStyleNode().Update(null, "name", Black, 20f, backgroundColor: BlueC)!), IsBlue);
        var at = InkCentre(Render(new LabelStyleNode().Update(null, "name", Black, 20f)!));
        var moved = InkCentre(Render(new LabelStyleNode().Update(null, "name", Black, 20f, offset: new Vector2(30, 40))!));
        _out.WriteLine($"halo 6: {halo} red, halo 0: {noHalo}, box: {box} blue ({boxUnderHalo} under the halo), offset: {at} -> {moved}");
        Assert.True(halo > 500);
        Assert.Equal(0, noHalo);
        Assert.True(box > 500);
        Assert.InRange(boxUnderHalo, 100, box - 1);
        Assert.InRange(moved.x - at.x, 28, 32);
        Assert.InRange(moved.y - at.y, 38, 42);
    }

    [Fact]
    public void Offset_adds_to_the_clearance_above_a_marker()
    {
        var marker = new SymbolStyleNode().Update();
        var above = (MapsuiLabelStyle)FindLabel(new LabelStyleNode().Update(marker, "name", Black, 20f)!)!;
        var shifted = (MapsuiLabelStyle)FindLabel(new LabelStyleNode().Update(marker, "name", Black, 20f, offset: new Vector2(5, -10))!)!;
        Assert.True(above.Offset.Y < 0);
        Assert.Equal(above.Offset.Y - 10, shifted.Offset.Y, 3);
        Assert.Equal(5, shifted.Offset.X, 3);
    }

    static IStyle? FindLabel(IStyle s) => s switch
    {
        MapsuiLabelStyle l => l,
        global::Mapsui.Styles.StyleCollection c => System.Linq.Enumerable.FirstOrDefault(c.Styles, x => x is MapsuiLabelStyle),
        _ => null,
    };

    [Fact]
    public void A_hundred_frames_of_equal_inputs_build_one_label_style()
    {
        var node = new LabelStyleNode();
        for (int i = 0; i < 100; i++)
            node.Update(null, "name", Black, 20f, RedC, 3f, BlueC, new Vector2(1, 2));
        Assert.Equal(1, node.StylesBuilt);
        node.Update(null, "name", Black, 20f, RedC, 3f, BlueC, new Vector2(1, 3));
        Assert.Equal(2, node.StylesBuilt);
    }
}
