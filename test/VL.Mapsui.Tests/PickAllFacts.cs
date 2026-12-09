using System.Linq;
using Xunit;
using Xunit.Abstractions;

using NtsFeature = NetTopologySuite.Features.Feature;
using AttributesTable = NetTopologySuite.Features.AttributesTable;
using WKTReader = NetTopologySuite.IO.WKTReader;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;

namespace VL.Mapsui.Tests;

// Checked before wrapping (docs/PLAN-NODES.md 2.9). Mapsui's GetMapInfo renders each visible feature
// alone into a 1-pixel clip and keeps those that changed the pixel, then reverses the list, so
// MapInfoRecords should be everything under the point, topmost first. What has to be known: the order
// across layers and within one, and whether a feature drawn by two styles comes back twice.

/// <summary>
/// Mapsui's MapInfoRecords: every feature under a point, topmost first.
/// </summary>
public class PickAllFacts
{
    readonly ITestOutputHelper _out;
    public PickAllFacts(ITestOutputHelper output) => _out = output;

    static NtsFeature Square(string name, double half)
        => new(new WKTReader().Read($"POLYGON (({-half} {-half}, {half} {-half}, {half} {half}, {-half} {half}, {-half} {-half}))"),
               new AttributesTable { { "name", name } });

    static global::Mapsui.Map MapOf(params global::Mapsui.Layers.ILayer[] layers)
    {
        var map = new MapNode().Update(out _, out _, layers);
        map.Navigator.SetSize(400, 400);
        map.Navigator.CenterOn(0, 0);
        map.Navigator.ZoomTo(400);
        return map;
    }

    static string[] Names(global::Mapsui.MapInfo info)
        => info.MapInfoRecords.Select(r => $"{r.Layer.Name}:{r.Feature["name"]}").ToArray();

    [Fact]
    public void Records_are_every_feature_under_the_point_topmost_first()
    {
        using var lower = new FeatureLayerNode();
        using var upper = new FeatureLayerNode();
        var map = MapOf(
            lower.Update(out _, out _, out _, new[] { Square("big", 0.5), Square("small", 0.2) }, name: "Lower")!,
            upper.Update(out _, out _, out _, new[] { Square("top", 0.3) }, name: "Upper")!);

        var info = new MapRenderer().GetMapInfo(200, 200, map.Navigator.Viewport, map.Layers, margin: 0);
        _out.WriteLine(string.Join(", ", Names(info)));

        Assert.Equal(new[] { "Upper:top", "Lower:small", "Lower:big" }, Names(info));
        Assert.Same(info.Feature, info.MapInfoRecords[0].Feature);
    }

    [Fact]
    public void A_feature_drawn_by_two_styles_comes_back_once_per_style()
    {
        // VectorStyle + LabelStyle: Styles.Combine flattens them into one StyleCollection, and the
        // iterator hands each style over separately. Measured, not assumed: see the output.
        using var layerNode = new FeatureLayerNode();
        var styled = new LabelStyleNode().Update(Styles.Default, attribute: "name");
        var map = MapOf(layerNode.Update(out _, out _, out _, new[] { Square("labelled", 0.5) }, styled, name: "L")!);

        var info = new MapRenderer().GetMapInfo(200, 200, map.Navigator.Viewport, map.Layers, margin: 0);
        _out.WriteLine(string.Join(", ", Names(info)));

        Assert.Equal(2, info.MapInfoRecords.Count);
        Assert.Single(info.MapInfoRecords.Select(r => r.Feature).Distinct());
    }
}

/// <summary>
/// Pick's Features and Layers: everything under the point, as a frame loop.
/// </summary>
public class PickAllTests
{
    static NtsFeature Square(string name, double half)
        => new(new WKTReader().Read($"POLYGON (({-half} {-half}, {half} {-half}, {half} {half}, {-half} {half}, {-half} {-half}))"),
               new AttributesTable { { "name", name } });

    static global::Mapsui.Map MapOf(params global::Mapsui.Layers.ILayer[] layers)
    {
        var map = new MapNode().Update(out _, out _, layers);
        map.Navigator.SetSize(400, 400);
        map.Navigator.CenterOn(0, 0);
        map.Navigator.ZoomTo(400);
        return map;
    }

    static readonly Stride.Core.Mathematics.Vector2 Centre = new(200, 200);

    [Fact]
    public void Features_are_everything_under_the_point_topmost_first_with_their_layers()
    {
        using var lower = new FeatureLayerNode();
        using var upper = new FeatureLayerNode();
        var labelled = new LabelStyleNode().Update(Styles.Default, attribute: "name");
        var map = MapOf(
            lower.Update(out _, out _, out _, new[] { Square("big", 0.5), Square("small", 0.2) }, labelled, name: "Lower")!,
            upper.Update(out _, out _, out _, new[] { Square("top", 0.3) }, name: "Upper")!);

        var top = new PickNode().Update(map, out var hit, out var layer, out var features, out var layers, Centre);

        Assert.True(hit);
        Assert.Equal("top", top!.Attributes["name"]);
        Assert.Equal("Upper", layer);
        // the labelled ones once each, though Mapsui reports them once per style
        Assert.Equal(new[] { "top", "small", "big" }, features.Select(f => (string)f.Attributes["name"]));
        Assert.Equal(new[] { "Upper", "Lower", "Lower" }, layers);
    }

    [Fact]
    public void Over_nothing_both_spreads_are_empty()
    {
        using var layerNode = new FeatureLayerNode();
        var map = MapOf(layerNode.Update(out _, out _, out _, new[] { Square("a", 0.2) })!);

        new PickNode().Update(map, out var hit, out _, out var features, out var layers, new(5, 5));

        Assert.False(hit);
        Assert.Empty(features);
        Assert.Empty(layers);
    }

    [Fact]
    public void A_hundred_frames_over_the_same_features_hand_out_the_same_objects()
    {
        // VL compares by identity: a new spread every frame would ripple through every node downstream.
        using var layerNode = new FeatureLayerNode();
        var map = MapOf(layerNode.Update(out _, out _, out _, new[] { Square("a", 0.5), Square("b", 0.2) })!);
        var pick = new PickNode();

        var first = pick.Update(map, out _, out _, out var features, out var layers, Centre);
        for (int frame = 0; frame < 100; frame++)
        {
            var again = pick.Update(map, out _, out _, out var f, out var l, Centre);
            Assert.Same(first, again);
            Assert.Same(features, f);
            Assert.Same(layers, l);
        }
        Assert.Equal(1, pick.ResultsBuilt);
    }

    [Fact]
    public void Moving_off_and_back_builds_again_and_only_then()
    {
        using var layerNode = new FeatureLayerNode();
        var map = MapOf(layerNode.Update(out _, out _, out _, new[] { Square("a", 0.2) })!);
        var pick = new PickNode();

        foreach (var p in new Stride.Core.Mathematics.Vector2[] { Centre, Centre, new(5, 5), new(5, 5), Centre })
            pick.Update(map, out _, out _, out _, out _, p);

        Assert.Equal(3, pick.ResultsBuilt);
    }
}
