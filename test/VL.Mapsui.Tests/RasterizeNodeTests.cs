using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using SkiaSharp;
using Stride.Core.Mathematics;
using Xunit;
using Xunit.Abstractions;

using NtsFeature = NetTopologySuite.Features.Feature;
using ILayer = global::Mapsui.Layers.ILayer;
using FetchInfo = global::Mapsui.Layers.FetchInfo;
using MSection = global::Mapsui.MSection;
using MRect = global::Mapsui.MRect;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using Viewport = global::Mapsui.Viewport;

namespace VL.Mapsui.Tests;

/// <summary>
/// Rasterize as a frame loop: built once, drawn again only on a change, and what it draws.
/// </summary>
public class RasterizeNodeTests
{
    readonly ITestOutputHelper _out;
    public RasterizeNodeTests(ITestOutputHelper output) => _out = output;

    const int W = 512, H = 512;
    // Slippy level 10 exactly, around 0,0: a 512 px view is about 78 km.
    const double Resolution = 2 * Math.PI * 6378137 / 256 / (1 << 10);
    static MRect Extent => new(-W / 2.0 * Resolution, -H / 2.0 * Resolution, W / 2.0 * Resolution, H / 2.0 * Resolution);

    /// <summary>A square of about 0.4 degrees around 0,0.</summary>
    static NtsFeature[] Square() => new[]
    {
        new NtsFeature(new global::NetTopologySuite.IO.WKTReader().Read("POLYGON ((-0.2 -0.2, 0.2 -0.2, 0.2 0.2, -0.2 0.2, -0.2 -0.2))"),
            new global::NetTopologySuite.Features.AttributesTable()),
    };

    static global::Mapsui.Styles.IStyle Fill(Color4 c) => new VectorStyleNode().Update(fillColor: c, lineColor: c);

