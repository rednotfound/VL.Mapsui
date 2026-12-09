using System.Collections.Generic;
using System.Linq;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using SkiaSharp;
using Xunit;

using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using ILayer = global::Mapsui.Layers.ILayer;
using IWidget = global::Mapsui.Widgets.IWidget;
using MapsuiColor = global::Mapsui.Styles.Color;
using Viewport = global::Mapsui.Viewport;
using MapsuiGeometryFeature = global::Mapsui.Nts.GeometryFeature;
using MapsuiSymbolStyle = global::Mapsui.Styles.SymbolStyle;

namespace VL.Mapsui.Tests;

// MovingPoints, in frames: a clock turned by hand, the node updated as vvvv would every frame.
// Positions in EPSG:3857 so the arithmetic is readable (no projection in the way).

/// <summary>
/// MovingPoints: what AnimatedPointFacts found wrong in Mapsui's layer, done right, frame by frame.
/// </summary>
public class MovingPointsTests
{
    double _t;
    MovingPointsNode Node() => new(() => _t);

    static Feature P(object? id, double x, double y, int srid = 3857)
    {
        var a = new AttributesTable();
        if (id is not null) a.Add("ID", id);
        return new Feature(new Point(x, y) { SRID = srid }, a);
    }

    static MemoryLayer Run(MovingPointsNode node, params Feature[] f) => Run(node, out _, f);

    static MemoryLayer Run(MovingPointsNode node, out string status, params Feature[] f)
        => (MemoryLayer)node.Update(out _, out status, f, duration: 1f)!;

    static Point[] Points(MemoryLayer layer)
        => layer.Features.Cast<MapsuiGeometryFeature>().Select(g => (Point)g.Geometry!).ToArray();

    [Fact]
    public void A_new_position_is_reached_over_the_duration()
    {
        var node = Node();
        Run(node, P(1, 0, 0));
        Run(node, P(1, 1000, 0));                // the move starts now

        _t = 0.25;
        Assert.Equal(250, Points(Run(node, P(1, 1000, 0)))[0].X, 6);
        _t = 1.0;
        Assert.Equal(1000, Points(Run(node, P(1, 1000, 0)))[0].X, 6);
    }

    [Fact]
    public void A_late_frame_lands_on_the_target_not_short_of_it()
    {
        // AnimatedPointFacts: Mapsui's stays at the start for good.
        var node = Node();
        Run(node, P(1, 0, 0));
        Run(node, P(1, 1000, 0));

        _t = 5;
        Assert.Equal(1000, Points(Run(node, P(1, 1000, 0)))[0].X);
    }

    [Fact]
    public void A_new_target_mid_move_starts_from_where_the_point_is()
    {
        var node = Node();
        Run(node, P(1, 0, 0));
        Run(node, P(1, 1000, 0));
        _t = 0.5;
        Run(node, P(1, 1000, 0));                // at 500

        var layer = Run(node, P(1, 1000, 1000)); // retarget at t = 0.5
        Assert.Equal(500, Points(layer)[0].X, 6);
        Assert.Equal(0, Points(layer)[0].Y, 6);

        _t = 1.0;
        var p = Points(Run(node, P(1, 1000, 1000)))[0];
        Assert.Equal(750, p.X, 6);
        Assert.Equal(500, p.Y, 6);
    }

    [Fact]
    public void A_point_gone_from_the_input_is_gone_from_the_layer()
    {
        var node = Node();
        Run(node, P(1, 0, 0), P(2, 10, 10));
        var layer = Run(node, P(1, 0, 0));

        Assert.Single(layer.Features);
    }

    [Fact]
    public void Points_without_a_key_do_not_pile_up_and_jump()
    {
        var node = Node();
        MemoryLayer layer = null!;
        for (var i = 0; i < 10; i++)
            layer = Run(node, out var status, P(null, i * 100, 0));

        Assert.Single(layer.Features);
        Assert.Equal(900, Points(layer)[0].X);
    }

    [Fact]
    public void Transition_and_Mode_shape_the_move_as_a_Tweener_does()
    {
        // Linear by default; CubicOut at half time is vvvv's CubicEaseOut(0.5) = 0.875.
        var node = Node();
        node.Update(out _, out _, new[] { P(1, 0, 0) });
        node.Update(out _, out _, new[] { P(1, 1000, 0) }, duration: 1f,
            transition: VL.Lib.Mathematics.TweenerTransition.Cubic, mode: VL.Lib.Mathematics.TweenerMode.Out);

        _t = 0.5;
        var layer = (MemoryLayer)node.Update(out _, out _, new[] { P(1, 1000, 0) }, duration: 1f,
            transition: VL.Lib.Mathematics.TweenerTransition.Cubic, mode: VL.Lib.Mathematics.TweenerMode.Out)!;
        Assert.Equal(875, Points(layer)[0].X, 3);

        _t = 1;
        layer = (MemoryLayer)node.Update(out _, out _, new[] { P(1, 1000, 0) }, duration: 1f,
            transition: VL.Lib.Mathematics.TweenerTransition.Cubic, mode: VL.Lib.Mathematics.TweenerMode.Out)!;
        Assert.Equal(1000, Points(layer)[0].X);
    }

