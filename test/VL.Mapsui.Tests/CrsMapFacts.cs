using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkiaSharp;
using Xunit;
using Xunit.Abstractions;
using Mapsui.Extensions;

using Map = global::Mapsui.Map;
using MRect = global::Mapsui.MRect;
using MSection = global::Mapsui.MSection;
using MPoint = global::Mapsui.MPoint;
using IFeature = global::Mapsui.IFeature;
using ILayer = global::Mapsui.Layers.ILayer;
using FetchInfo = global::Mapsui.Layers.FetchInfo;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using VectorStyle = global::Mapsui.Styles.VectorStyle;
using Brush = global::Mapsui.Styles.Brush;
using MColor = global::Mapsui.Styles.Color;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using Viewport = global::Mapsui.Viewport;
using IProjection = global::Mapsui.Projections.IProjection;
using ScaleBarWidget = global::Mapsui.Widgets.ScaleBar.ScaleBarWidget;
using TileLayer = global::Mapsui.Tiling.Layers.TileLayer;
using WKTReader = NetTopologySuite.IO.WKTReader;
using GlobalSphericalMercator = BruTile.Predefined.GlobalSphericalMercator;
using ITileProvider = BruTile.ITileProvider;
using TileInfo = BruTile.TileInfo;
using TileSource = BruTile.TileSource;

namespace VL.Mapsui.Tests;

// Measured before phase 3 (docs/PLAN-NODES.md, "a map in another CRS"): what Mapsui 4.1.9 does when
// Map.CRS is not EPSG:3857. In the decompiled 4.1.9, Map.CRS is read in four places only: the FetchInfo
// handed to layers, ProjectingProvider, the WMS provider, and ScaleBarWidget (and MyLocationLayer). The
// renderer and the hit test take a Viewport, which has no CRS: they draw and pick in whatever units the
// features are in. Coordinates below are JGD2011 / Japan Plane Rectangular CS IX (EPSG:6677), metres
// from the zone's origin at 36N 139 50'E; Tokyo station is about (-5,900, -35,300).

/// <summary>
/// Mapsui on a map whose CRS is not Web Mercator, as the library behaves without any of our code.
/// </summary>
public class CrsMapFacts
{
    readonly ITestOutputHelper _out;
    public CrsMapFacts(ITestOutputHelper output) => _out = output;

    const string Zone9 = "EPSG:6677";

    static MemoryLayer Square(string wkt) => new()
    {
        Features = new[] { (IFeature)new GeometryFeature(new WKTReader().Read(wkt)) { ["name"] = "block" } },
        Style = new VectorStyle { Fill = new Brush(MColor.Red), Outline = null },
        IsMapInfoLayer = true,
    };

    // A 1 km square around Tokyo station in zone IX metres, and a view of 2 km in 400 px (5 m a pixel).
    const string Block = "POLYGON((-6400 -35800, -5400 -35800, -5400 -34800, -6400 -34800, -6400 -35800))";
    static Viewport TokyoView() => new(-5900, -35300, 5, 0, 400, 400);

    [Fact]
    public void A_layer_in_grid_metres_is_drawn_where_its_numbers_say()
    {
        var map = new Map { CRS = Zone9 };
        map.Layers.Add(Square(Block));

        using var surface = SKSurface.Create(new SKImageInfo(400, 400));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(surface.Canvas, TokyoView(), map.Layers, map.Widgets, MColor.White);
        using var image = surface.Snapshot();
        using var bmp = SKBitmap.FromImage(image);

        // the square is 200 px wide, centred: inside at the centre and 90 px out, outside at 110 px out
        Assert.Equal(SKColors.Red, bmp.GetPixel(200, 200));
        Assert.Equal(SKColors.Red, bmp.GetPixel(290, 110));
        Assert.Equal(SKColors.White, bmp.GetPixel(310, 200));
        Assert.Equal(SKColors.White, bmp.GetPixel(200, 90));
    }

    [Fact]
    public void A_pick_in_grid_metres_finds_the_feature_and_hands_back_grid_metres()
    {
        var layers = new List<ILayer> { Square(Block) };
        var info = new MapRenderer().GetMapInfo(250, 150, TokyoView(), layers, 0);

        Assert.Equal("block", info.Feature?["name"]);
        // 50 px right and 50 px up of the centre at 5 m a pixel: the world position is the grid's own
        Assert.Equal(-5650, info.WorldPosition!.X, precision: 6);
        Assert.Equal(-35050, info.WorldPosition!.Y, precision: 6);
    }