    static bool Settle(ILayer tiles)
    {
        var t = (global::Mapsui.Fetcher.IAsyncDataFetcher)tiles;
        t.RefreshData(new FetchInfo(new MSection(Extent, Resolution)));
        Thread.Sleep(100);
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 15000)
        {
            if (!tiles.Busy && tiles.GetFeatures(Extent, Resolution).Any()) return true;
            Thread.Sleep(20);
        }
        return false;
    }

    /// <summary>The colour at the centre of the view.</summary>
    static SKColor Centre(ILayer layer)
    {
        using var surface = SKSurface.Create(new SKImageInfo(W, H));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(surface.Canvas, new Viewport(0, 0, Resolution, 0, W, H),
            new List<ILayer> { layer }, new List<global::Mapsui.Widgets.IWidget>(), global::Mapsui.Styles.Color.White);
        using var image = surface.Snapshot();
        using var bmp = SKBitmap.FromImage(image);
        return bmp.GetPixel(W / 2, H / 2);
    }

    [Fact]
    public void A_hundred_unchanged_frames_build_one_wrapper_and_ask_for_no_redraw()
    {
        var features = new FeatureLayerNode();
        var node = new RasterizeNode();
        var style = Fill(new Color4(1, 0, 0, 1));
        ILayer? first = null;
        for (int i = 0; i < 100; i++)
        {
            var source = features.Update(out _, out _, out _, Square(), style);
            var tiles = node.Update(out _, out _, source);
            first ??= tiles;
            Assert.Same(first, tiles);
        }
        Assert.Equal(1, node.LayersBuilt);
        Assert.Equal(0, node.Redraws);
    }

    [Fact]
    public void It_draws_the_source_into_tiles_and_a_new_style_draws_them_again()
    {
        var features = new FeatureLayerNode();
        var node = new RasterizeNode();
        var red = Fill(new Color4(1, 0, 0, 1));
        var blue = Fill(new Color4(0, 0, 1, 1));

        var tiles = node.Update(out _, out var status, features.Update(out _, out _, out _, Square(), red))!;
        Assert.True(Settle(tiles));
        var before = Centre(tiles);

        tiles = node.Update(out _, out _, features.Update(out _, out _, out _, Square(), blue))!;
        Assert.True(Settle(tiles));
        var after = Centre(tiles);
        node.Update(out _, out var settled, features.Update(out _, out _, out _, Square(), blue));

        _out.WriteLine($"before {before}, after {after}; status '{status}' then '{settled}'");
        Assert.True(before.Red > 200 && before.Blue < 60, $"not red: {before}");
        Assert.True(after.Blue > 200 && after.Red < 60, $"the new style was not drawn: {after}");
        Assert.Equal(1, node.Redraws);
        Assert.Equal(1, node.LayersBuilt);
        Assert.Equal("", settled);
    }

    [Fact]
    public void New_features_are_drawn_again_without_this_node_asking()
    {
        var features = new FeatureLayerNode();
        var node = new RasterizeNode();
        var red = Fill(new Color4(1, 0, 0, 1));

        var tiles = node.Update(out _, out _, features.Update(out _, out _, out _, Square(), red))!;
        Assert.True(Settle(tiles));
        var before = Centre(tiles);

        var away = new[] { new NtsFeature(new global::NetTopologySuite.IO.WKTReader().Read("POINT (5 5)"), new global::NetTopologySuite.Features.AttributesTable()) };
        tiles = node.Update(out _, out _, features.Update(out _, out _, out _, away, red))!;
        Assert.True(Settle(tiles));
        var after = Centre(tiles);

        _out.WriteLine($"before {before}, after {after}");
        Assert.True(before.Red > 200, $"not red: {before}");
        Assert.Equal(SKColors.White, after);
        Assert.Equal(0, node.Redraws);   // FeatureLayer announced it itself
    }

    [Fact]
    public void Opacity_or_Enabled_on_the_source_draws_again_or_hides()
    {
        var features = new FeatureLayerNode();
        var node = new RasterizeNode();
        var red = Fill(new Color4(1, 0, 0, 1));

        node.Update(out _, out _, features.Update(out _, out _, out _, Square(), red));
        node.Update(out _, out _, features.Update(out _, out _, out _, Square(), red, opacity: 0.5f));
        Assert.Equal(1, node.Redraws);

        var tiles = node.Update(out _, out var status, features.Update(out _, out _, out _, Square(), red, opacity: 0.5f, enabled: false))!;
        Assert.Equal(2, node.Redraws);
        Assert.False(tiles.Enabled);
        Assert.Equal("", status);   // the source switched off is no failure

        tiles = node.Update(out _, out status, features.Update(out _, out _, out _, Square(), red, opacity: 0.5f), enabled: false)!;
        Assert.False(tiles.Enabled);
        Assert.Equal("", status);
        tiles = node.Update(out _, out _, features.Update(out _, out _, out _, Square(), red, opacity: 0.5f), opacity: 0.25f)!;
        Assert.True(tiles.Enabled);
        Assert.Equal(0.25, tiles.Opacity, 3);
        Assert.Equal(3, node.Redraws);
    }

    [Fact]
    public void A_new_source_layer_builds_a_new_wrapper_and_the_old_source_stays_harmless()
    {
        var node = new RasterizeNode();
        var red = Fill(new Color4(1, 0, 0, 1));
        var one = new FeatureLayerNode().Update(out _, out _, out _, Square(), red)!;
        var two = new FeatureLayerNode().Update(out _, out _, out _, Square(), red)!;

        var a = node.Update(out _, out _, one)!;
        var b = node.Update(out _, out _, two)!;
        Assert.NotSame(a, b);
        Assert.Equal(2, node.LayersBuilt);

        // The disposed wrapper still listens to its old source (Mapsui never unsubscribes).
        var ex = Record.Exception(() => one.DataHasChanged());
        Assert.Null(ex);

        Assert.Null(node.Update(out var nothingOk, out var status, null));
        Assert.True(nothingOk);           // nothing connected is no failure
        Assert.Equal("", status);
        node.Dispose();
    }

    [Fact]
    public void A_tile_layer_is_named_as_a_misuse_and_still_drawn()
    {
        using var node = new RasterizeNode();
        using var tiles = new XyzTileLayerNode();
        var source = tiles.Update(out _, out _, out _, "https://a.invalid/{z}/{x}/{y}.png", name: "tiles",
            cache: TileCache.Off(Path.GetTempPath()), enabled: true)!;

        var layer = node.Update(out var success, out var message, source);

        Assert.NotNull(layer);
        Assert.False(success);
        Assert.Equal($"'{source.Name}' is a tile layer already", message);
    }

    [Fact]
    public void A_pick_through_the_node_finds_the_feature_and_its_layer()
    {
        var features = new FeatureLayerNode();
        var node = new RasterizeNode();
        var source = features.Update(out _, out _, out _, Square(), Fill(new Color4(1, 0, 0, 1)), name: "Parcels")!;
        var tiles = node.Update(out _, out _, source)!;
        Assert.True(Settle(tiles));

        var info = new MapRenderer().GetMapInfo(W / 2.0, H / 2.0, new Viewport(0, 0, Resolution, 0, W, H),
            new List<ILayer> { tiles }, 0);
        _out.WriteLine($"layer {info?.Layer?.Name}, feature {info?.Feature?.GetType().Name}");
        Assert.Same(source, info?.Layer);
        Assert.NotNull(info?.Feature);
    }
}
