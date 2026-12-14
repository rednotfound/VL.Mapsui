using System.Collections.Generic;
using NetTopologySuite.Geometries;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;

using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using ILayer = global::Mapsui.Layers.ILayer;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using LabelStyle = global::Mapsui.Styles.LabelStyle;
using VectorStyle = global::Mapsui.Styles.VectorStyle;
using Brush = global::Mapsui.Styles.Brush;
using Pen = global::Mapsui.Styles.Pen;
using Color = global::Mapsui.Styles.Color;
using Viewport = global::Mapsui.Viewport;

namespace VL.Mapsui.Tests;

/// <summary>
/// Does a label float above every layer, or is it drawn with its own layer, in the layers' order?
/// </summary>
/// <remarks>
/// Written 2026-12-14 when HowTo Stack several layers was dropped (the maintainer: draw order = the
/// order in the Cons is vvvv's common knowledge). What is NOT common knowledge is whether labels are
/// drawn in a separate pass on top, as many map engines do. Measured here, offscreen, black pixels of
/// the label under an opaque square.
/// </remarks>
public class LayerOrderFacts
{
    readonly ITestOutputHelper _out;
    public LayerOrderFacts(ITestOutputHelper output) => _out = output;

    const int W = 300, H = 200;

    static MemoryLayer Labelled()
    {
        var feature = new GeometryFeature(new Point(0, 0));
        feature["name"] = "LABEL LABEL";
        feature.Styles.Add(new LabelStyle
        {
            LabelColumn = "name",
            ForeColor = Color.Black,
            BackColor = null,
            Halo = null,
            Font = new global::Mapsui.Styles.Font { Size = 20 },
        });
        return new MemoryLayer("labels") { Features = new[] { feature }, Style = null };
    }

    static MemoryLayer Square()
    {
        var feature = new GeometryFeature(new Polygon(new LinearRing(new[]
        {
            new Coordinate(-120, -80), new Coordinate(120, -80), new Coordinate(120, 80),
            new Coordinate(-120, 80), new Coordinate(-120, -80),
        })));
        feature.Styles.Add(new VectorStyle { Fill = new Brush(Color.Green), Outline = new Pen(Color.Green, 0) });
        return new MemoryLayer("square") { Features = new[] { feature }, Style = null };
    }

    /// <summary>Near-black pixels: the label's text, nothing else in the picture is dark.</summary>
    static int Dark(IEnumerable<ILayer> layers)
    {
        using var surface = SKSurface.Create(new SKImageInfo(W, H));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(surface.Canvas, new Viewport(0, 0, 1, 0, W, H), layers, new List<global::Mapsui.Widgets.IWidget>(), Color.White);
        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);
        var n = 0;
        for (var x = 0; x < W; x++)
        for (var y = 0; y < H; y++)
        {
            var c = bitmap.GetPixel(x, y);
            if (c.Red < 60 && c.Green < 60 && c.Blue < 60) n++;
        }
        return n;
    }

    [Fact]
    public void A_label_is_drawn_with_its_layer_so_a_layer_above_covers_it()
    {
        var labelOnTop = Dark(new ILayer[] { Square(), Labelled() });
        var labelBelow = Dark(new ILayer[] { Labelled(), Square() });
        _out.WriteLine($"label layer last: {labelOnTop} dark px; label layer first: {labelBelow} dark px");

        Assert.True(labelOnTop > 50, $"the label should show when its layer is last ({labelOnTop})");
        Assert.Equal(0, labelBelow);
    }
}