    [Fact]
    public void The_map_hands_its_CRS_to_the_layers_it_refreshes()
    {
        var seen = new List<string?>();
        var layer = new Probe(seen);
        var map = new Map { CRS = Zone9 };
        map.Layers.Add(layer);
        map.Navigator.SetSize(400, 400);
        map.Navigator.CenterOnAndZoomTo(new MPoint(-5900, -35300), 5);

        map.RefreshData();

        Assert.Contains(Zone9, seen);
    }

    sealed class Probe : MemoryLayer, global::Mapsui.Fetcher.IAsyncDataFetcher
    {
        readonly List<string?> _seen;
        public Probe(List<string?> seen) => _seen = seen;
        public void RefreshData(FetchInfo fetchInfo) => _seen.Add(fetchInfo.CRS);
        public void AbortFetch() { }
        public void ClearCache() { }
    }

    [Fact]
    public void The_scale_bar_does_not_draw_on_a_grid_map_with_Mapsui_s_own_projection()
    {
        // ProjectionDefaults.Projection knows EPSG:4326 and EPSG:3857 and nothing else.
        var bar = new ScaleBarWidget(new Map { CRS = Zone9 });
        Assert.False(bar.CanProject());
        Assert.True(new ScaleBarWidget(new Map()).CanProject());
    }

    /// <summary>A projection that knows zone IX only well enough to say the view is at 35.68N.</summary>
    sealed class LatitudeOnly : IProjection
    {
        public (double X, double Y) Project(string fromCRS, string toCRS, double x, double y) => (139.77, 35.68);
        public bool IsProjectionSupported(string? fromCRS, string? toCRS) => fromCRS != null && toCRS != null;
        public void Project(string fromCRS, string toCRS, MPoint point) => throw new NotSupportedException();
        public void Project(string fromCRS, string toCRS, MRect rect) => throw new NotSupportedException();
        public void Project(string fromCRS, string toCRS, IFeature feature) => throw new NotSupportedException();
        public void Project(string fromCRS, string toCRS, IEnumerable<IFeature> features) => throw new NotSupportedException();
    }

    [Fact]
    public void Given_a_projection_the_scale_bar_still_applies_Mercators_cos_latitude()
    {
        // In a plane rectangular zone a map metre is a ground metre (scale factor 0.9999 at the origin),
        // so at 1 m a pixel a 100 m bar is 100 px long. ScaleBarWidget multiplies the resolution by
        // cos(latitude), the correction for Web Mercator only: here it draws 100 m as 123 px.
        var bar = new ScaleBarWidget(new Map { CRS = Zone9 }, new LatitudeOnly()) { MaxWidth = 200 };
        var view = new Viewport(-5900, -35300, 1, 0, 400, 400);

        var (length, text, _, _) = bar.GetScaleBarLengthAndText(view);
        _out.WriteLine($"{text} as {length:F1} px at 1 m a pixel");

        Assert.Equal("100 m", text);
        Assert.Equal(100 / Math.Cos(35.68 * Math.PI / 180), length, precision: 1);   // 123.1, not 100
    }

    sealed class Counting : ITileProvider
    {
        public int Requests;
        public Task<byte[]?> GetTileAsync(TileInfo tileInfo)
        {
            Interlocked.Increment(ref Requests);
            return Task.FromResult<byte[]?>(TileFolderFacts.Solid(SKColors.Green));
        }
    }

    [Fact]
    public void A_Web_Mercator_tile_layer_on_a_grid_map_fetches_tiles_for_the_wrong_place()
    {
        // TileLayer ignores FetchInfo.CRS: zone IX's numbers near Tokyo, read as Web Mercator metres,
        // are a few dozen km south-west of 0N 0E - tiles of the Gulf of Guinea, fetched and drawn.
        var provider = new Counting();
        var layer = new TileLayer(new TileSource(provider, new GlobalSphericalMercator()));
        var view = TokyoView();
        layer.RefreshData(new FetchInfo(new MSection(view.ToExtent(), view.Resolution), Zone9));

        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 5000 && (provider.Requests == 0 || layer.Busy)) Thread.Sleep(20);
        _out.WriteLine($"{provider.Requests} tiles requested");

        Assert.True(provider.Requests > 0);
    }
}
