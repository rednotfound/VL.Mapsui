using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BruTile;
using BruTile.Web;
using NetTopologySuite.Geometries;
using Xunit;

using Vector2 = Stride.Core.Mathematics.Vector2;
using Map = global::Mapsui.Map;
using MSection = global::Mapsui.MSection;
using ILayer = global::Mapsui.Layers.ILayer;
using FetchInfo = global::Mapsui.Layers.FetchInfo;
using MemoryLayer = global::Mapsui.Layers.MemoryLayer;
using GeometryFeature = global::Mapsui.Nts.GeometryFeature;
using Viewport = global::Mapsui.Viewport;
using ScaleBarWidget = global::Mapsui.Widgets.ScaleBar.ScaleBarWidget;
using NtsFeature = NetTopologySuite.Features.Feature;
using AttributesTable = NetTopologySuite.Features.AttributesTable;
using Mapsui.Extensions;

namespace VL.Mapsui.Tests;

// Map's SRID (phase 3's small version, agreed 2026-12-06): a map in another projected CRS draws
// geometry in that CRS as it is, refuses degrees, frames its layers, and every node that needs
// degrees or Web Mercator tiles says so instead of drawing the wrong place. Frame loops: layer nodes
// first, then Map, as a patch evaluates them - so a layer hears the map's SRID one frame late.

/// <summary>
/// A map whose SRID is not 3857.
/// </summary>
public class CrsMapTests
{
    const int Zone9 = 6677;   // JGD2011 / Japan Plane Rectangular CS IX; Tokyo station is about (-5900, -35300)

    static Geometry In(int srid, string wkt)
    {
        var g = new global::NetTopologySuite.IO.WKTReader().Read(wkt);
        g.SRID = srid;
        return g;
    }

    static Geometry Block() => In(Zone9, "POLYGON((-6400 -35800, -5400 -35800, -5400 -34800, -6400 -34800, -6400 -35800))");
    static NtsFeature Feature(Geometry g) => new(g, new AttributesTable { { "name", "block" } });

    static GeometryFeature[] Drawn(ILayer? layer) => ((MemoryLayer)layer!).Features.Cast<GeometryFeature>().ToArray();

    /// <summary>One frame: the layer node, then the map, then the map's first draw.</summary>
    sealed class Patch : IDisposable
    {
        public readonly FeatureLayerNode Layer = new();
        public readonly MapNode MapNode = new();
        public ILayer? Built;
        public string LayerStatus = "", MapStatus = "";
        public Map Map = null!;

        public Map Frame(IEnumerable<NtsFeature> features, int srid, params ILayer?[] more)
        {
            Built = Layer.Update(out _, out _, out LayerStatus, features);
            Map = MapNode.Update(out _, out MapStatus, new[] { Built }.Concat(more).Where(l => l is not null)!, srid: srid);
            if (!Map.HomeIsCalledOnce) Map.Navigator.SetSize(400, 400);
            return Nav.Drawn(Map);
        }

        public void Dispose() { Layer.Dispose(); MapNode.Dispose(); }
    }

    // ── The map ──────────────────────────────────────────────────────────────

    [Fact]
    public void A_map_in_zone_IX_draws_zone_IX_geometry_as_it_is()
    {
        using var p = new Patch();
        var features = new[] { Feature(Block()) };

        p.Frame(features, Zone9);
        p.Frame(features, Zone9);   // the layer has heard the SRID

        Assert.Equal("EPSG:6677", p.Map.CRS);
        var f = Assert.Single(Drawn(p.Built));
        Assert.Equal(-6400, f.Geometry!.EnvelopeInternal.MinX, 6);
        Assert.Equal(-35800, f.Geometry.EnvelopeInternal.MinY, 6);
        Assert.Equal("", p.LayerStatus);
    }

