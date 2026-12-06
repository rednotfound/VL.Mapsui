using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;

using ILayer = global::Mapsui.Layers.ILayer;
using IFeature = global::Mapsui.IFeature;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using RasterizingLayer = global::Mapsui.Layers.RasterizingLayer;
using RasterizingTileLayer = global::Mapsui.Tiling.Layers.RasterizingTileLayer;
using FetchInfo = global::Mapsui.Layers.FetchInfo;
using MSection = global::Mapsui.MSection;
using MRect = global::Mapsui.MRect;
using VectorStyle = global::Mapsui.Styles.VectorStyle;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using Viewport = global::Mapsui.Viewport;
using NtsGeometryFactory = NetTopologySuite.Geometries.GeometryFactory;
using Coordinate = NetTopologySuite.Geometries.Coordinate;

namespace VL.Mapsui.Tests;

// Measured before wrapping (docs/PLAN-NODES.md 2.15): what Mapsui's two rasterizing layers cost and
// give back. "Measure the frame time with and without before choosing the shape."

/// <summary>
/// Mapsui's RasterizingLayer and RasterizingTileLayer, measured on a heavy vector layer.
/// </summary>
public class RasterizingFacts
{
    readonly ITestOutputHelper _out;
    public RasterizingFacts(ITestOutputHelper output) => _out = output;

    const int W = 1280, H = 720;
    // m per px: slippy level 13 exactly, so a tile is drawn 1:1 and not resampled. The view is 24.5 x 13.8 km.
    const double Resolution = 2 * Math.PI * 6378137 / 256 / (1 << 13);
    static MRect ViewExtent => new(-W / 2.0 * Resolution, -H / 2.0 * Resolution, W / 2.0 * Resolution, H / 2.0 * Resolution);

    /// <summary>n hexagons ~100 m wide, scattered over the view, deterministic.</summary>
    internal static MemoryLayer Heavy(int n)
    {
        var f = new NtsGeometryFactory();
        var rnd = new Random(7);
        var e = ViewExtent;
        var features = new List<IFeature>(n);
        for (int i = 0; i < n; i++)
        {
            double cx = e.MinX + rnd.NextDouble() * e.Width, cy = e.MinY + rnd.NextDouble() * e.Height;
            var ring = new Coordinate[7];
            for (int k = 0; k < 6; k++)
                ring[k] = new Coordinate(cx + 50 * Math.Cos(k * Math.PI / 3), cy + 50 * Math.Sin(k * Math.PI / 3));
            ring[6] = ring[0];
            features.Add(new GeometryFeature(f.CreatePolygon(ring)));
        }
        return new MemoryLayer
        {
            Name = "heavy",
            Features = features,
            Style = new VectorStyle
            {
                Fill = new global::Mapsui.Styles.Brush(new global::Mapsui.Styles.Color(200, 60, 40, 160)),
                Outline = new global::Mapsui.Styles.Pen(global::Mapsui.Styles.Color.Black, 1),
            },
        };
    }

    static Viewport View(double dx = 0) => new(dx, 0, Resolution, 0, W, H);

