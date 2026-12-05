using System.Collections.Generic;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;
using Color4 = Stride.Core.Mathematics.Color4;

using IStyle = global::Mapsui.Styles.IStyle;
using MapsuiColor = global::Mapsui.Styles.Color;
using MapsuiVectorStyle = global::Mapsui.Styles.VectorStyle;
using Pen = global::Mapsui.Styles.Pen;
using PenStyle = global::Mapsui.Styles.PenStyle;
using PenStrokeCap = global::Mapsui.Styles.PenStrokeCap;
using StrokeJoin = global::Mapsui.Styles.StrokeJoin;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using ILayer = global::Mapsui.Layers.ILayer;
using IFeature = global::Mapsui.IFeature;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using Viewport = global::Mapsui.Viewport;
using WKTReader = NetTopologySuite.IO.WKTReader;

namespace VL.Mapsui.Tests;

// docs/PLAN-NODES.md 2.2. What Mapsui 4.1.9's Skia renderer does with a Pen's dash, cap and join,
// measured before any pin was written (three Mapsui properties have turned out inert here).
// Viewport: resolution 1 centred on 0,0 in a 400 x 400 image, so world x = pixel x - 200 and
// world y = 200 - pixel y.

/// <summary>
/// Facts about Mapsui's Pen, rendered.
/// </summary>
public class PenRenderingFacts
{
    readonly ITestOutputHelper _out;
    public PenRenderingFacts(ITestOutputHelper output) => _out = output;

    internal static SKBitmap Render(string wkt, IStyle style)
    {
        var f = new GeometryFeature { Geometry = new WKTReader().Read(wkt) };
        using var surface = SKSurface.Create(new SKImageInfo(400, 400));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(
            surface.Canvas, new Viewport(0, 0, 1, 0, 400, 400),
            new List<ILayer> { new MemoryLayer { Features = new[] { (IFeature)f }, Style = style } },
            new List<global::Mapsui.Widgets.IWidget>(), MapsuiColor.White);
        using var image = surface.Snapshot();
        return SKBitmap.FromImage(image);
    }

    internal static bool Ink(SKBitmap b, int x, int y) => b.GetPixel(x, y).Red < 128;

    static IStyle LineStyle(Pen pen) => new MapsuiVectorStyle { Line = pen, Outline = pen, Fill = null };

    // How many pixels along the line's centre row are inked, from x0 to x1.
    internal static int InkAlong(SKBitmap b, int y, int x0, int x1)
    {
        int n = 0;
        for (int x = x0; x < x1; x++) if (Ink(b, x, y)) n++;
        return n;
    }

    [Fact]
    public void A_user_defined_dash_array_leaves_gaps()
    {
        var solid = Render("LINESTRING (-150 0, 150 0)", LineStyle(new Pen(MapsuiColor.Black, 4)));
        var dashed = Render("LINESTRING (-150 0, 150 0)", LineStyle(new Pen(MapsuiColor.Black, 4)
        {
            PenStyle = PenStyle.UserDefined,
            DashArray = new float[] { 10, 10 },
        }));
        int a = InkAlong(solid, 200, 60, 340), b = InkAlong(dashed, 200, 60, 340);
        _out.WriteLine($"solid {a} of 280, dashed {b}");
        Assert.True(a > 270);
        Assert.InRange(b, 100, 180);   // about half: dash and gap are equal
    }

    [Fact]
    public void A_dash_array_is_in_line_widths()
    {
        // The same {10, 10} at width 2 and at width 8. Guessed "pixels" first and measured otherwise:
        // Mapsui multiplies the array by the width, as MapLibre's line-dasharray does (SVG and Skia
        // do not). Period 40 px at width 2 (8 dash starts in 280 px), 160 px at width 8 (2).
        int Period(float width)
        {
            var bmp = Render("LINESTRING (-150 0, 150 0)", LineStyle(new Pen(MapsuiColor.Black, width)
            {
                PenStyle = PenStyle.UserDefined,
                DashArray = new float[] { 10, 10 },
            }));
            int starts = 0; bool was = false;
            for (int x = 60; x < 340; x++) { var i = Ink(bmp, x, 200); if (i && !was) starts++; was = i; }
            return starts;
        }
        int thin = Period(2), thick = Period(8);
        _out.WriteLine($"dashes in 280 px: width 2 -> {thin}, width 8 -> {thick}");
        Assert.Equal(8, thin);
        Assert.Equal(2, thick);
    }

