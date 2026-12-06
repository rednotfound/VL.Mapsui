using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;

using ILayer = global::Mapsui.Layers.ILayer;
using FetchInfo = global::Mapsui.Layers.FetchInfo;
using MSection = global::Mapsui.MSection;
using MRect = global::Mapsui.MRect;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using Viewport = global::Mapsui.Viewport;
using TileLayer = global::Mapsui.Tiling.Layers.TileLayer;
using FileCache = BruTile.Cache.FileCache;
using FileTileProvider = BruTile.FileSystem.FileTileProvider;
using GlobalSphericalMercator = BruTile.Predefined.GlobalSphericalMercator;
using ITileProvider = BruTile.ITileProvider;
using TileInfo = BruTile.TileInfo;
using TileIndex = BruTile.TileIndex;
using TileSource = BruTile.TileSource;
using YAxis = BruTile.YAxis;

namespace VL.Mapsui.Tests;

// Measured before wrapping (docs/PLAN-NODES.md 2.16): BruTile's file tiles under Mapsui - what a folder
// of {z}/{x}/{y}.png gives, which way its rows run, and what BruTile does to a folder by itself.

/// <summary>
/// BruTile's FileCache and FileTileProvider, under a Mapsui TileLayer.
/// </summary>
public class TileFolderFacts : IDisposable
{
    readonly ITestOutputHelper _out;
    readonly string _root = Path.Combine(Path.GetTempPath(), "vl-mapsui-tilefolder-" + Guid.NewGuid().ToString("N"));
    public TileFolderFacts(ITestOutputHelper output) => _out = output;
    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }

    internal static byte[] Solid(SKColor c)
    {
        using var bmp = new SKBitmap(256, 256);
        bmp.Erase(c);
        using var image = SKImage.FromBitmap(bmp);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>Zoom 1 as four files, {z}/{x}/{y}.png: row 0 red, row 1 blue.</summary>
    internal static string Level1(string root)
    {
        for (int x = 0; x < 2; x++)
        {
            Directory.CreateDirectory(Path.Combine(root, "1", x.ToString()));
            File.WriteAllBytes(Path.Combine(root, "1", x.ToString(), "0.png"), Solid(SKColors.Red));
            File.WriteAllBytes(Path.Combine(root, "1", x.ToString(), "1.png"), Solid(SKColors.Blue));
        }
        return root;
    }

    internal const double Earth = 2 * Math.PI * 6378137;
    internal static double ResolutionAt(int z) => Earth / 256 / (1 << z);

    /// <summary>Fetches the whole world at a level, waits, and returns the colour of a pixel north and south of the equator.</summary>
    internal static (SKColor North, SKColor South) NorthSouth(ILayer layer, int z)
    {
        const int size = 512;
        var res = ResolutionAt(z) * (1 << z) * 256 / size;   // the whole world in 512 px
        var extent = new MRect(-Earth / 2, -Earth / 2, Earth / 2, Earth / 2);
        ((global::Mapsui.Fetcher.IAsyncDataFetcher)layer).RefreshData(new FetchInfo(new MSection(extent, res)));
        Thread.Sleep(100);
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 10000 && (layer.Busy || !layer.GetFeatures(extent, res).Any())) Thread.Sleep(20);

        using var surface = SKSurface.Create(new SKImageInfo(size, size));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(surface.Canvas, new Viewport(0, 0, res, 0, size, size),
            new List<ILayer> { layer }, new List<global::Mapsui.Widgets.IWidget>(), global::Mapsui.Styles.Color.White);
        using var image = surface.Snapshot();
        using var bmp = SKBitmap.FromImage(image);
        return (bmp.GetPixel(size / 2, size / 4), bmp.GetPixel(size / 2, size * 3 / 4));
    }

    [Fact]
    public void A_FileCache_creates_its_folder_when_it_is_missing()
    {
        var missing = Path.Combine(_root, "typo");
        _ = new FileCache(missing, "png");
        Assert.True(Directory.Exists(missing));   // a node must check before it builds one
    }

    [Fact]
    public void A_missing_tile_is_an_exception_from_FileTileProvider()
    {
        Directory.CreateDirectory(_root);
        var provider = new FileTileProvider(new FileCache(_root, "png"));
        var info = new TileInfo { Index = new TileIndex(0, 0, 3) };
        Assert.ThrowsAny<FileNotFoundException>(() => provider.GetTileAsync(info).GetAwaiter().GetResult());
    }

    [Fact]
    public void Rows_count_from_the_top_with_the_XYZ_axis_and_from_the_bottom_with_TMS()
    {
        Level1(_root);
        var cache = new FileCache(_root, "png");

        var xyz = new TileLayer(new TileSource(new FileTileProvider(cache), new GlobalSphericalMercator("png", YAxis.OSM, 0, 1)));
        var (xn, xs) = NorthSouth(xyz, 1);
        var tms = new TileLayer(new TileSource(new FileTileProvider(cache), new GlobalSphericalMercator("png", YAxis.TMS, 0, 1)));
        var (tn, ts) = NorthSouth(tms, 1);

        _out.WriteLine($"XYZ north {xn} south {xs}; TMS north {tn} south {ts}");
        Assert.Equal(SKColors.Red, xn);   // row 0 is the top
        Assert.Equal(SKColors.Blue, xs);
        Assert.Equal(SKColors.Blue, tn);  // row 0 is the bottom
        Assert.Equal(SKColors.Red, ts);
    }

    /// <summary>Counts calls, and answers null for a missing tile instead of throwing.</summary>
    sealed class Counting : ITileProvider
    {
        readonly FileCache _cache;
        public int Calls;
        public Counting(FileCache cache) => _cache = cache;
        public Task<byte[]> GetTileAsync(TileInfo tileInfo) { Interlocked.Increment(ref Calls); return Task.FromResult(_cache.Find(tileInfo.Index)); }
    }

    [Fact]
    public void Past_the_deepest_level_the_schema_ends_at_the_deepest_tiles_are_drawn_larger()
    {
        Level1(_root);
        var provider = new Counting(new FileCache(_root, "png"));
        // the schema ends at the folder's deepest level, 1; the view asks for level 3
        var layer = new TileLayer(new TileSource(provider, new GlobalSphericalMercator("png", YAxis.OSM, 0, 1)));

        const int size = 256;
        var res = ResolutionAt(3);
        var extent = new MRect(-size / 2.0 * res, 0, size / 2.0 * res, size * res);   // just north of 0,0
        ((global::Mapsui.Fetcher.IAsyncDataFetcher)layer).RefreshData(new FetchInfo(new MSection(extent, res)));
        Thread.Sleep(100);
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 10000 && (layer.Busy || !layer.GetFeatures(extent, res).Any())) Thread.Sleep(20);

        using var surface = SKSurface.Create(new SKImageInfo(size, size));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(surface.Canvas, new Viewport(0, size / 2.0 * res, res, 0, size, size),
            new List<ILayer> { layer }, new List<global::Mapsui.Widgets.IWidget>(), global::Mapsui.Styles.Color.White);
        using var image = surface.Snapshot();
        using var bmp = SKBitmap.FromImage(image);
        var centre = bmp.GetPixel(size / 2, size / 2);

        _out.WriteLine($"centre {centre}, {provider.Calls} tile requests");
        Assert.Equal(SKColors.Red, centre);
    }

    [Fact]
    public void A_missing_tile_answered_with_null_leaves_the_layer_idle()
    {
        Directory.CreateDirectory(_root);
        var provider = new Counting(new FileCache(_root, "png"));
        var layer = new TileLayer(new TileSource(provider, new GlobalSphericalMercator("png", YAxis.OSM, 0, 1)));
        var (n, s) = NorthSouth(layer, 1);
        var calls = provider.Calls;
        Thread.Sleep(500);

        _out.WriteLine($"north {n}, south {s}, {calls} requests, then {provider.Calls}, busy {layer.Busy}");
        Assert.False(layer.Busy);
        Assert.Equal(calls, provider.Calls);   // not asked again and again
        Assert.Equal(SKColors.White, n);
    }
}