    [Fact]
    public void Degrees_on_a_zone_IX_map_are_left_off_and_named()
    {
        using var p = new Patch();
        var features = new[] { Feature(Block()), Feature(In(4326, "POINT(139.767 35.681)")) };

        p.Frame(features, Zone9);
        p.Frame(features, Zone9);

        Assert.Single(Drawn(p.Built));
        Assert.Equal("1 of 2 not drawn: longitude/latitude on a map in EPSG:6677", p.LayerStatus);
    }

    [Fact]
    public void Zone_IX_geometry_on_a_web_mercator_map_is_left_off_as_before()
    {
        using var p = new Patch();
        p.Frame(new[] { Feature(Block()) }, 3857);
        p.Frame(new[] { Feature(Block()) }, 3857);

        Assert.Empty(Drawn(p.Built));
        Assert.Equal("not drawn: EPSG:6677", p.LayerStatus);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4326)]
    [InlineData(6668)]   // JGD2011 geographic
    public void Degrees_and_no_code_are_refused_as_the_map_s_SRID(int srid)
    {
        using var p = new Patch();
        p.Frame(new[] { Feature(Block()) }, srid);

        Assert.Equal(srid == 0 ? "SRID 0 is not an EPSG code, not applied" : $"SRID {srid} is in degrees, not applied", p.MapStatus);
        Assert.Equal("EPSG:3857", p.Map.CRS);
    }

    [Fact]
    public void A_zone_IX_map_frames_its_layers_once_they_have_caught_up()
    {
        using var p = new Patch();
        var features = new[] { Feature(Block()) };

        // First frame: the layer was built before the map told it, so it holds nothing to frame,
        // and Home leaves the view where Mapsui put it.
        p.Frame(features, Zone9);
        Assert.Equal(0, p.Map.Navigator.Viewport.CenterX);

        // A map with nothing in its SRID waits, which is no failure of the map's; the layer says why.
        using (var empty = new Patch())
        {
            for (int frame = 0; frame < 3; frame++) empty.Frame(new[] { Feature(In(4326, "POINT(139.767 35.681)")) }, Zone9);
            Assert.Equal("", empty.MapStatus);
            Assert.Equal("not drawn: longitude/latitude on a map in EPSG:6677", empty.LayerStatus);
        }

        p.Frame(features, Zone9);
        p.Frame(features, Zone9);
        var v = p.Map.Navigator.Viewport;
        Assert.Equal(-5900, v.CenterX, 0);
        Assert.Equal(-35300, v.CenterY, 0);
        Assert.InRange(v.Resolution, 2.9, 3.1);   // 1 km and a 10% margin each side, 1.2 km, in 400 px
        Assert.Equal("", p.MapStatus);
    }

    [Fact]
    public void A_hundred_frames_on_a_zone_IX_map_build_one_layer_and_settle()
    {
        using var p = new Patch();
        var features = new[] { Feature(Block()) };   // the same objects, as a cached patch hands them

        for (int frame = 0; frame < 100; frame++) p.Frame(features, Zone9);

        Assert.Equal(1, p.Layer.LayersBuilt);
        Assert.Equal(1, p.Layer.FeatureSetsBuilt);   // the first, empty frame changed nothing; then once
        Assert.Equal(1, p.MapNode.MapsBuilt);
    }

    [Fact]
    public void Switching_the_SRID_back_draws_degrees_again_and_goes_home()
    {
        using var p = new Patch();
        var features = new[] { Feature(Block()), Feature(In(4326, "POINT(139.767 35.681)")) };
        for (int frame = 0; frame < 3; frame++) p.Frame(features, Zone9);

        for (int frame = 0; frame < 3; frame++) p.Frame(features, 3857);

        Assert.Equal("EPSG:3857", p.Map.CRS);
        var f = Assert.Single(Drawn(p.Built));
        Assert.True(f.Geometry!.Coordinate.X > 15_000_000);   // Tokyo in Web Mercator metres
        Assert.True(p.Map.Navigator.Viewport.CenterX > 15_000_000);   // the Initial Center, Tokyo
    }

    // ── Picking ──────────────────────────────────────────────────────────────

    [Fact]
    public void A_pick_on_a_zone_IX_map_hands_back_zone_IX_metres_labelled_so()
    {
        using var p = new Patch();
        var features = new[] { Feature(Block()) };
        for (int frame = 0; frame < 3; frame++) p.Frame(features, Zone9);

        var found = new PickNode().Update(p.Map, out var hit, out _, out _, out _, new Vector2(200, 200));

        Assert.True(hit);
        Assert.Equal(Zone9, found!.Geometry.SRID);
        Assert.Equal(-6400, found.Geometry.EnvelopeInternal.MinX, 6);
    }

    // ── Nodes that need degrees ──────────────────────────────────────────────

    [Fact]
    public void Degrees_out_of_a_zone_IX_map_are_NaN_and_CenterOn_does_nothing()
    {
        using var p = new Patch();
        var features = new[] { Feature(Block()) };
        for (int frame = 0; frame < 3; frame++) p.Frame(features, Zone9);

        ProjectNodes.ScreenToWorld(p.Map, out var world, new Vector2(200, 200));
        ProjectNodes.WorldToScreen(p.Map, out var at, new Coordinate(139.7, 35.7));
        MapInfoNodes.ViewportInfo(p.Map, out var center, out _, out _, out _);
        Assert.True(double.IsNaN(world.X) && double.IsNaN(world.Y) && double.IsNaN(center.X));
        Assert.True(float.IsNaN(at.X));

        var before = p.Map.Navigator.Viewport.CenterX;
        new CenterOnNode(() => 0).Update(p.Map, new Coordinate(139.7, 35.7), trigger: true);
        new FlyToNode(() => 0).Update(p.Map, out _, new Coordinate(139.7, 35.7), trigger: true);
        Assert.Equal(before, p.Map.Navigator.Viewport.CenterX);
    }

    [Fact]
    public void The_graticule_draws_nothing_on_a_zone_IX_map_and_says_why()
    {
        using var p = new Patch();
        using var grid = new GraticuleNode();
        var features = new[] { Feature(Block()) };
        string status = "";
        for (int frame = 0; frame < 3; frame++)
        {
            var g = grid.Update(out _, out _, out _, out status);
            p.Frame(features, Zone9, g);
        }

        var layer = p.Map.Layers.Single(l => l.Name == "Graticule");
        Assert.Empty(layer.GetFeatures(p.Map.Navigator.Viewport.ToExtent()!, p.Map.Navigator.Viewport.Resolution));
        Assert.Equal("not drawn: the map is in EPSG:6677, not EPSG:3857", status);
    }

    [Fact]
    public void The_scale_bar_on_a_zone_IX_map_is_one_metre_a_map_unit()
    {
        // Mapsui's own would not draw at all here, or with a projection would stretch by
        // cos(latitude) (CrsMapFacts). At 1 m a pixel a 100 m bar is 100 px.
        var map = new Map { CRS = "EPSG:6677" };
        new ScaleBarWidgetNode().Update(map);
        var bar = (ScaleBarWidget)map.Widgets.Single(w => w is ScaleBarWidget);
        bar.MaxWidth = 200;

        Assert.True(bar.CanProject());
        var (length, text, _, _) = bar.GetScaleBarLengthAndText(new Viewport(-5900, -35300, 1, 0, 400, 400));
        Assert.Equal("100 m", text);
        Assert.Equal(100, length, 3);
    }

    [Fact]
    public void The_scale_bar_on_a_web_mercator_map_is_Mapsui_s_as_before()
    {
        var map = new Map();
        new ScaleBarWidgetNode().Update(map);
        var bar = (ScaleBarWidget)map.Widgets.Single(w => w is ScaleBarWidget);
        bar.MaxWidth = 200;

        // Tokyo's latitude in Web Mercator metres: cos(35.68) stretches 100 m to 123 px at 1 m a pixel.
        var (length, text, _, _) = bar.GetScaleBarLengthAndText(new Viewport(15558802, 4256843, 1, 0, 400, 400));
        Assert.Equal("100 m", text);
        Assert.Equal(123.1, length, 1);
    }

    // ── Tile layers ──────────────────────────────────────────────────────────

    sealed class Counting : ITileProvider
    {
        public int Requests;
        public Task<byte[]?> GetTileAsync(TileInfo tileInfo)
        {
            Interlocked.Increment(ref Requests);
            return Task.FromResult<byte[]?>(TileFolderFacts.Solid(SkiaSharp.SKColors.Green));
        }
    }

    [Fact]
    public void A_web_mercator_tile_layer_fetches_nothing_on_a_zone_IX_map()
    {
        // The mechanism CrsMapFacts measured in Mapsui's own TileLayer: 7 tiles of the Gulf of Guinea.
        var provider = new Counting();
        var layer = new CrsTileLayer(new TileSource(provider, new BruTile.Predefined.GlobalSphericalMercator()), "EPSG:3857");
        var view = new Viewport(-5900, -35300, 5, 0, 400, 400);

        ((global::Mapsui.Fetcher.IAsyncDataFetcher)layer).RefreshData(new FetchInfo(new MSection(view.ToExtent(), 5), "EPSG:6677"));
        Thread.Sleep(300);

        Assert.Equal(0, provider.Requests);
        Assert.Empty(layer.GetFeatures(view.ToExtent(), 5));

        // The same layer on a Web Mercator map fetches, as Mapsui's does.
        ((global::Mapsui.Fetcher.IAsyncDataFetcher)layer).RefreshData(new FetchInfo(new MSection(view.ToExtent(), 5), "EPSG:3857"));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 5000 && provider.Requests == 0) Thread.Sleep(20);
        Assert.True(provider.Requests > 0);
    }

    static readonly TileDiskCache NoDisk = TileCache.Off(System.IO.Path.GetTempPath());   // one, as a TileCache node hands out

    [Fact]
    public void XYZ_on_a_zone_IX_map_says_why_it_draws_nothing()
    {
        using var p = new Patch();
        using var xyz = new XyzTileLayerNode();
        var features = new[] { Feature(Block()) };
        string status = "";
        for (int frame = 0; frame < 3; frame++)
        {
            var t = xyz.Update(out _, out _, out status, "https://tiles.example/{z}/{x}/{y}.png", enabled: true, cache: NoDisk);
            p.Frame(features, Zone9, t);
        }

        Assert.Equal("not drawn: XYZ tiles are EPSG:3857, the map EPSG:6677", status);
        Assert.IsType<CrsTileLayer>(p.Map.Layers.Single(l => l.Name == "XYZ"));
    }

    [Fact]
    public void WMS_on_a_zone_IX_map_asks_for_zone_IX_and_settles()
    {
        using var p = new Patch();
        using var wms = new WmsLayerNode();
        var features = new[] { Feature(Block()) };
        ILayer? w = null;
        string status = "";
        for (int frame = 0; frame < 100; frame++)
        {
            w = wms.Update(out _, out _, out status, "https://wms.example/service", "plan", enabled: true, cache: NoDisk);
            p.Frame(features, Zone9, w);
        }

        var source = (HttpTileSource)((global::Mapsui.Tiling.Layers.TileLayer)w!).TileSource;
        var url = source.GetUri(new TileInfo { Index = new TileIndex(0, 0, 1) }).ToString();
        Assert.Contains("&SRS=EPSG:6677", url);
        Assert.Equal(2, wms.LayersBuilt);   // once for 3857 on the first frame, once for 6677, then never
        Assert.Equal("", status);

        // Off and on again: one layer, for 6677 straight away - the node kept the SRID it heard.
        p.Frame(features, Zone9, wms.Update(out _, out _, out _, "https://wms.example/service", "plan", enabled: false, cache: NoDisk));
        for (int frame = 0; frame < 10; frame++)
            p.Frame(features, Zone9, wms.Update(out _, out _, out _, "https://wms.example/service", "plan", enabled: true, cache: NoDisk));
        Assert.Equal(3, wms.LayersBuilt);
    }
}