    [Fact]
    public void Duration_zero_jumps()
    {
        var node = Node();
        node.Update(out _, out _, new[] { P(1, 0, 0) }, duration: 0);
        var layer = (MemoryLayer)node.Update(out _, out _, new[] { P(1, 1000, 0) }, duration: 0)!;
        Assert.Equal(1000, Points(layer)[0].X);
    }

    [Fact]
    public void A_hundred_frames_of_movement_build_one_layer_and_one_feature_set()
    {
        var node = Node();
        ILayer? first = null;
        for (var frame = 0; frame < 100; frame++)
        {
            _t = frame / 60.0;
            // A new position every ten frames, as a feed would.
            var x = (frame / 10) * 100;
            var layer = node.Update(out _, out _, new[] { P(1, x, 0), P(2, 0, x) }, duration: 1f);
            first ??= layer;
            Assert.Same(first, layer);
        }

        Assert.Equal(1, node.LayersBuilt);
        Assert.Equal(1, node.FeatureSetsBuilt);
    }

    [Fact]
    public void Longitude_and_latitude_are_projected()
    {
        var node = Node();
        var layer = (MemoryLayer)node.Update(out _, out _, new[] { P(1, 180, 0, srid: 4326) })!;
        Assert.Equal(20037508.34, Points(layer)[0].X, 1);
    }

    [Fact]
    public void Error_Message_names_what_will_not_move_or_not_be_drawn()
    {
        var node = Node();
        var line = new Feature(new LineString(new[] { new Coordinate(0, 0), new Coordinate(1, 1) }), new AttributesTable());
        node.Update(out var success, out var status, new[] { P(1, 0, 0), P(1, 5, 5), P(null, 0, 0), line, P(3, 0, 0, srid: 2056) });

        Assert.False(success);
        Assert.Equal("1 of 5 not drawn: not points; 1 of 5 not drawn: SRID not 4326 or 3857; "
                   + "1 of 5 jump: no 'ID' attribute; 1 of 5 jump: 'ID' used twice", status);
    }

    [Fact]
    public void Attributes_travel_with_the_point_and_Pick_can_read_them_back()
    {
        var node = Node();
        var a = new AttributesTable { { "ID", 7 }, { "line", "U6" } };
        var layer = (MemoryLayer)node.Update(out _, out _, new[] { new Feature(new Point(13.4, 52.5), a) })!;

        var back = PickNode.ToNts(layer.Features.Single())!;
        Assert.Equal("U6", back.Attributes["line"]);
        Assert.Equal(13.4, back.Geometry.Coordinate.X, 9);
        Assert.Equal(52.5, back.Geometry.Coordinate.Y, 9);
        Assert.True(layer.IsMapInfoLayer);
    }

    [Fact]
    public void The_drawn_marker_moves_with_the_point()
    {
        // Positions are written into a feature the renderer already holds; this checks Mapsui
        // draws the new place, not a cached one.
        var node = Node();
        var style = new MapsuiSymbolStyle();
        node.Update(out _, out _, new[] { P(1, -50, 0) }, style: style, duration: 1f);
        var layer = (MemoryLayer)node.Update(out _, out _, new[] { P(1, 50, 0) }, style: style, duration: 1f)!;

        var before = MarkerCentreX(layer);
        _t = 1;
        node.Update(out _, out _, new[] { P(1, 50, 0) }, style: style, duration: 1f);
        var after = MarkerCentreX(layer);

        Assert.InRange(before, 40, 60);     // world -50 at 1 m/px in a 200 px view centred on 0
        Assert.InRange(after, 140, 160);    // world +50
    }

    static double MarkerCentreX(ILayer layer)
    {
        using var surface = SKSurface.Create(new SKImageInfo(200, 200));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(surface.Canvas, new Viewport(0, 0, 1, 0, 200, 200),
            new List<ILayer> { layer }, new List<IWidget>(), MapsuiColor.White);

        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);
        double sum = 0; var n = 0;
        for (var x = 0; x < 200; x++)
        for (var y = 0; y < 200; y++)
            if (bitmap.GetPixel(x, y) != SKColors.White) { sum += x; n++; }
        return n == 0 ? double.NaN : sum / n;
    }
}