    [Fact]
    public void A_square_cap_reaches_past_the_end_and_a_butt_does_not()
    {
        // line ends at world x 100 = pixel 300; width 20, so a square/round cap adds 10 px
        int Reach(PenStrokeCap cap)
        {
            var bmp = Render("LINESTRING (-100 0, 100 0)", LineStyle(new Pen(MapsuiColor.Black, 20) { PenStrokeCap = cap }));
            int x = 300; while (x < 399 && Ink(bmp, x, 200)) x++;
            return x - 300;
        }
        int butt = Reach(PenStrokeCap.Butt), square = Reach(PenStrokeCap.Square), round = Reach(PenStrokeCap.Round);
        _out.WriteLine($"ink past the end: butt {butt}, square {square}, round {round}");
        Assert.True(butt <= 1);
        Assert.InRange(square, 8, 12);
        Assert.InRange(round, 8, 12);
    }

    [Fact]
    public void A_miter_join_fills_the_corner_and_a_bevel_cuts_it()
    {
        // a right angle at world (0, 0) = pixel (200, 200), arms to the left and down; width 20.
        // The outer corner of the join is at pixel (210, 190) for a miter; a bevel cuts it off.
        bool Corner(StrokeJoin join)
        {
            var bmp = Render("LINESTRING (-100 0, 0 0, 0 -100)", LineStyle(new Pen(MapsuiColor.Black, 20) { StrokeJoin = join }));
            return Ink(bmp, 208, 192);
        }
        bool miter = Corner(StrokeJoin.Miter), bevel = Corner(StrokeJoin.Bevel), round = Corner(StrokeJoin.Round);
        _out.WriteLine($"outer corner inked: miter {miter}, bevel {bevel}, round {round}");
        Assert.True(miter);
        Assert.False(bevel);
        Assert.False(round);
    }

    // ---------- through VectorStyle ----------

    static readonly Color4 Black = new(0f, 0f, 0f, 1f);

    static IStyle Node(float width, float[]? dash = null, SKStrokeCap cap = SKStrokeCap.Butt, SKStrokeJoin join = SKStrokeJoin.Miter)
        => new VectorStyleNode().Update(Black, Black, width, dash, cap, join);

    [Fact]
    public void VectorStyle_defaults_are_Mapsuis_own_pen()
    {
        var mine = (MapsuiVectorStyle)new VectorStyleNode().Update(Black, Black, 4f);
        var theirs = new Pen(MapsuiColor.Black, 4);
        Assert.Equal(theirs.PenStrokeCap, mine.Line!.PenStrokeCap);
        Assert.Equal(theirs.StrokeJoin, mine.Line.StrokeJoin);
        Assert.Equal(theirs.PenStyle, mine.Line.PenStyle);
    }

    [Fact]
    public void VectorStyle_draws_its_Line_Dash_Cap_and_Join()
    {
        Assert.InRange(InkAlong(Render("LINESTRING (-150 0, 150 0)", Node(4, new float[] { 10, 10 })), 200, 60, 340), 100, 180);

        var square = Render("LINESTRING (-100 0, 100 0)", Node(20, cap: SKStrokeCap.Square));
        Assert.True(Ink(square, 305, 200));
        var butt = Render("LINESTRING (-100 0, 100 0)", Node(20));
        Assert.False(Ink(butt, 305, 200));

        var bevel = Render("LINESTRING (-100 0, 0 0, 0 -100)", Node(20, join: SKStrokeJoin.Bevel));
        Assert.False(Ink(bevel, 208, 192));
        var miter = Render("LINESTRING (-100 0, 0 0, 0 -100)", Node(20));
        Assert.True(Ink(miter, 208, 192));
    }

    [Fact]
    public void An_odd_dash_repeats_and_a_dash_of_zeros_is_solid()
    {
        int odd = InkAlong(Render("LINESTRING (-150 0, 150 0)", Node(4, new float[] { 10 })), 200, 60, 340);
        int zeros = InkAlong(Render("LINESTRING (-150 0, 150 0)", Node(4, new float[] { 0, 0 })), 200, 60, 340);
        _out.WriteLine($"{{10}}: {odd} of 280, {{0, 0}}: {zeros} of 280");
        Assert.InRange(odd, 100, 180);
        Assert.True(zeros > 270);
    }

    [Fact]
    public void A_hundred_frames_of_an_equal_dash_build_one_style()
    {
        var node = new VectorStyleNode();
        IStyle? first = null;
        for (int i = 0; i < 100; i++)
        {
            var s = node.Update(Black, Black, 2f, new List<float> { 3, 2 }, SKStrokeCap.Round, SKStrokeJoin.Round);
            first ??= s;
            Assert.Same(first, s);
        }
        Assert.Equal(1, node.StylesBuilt);
        node.Update(Black, Black, 2f, new List<float> { 3, 1 }, SKStrokeCap.Round, SKStrokeJoin.Round);
        node.Update(Black, Black, 2f, new List<float> { 3, 1 }, SKStrokeCap.Butt, SKStrokeJoin.Round);
        node.Update(Black, Black, 2f, new List<float> { 3, 1 }, SKStrokeCap.Butt, SKStrokeJoin.Bevel);
        Assert.Equal(4, node.StylesBuilt);
    }
}