    /// <summary>Median ms of a full map render, and the last frame's coloured pixel count.</summary>
    static (double Ms, int Ink) Frames(ILayer layer, int frames = 15, string? dump = null)
    {
        var renderer = new MapRenderer();
        using var surface = SKSurface.Create(new SKImageInfo(W, H));
        var times = new List<double>();
        for (int i = 0; i < frames; i++)
        {
            surface.Canvas.Clear(SKColors.White);
            var sw = Stopwatch.StartNew();
            renderer.Render(surface.Canvas, View(), new List<ILayer> { layer },
                new List<global::Mapsui.Widgets.IWidget>(), global::Mapsui.Styles.Color.White);
            surface.Canvas.Flush();
            times.Add(sw.Elapsed.TotalMilliseconds);
        }
        using var image = surface.Snapshot();
        using var bmp = SKBitmap.FromImage(image);
        // Set VLMAPSUI_DUMP to a folder to look at the pictures.
        if (dump != null && Environment.GetEnvironmentVariable("VLMAPSUI_DUMP") is { Length: > 0 } dir)
        {
            using var png = image.Encode(SKEncodedImageFormat.Png, 100);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, dump + ".png"), png.ToArray());
        }
        int ink = 0;
        for (int y = 0; y < H; y += 4)
            for (int x = 0; x < W; x += 4)
                if (bmp.GetPixel(x, y) != SKColors.White) ink++;
        times.Sort();
        return (times[times.Count / 2], ink);
    }

    static bool WaitUntil(Func<bool> done, int ms)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms) { if (done()) return true; Thread.Sleep(20); }
        return done();
    }

    [Fact]
    public void A_tile_rasterized_layer_draws_the_same_picture_for_less_per_frame()
    {
        var direct = Heavy(20000);
        var (directMs, directInk) = Frames(direct, dump: "direct");

        var source = Heavy(20000);
        var tiled = new RasterizingTileLayer(source, new MapRenderer());
        var filled = Stopwatch.StartNew();
        tiled.RefreshData(new FetchInfo(new MSection(ViewExtent, Resolution)));
        // Tiles come from worker threads; Busy is the fetcher's own flag.
        Thread.Sleep(100);
        var settled = WaitUntil(() => !tiled.Busy && tiled.GetFeatures(ViewExtent, Resolution).Any(), 60000);
        var fillMs = filled.Elapsed.TotalMilliseconds;
        var (tiledMs, tiledInk) = Frames(tiled, dump: "tiled");
        var tiles = tiled.GetFeatures(ViewExtent, Resolution).Count();

        _out.WriteLine($"direct: {directMs:0.0} ms/frame, ink {directInk}");
        _out.WriteLine($"tiled:  {tiledMs:0.0} ms/frame, ink {tiledInk}, {tiles} tiles, filled in {fillMs:0} ms, settled {settled}");

        Assert.True(settled, "the tiles never arrived");
        Assert.True(Math.Abs(tiledInk - directInk) < directInk * 0.05, $"different pictures: {tiledInk} vs {directInk}");
        Assert.True(tiledMs < directMs, $"tiled {tiledMs:0.0} ms is not cheaper than direct {directMs:0.0} ms");
    }

    [Fact]
    public void A_view_rasterized_layer_draws_one_picture_after_its_delay()
    {
        var source = Heavy(20000);
        var direct = Heavy(20000);
        var (directMs, directInk) = Frames(direct, dump: "direct");

        var raster = new RasterizingLayer(source, delayBeforeRasterize: 50);
        var sw = Stopwatch.StartNew();
        raster.RefreshData(new FetchInfo(new MSection(ViewExtent, Resolution)));
        var settled = WaitUntil(() => raster.GetFeatures(ViewExtent, Resolution).Any(), 20000);
        var fillMs = sw.Elapsed.TotalMilliseconds;
        var (rasterMs, rasterInk) = Frames(raster, dump: "view");

        _out.WriteLine($"direct: {directMs:0.0} ms/frame, ink {directInk}");
        _out.WriteLine($"view:   {rasterMs:0.0} ms/frame, ink {rasterInk}, filled in {fillMs:0} ms, settled {settled}");

        Assert.True(settled, "the picture never arrived");
        Assert.True(Math.Abs(rasterInk - directInk) < directInk * 0.05, $"different pictures: {rasterInk} vs {directInk}");
    }

    // Without a rasterizer, the tiles are drawn by DefaultRendererFactory.Create, which throws until
    // some MapRenderer has been constructed in the process (its static constructor registers itself).
    // The throw happens on a fetch worker and is swallowed: no tiles, Busy false, nothing said.
    // Found when this class's tests ran one at a time. A node must hand one in.
    [Fact]
    public void With_no_rasterizer_given_the_default_factory_is_used()
    {
        var tiled = new RasterizingTileLayer(Heavy(10));
        var provider = (global::Mapsui.Tiling.Provider.RasterizingTileProvider)tiled.TileSource;
        var field = typeof(global::Mapsui.Tiling.Provider.RasterizingTileProvider)
            .GetField("_rasterizer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        Assert.Null(field.GetValue(provider));   // so DefaultRendererFactory decides, at fetch time
    }

    static RasterizingTileLayer Settled(ILayer source)
    {
        var tiled = new RasterizingTileLayer(source, new MapRenderer());
        tiled.RefreshData(new FetchInfo(new MSection(ViewExtent, Resolution)));
        Thread.Sleep(100);
        var ok = WaitUntil(() => !tiled.Busy && tiled.GetFeatures(ViewExtent, Resolution).Any(), 15000);
        Assert.True(ok, $"no tiles: busy {tiled.Busy}, {tiled.GetFeatures(ViewExtent, Resolution).Count()} tiles");
        return tiled;
    }

    static int RedInk(ILayer layer)
    {
        var renderer = new MapRenderer();
        using var surface = SKSurface.Create(new SKImageInfo(W, H));
        surface.Canvas.Clear(SKColors.White);
        renderer.Render(surface.Canvas, View(), new List<ILayer> { layer },
            new List<global::Mapsui.Widgets.IWidget>(), global::Mapsui.Styles.Color.White);
        using var image = surface.Snapshot();
        using var bmp = SKBitmap.FromImage(image);
        int red = 0;
        for (int y = 0; y < H; y += 4)
            for (int x = 0; x < W; x += 4)
            {
                var c = bmp.GetPixel(x, y);
                if (c.Red > c.Blue + 40) red++;
            }
        return red;
    }

    [Fact]
    public void New_data_on_the_source_is_redrawn_with_the_old_picture_kept_meanwhile()
    {
        var source = Heavy(2000);
        var tiled = Settled(source);
        var before = RedInk(tiled);

        source.Features = Heavy(200).Features;
        source.DataHasChanged();
        var right = RedInk(tiled);
        _out.WriteLine($"right after: red {right}, busy {tiled.Busy}, tiles {tiled.GetFeatures(ViewExtent, Resolution).Count()}");
        Thread.Sleep(100);
        var done = WaitUntil(() => !tiled.Busy && tiled.GetFeatures(ViewExtent, Resolution).Any(), 10000);
        _out.WriteLine($"settled {done}: busy {tiled.Busy}, tiles {tiled.GetFeatures(ViewExtent, Resolution).Count()}, red {RedInk(tiled)}");
        Assert.True(done);
        var after = RedInk(tiled);

        _out.WriteLine($"red before {before}, right after the change {right}, red after {after}");
        Assert.True(right > before / 2, $"a gap: {right} of {before} drawn right after the change");
        Assert.True(after < before / 4, $"the new data was not drawn: {after} vs {before}");
    }

    [Fact]
    public void A_new_style_on_the_source_is_not_seen_without_a_data_change()
    {
        var source = Heavy(2000);
        var tiled = Settled(source);
        var before = RedInk(tiled);

        source.Style = new VectorStyle { Fill = new global::Mapsui.Styles.Brush(global::Mapsui.Styles.Color.Blue) };
        Thread.Sleep(500);
        var unchanged = RedInk(tiled);

        source.DataHasChanged();
        Thread.Sleep(100);
        Assert.True(WaitUntil(() => !tiled.Busy && tiled.GetFeatures(ViewExtent, Resolution).Any(), 60000));
        var after = RedInk(tiled);

        _out.WriteLine($"red before {before}, after the style alone {unchanged}, after DataHasChanged {after}");
        Assert.Equal(before, unchanged);
        Assert.Equal(0, after);
    }

    [Fact]
    public void A_pick_on_a_rasterized_layer_finds_the_source_feature()
    {
        var f = new NtsGeometryFactory();
        var ring = new Coordinate[7];
        for (int k = 0; k < 6; k++) ring[k] = new Coordinate(2000 * Math.Cos(k * Math.PI / 3), 2000 * Math.Sin(k * Math.PI / 3));
        ring[6] = ring[0];
        var source = new MemoryLayer
        {
            Name = "one",
            IsMapInfoLayer = true,
            Features = new[] { new GeometryFeature(f.CreatePolygon(ring)) },
            Style = new VectorStyle(),
        };
        var tiled = Settled(source);
        tiled.IsMapInfoLayer = true;

        var info = new MapRenderer().GetMapInfo(W / 2.0, H / 2.0, View(), new List<ILayer> { tiled }, 0);
        var records = info?.MapInfoRecords ?? new List<global::Mapsui.Rendering.MapInfoRecord>();
        foreach (var r in records) _out.WriteLine($"{r.Layer.Name}: {r.Feature.GetType().Name}");
        _out.WriteLine($"{records.Count} records; layer {info?.Layer?.Name}, feature {info?.Feature?.GetType().Name}");
        Assert.Same(source.Features.Single(), info?.Feature);
        Assert.Same(source, info?.Layer);
    }
}
