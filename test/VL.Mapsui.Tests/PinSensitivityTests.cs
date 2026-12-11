using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mapsui;
using Mapsui.Layers;
using Mapsui.Nts;
using Mapsui.Rendering.Skia;
using Mapsui.Styles;
using Mapsui.Tiling.Layers;
using NetTopologySuite.Geometries;
using SkiaSharp;
using Stride.Core.Mathematics;
using VL.Lib.Animation;
using VL.Lib.Mathematics;
using Xunit;

using BruTile;
using BruTile.Web;
using NtsFeature = NetTopologySuite.Features.Feature;
using AttributesTable = NetTopologySuite.Features.AttributesTable;
using VLPath = VL.Lib.IO.Path;
using WKTReader = NetTopologySuite.IO.WKTReader;

namespace VL.Mapsui.Tests;

// Every input pin, changed from its default to another value, must change what comes out: the
// picture, the view, an Error Message or an output value (2026-12-09, PinCoverageTests). A pin wired to
// nothing inside the node - read but never applied - fails here. It does NOT say the change is the
// right one; the node's own test file does that. Each observation builds fresh nodes, so one case
// cannot leak into the next. No network: tile layers are read back by the URL they would ask for.
public class PinSensitivityTests
{
    // ---- what a user can see -------------------------------------------------------------------

    static string Hash(SKBitmap b) => Convert.ToHexString(SHA1.HashData(b.Bytes))[..12];

    static string Picture(Viewport viewport, params ILayer[] layers)
    {
        using var surface = SKSurface.Create(new SKImageInfo((int)viewport.Width, (int)viewport.Height));
        surface.Canvas.Clear(SKColors.White);
        new MapRenderer().Render(surface.Canvas, viewport, layers.ToList(),
            new List<global::Mapsui.Widgets.IWidget>(), global::Mapsui.Styles.Color.White);
        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);
        return Hash(bitmap);
    }

    // 400 x 400 px, one metre a pixel, centred on 0,0 (Web Mercator metres).
    static readonly Viewport Near = new(0, 0, 1, 0, 400, 400);
    static readonly Viewport World = new(0, 0, 20037508.34 * 2 / 400, 0, 400, 400);

    static string Look(ILayer? layer, Viewport? viewport = null) =>
        layer is null ? "no layer" : Picture(viewport ?? Near, layer);

    static string LookStyle(IStyle? style, params IFeature[] features) =>
        Look(new MemoryLayer { Features = features, Style = style });

    static GeometryFeature F(string wkt, string? attribute = null, object? value = null)
    {
        var f = new GeometryFeature { Geometry = new WKTReader().Read(wkt) };
        if (attribute is not null) f[attribute] = value;
        return f;
    }

    // A point, a line with a corner and a polygon, in metres.
    static IFeature[] Scene() =>
    [
        F("POINT (100 -100)"),
        F("LINESTRING (20 -150, 20 100, 150 100)"),
        F("POLYGON ((-150 -50, -50 -50, -50 50, -150 50, -150 -50))"),
    ];

    static IStyle Red() => new VectorStyleNode().Update(fillColor: new Color4(1, 0, 0, 1), lineColor: new Color4(1, 0, 0, 1));
    static IStyle Blue() => new VectorStyleNode().Update(fillColor: new Color4(0, 0, 1, 1), lineColor: new Color4(0, 0, 1, 1));
    static IStyle Green() => new VectorStyleNode().Update(fillColor: new Color4(0, 1, 0, 1), lineColor: new Color4(0, 1, 0, 1));

    // ---- data in longitude and latitude, as a patch hands it in ---------------------------------

    static readonly GeometryFactory LonLat = new(new PrecisionModel(), 4326);

    // 0.001 degrees is about 111 m, so these lie inside Near.
    static Polygon Box(double w, double s, double e, double n) =>
        (Polygon)LonLat.ToGeometry(new Envelope(w, e, s, n));

    static NtsFeature Nts(Geometry g, object? id = null) =>
        new(g, id is null ? new AttributesTable() : new AttributesTable { { "ID", id } });

    static string Help(params string[] parts)
    {
        var dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "VL.Mapsui.nuspec"))) dir = Path.GetDirectoryName(dir);
        return Path.Combine([dir!, "help", "VL.Mapsui", .. parts]);
    }

    static string Plan => Help("plan.png");
    static string Tile => Directory.GetFiles(Help("plan tiles"), "*.jpg", SearchOption.AllDirectories).First();
    // as ImageReader hands it out: decoded once, one reference per file
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SkiaSharp.SKImage> Pictures = new();
    static SkiaSharp.SKImage Picture(string file) => Pictures.GetOrAdd(file, f => SkiaSharp.SKImage.FromEncodedData(File.ReadAllBytes(f)));

    // ---- the view -------------------------------------------------------------------------------

    sealed class Clock { public double T; }

    static Map NewMap(double lon = 0, double lat = 0)
    {
        var map = new MapNode().Update(out _, out _, initialCenterLongitude: lon, initialCenterLatitude: lat);
        map.Navigator.SetSize(400, 400);
        return Nav.Drawn(map);
    }

    static string View(Map map)
    {
        var v = map.Navigator.Viewport;
        return $"{v.CenterX:F1}, {v.CenterY:F1} at {v.Resolution:G6}";
    }

    static string Widgets(Map map) => string.Join("; ", map.Widgets.Select(w =>
        $"{w.GetType().Name} {w.HorizontalAlignment}/{w.VerticalAlignment} {w.Enabled} " +
        ((w as global::Mapsui.Widgets.ScaleBar.ScaleBarWidget)?.UnitConverter?.GetType().Name ?? "")));

    static string Uri(ILayer? layer)
    {
        var source = (layer as TileLayer)?.TileSource as HttpTileSource;
        return source is null ? "no source" : source.GetUri(new TileInfo { Index = new TileIndex(1, 0, 1) }).ToString();
    }

    static string Credit(ILayer? layer) => (layer as TileLayer)?.Attribution?.Text ?? "no credit";

    static readonly TileDiskCache NoDisk = TileCache.Off(Path.GetTempPath());

    // A cache in a folder of its own, deleted by the caller's using.
    sealed class TempCache : IDisposable
    {
        public readonly string Folder = Path.Combine(Path.GetTempPath(), "vl-mapsui-pins-" + Guid.NewGuid().ToString("N")[..8]);
        public readonly TileDiskCache Cache;
        public TempCache() => Cache = new TileCacheNode().Update(out _, out _, out _, out _, out _, new VLPath(Folder))!;
        public void Dispose() { if (Directory.Exists(Folder)) Directory.Delete(Folder, true); }
    }

    // ---- the cases ------------------------------------------------------------------------------

    // observe(false) is the pin at its default (or a base value), observe(true) the pin changed.
    internal static Func<bool, string>? Case(string pin)
    {
        var red = new Color4(1, 0, 0, 1);
        var a = Box(-0.001, -0.001, 0.0005, 0.0005);
        var b = Box(0, 0, 0.0015, 0.0015);

        switch (pin)
        {
            // Styles, drawn over the same scene.
            case "VectorStyle.fillColor": return c => LookStyle(new VectorStyleNode().Update(fillColor: c ? red : null), Scene());
            case "VectorStyle.lineColor": return c => LookStyle(new VectorStyleNode().Update(lineColor: c ? red : null), Scene());
            case "VectorStyle.lineWidth": return c => LookStyle(new VectorStyleNode().Update(lineWidth: c ? 10 : 2), Scene());
            case "VectorStyle.lineDash": return c => LookStyle(new VectorStyleNode().Update(lineDash: c ? new[] { 2f, 2f } : null), Scene());
            case "VectorStyle.lineCap": return c => LookStyle(new VectorStyleNode().Update(lineWidth: 12, lineCap: c ? SKStrokeCap.Square : SKStrokeCap.Butt), Scene());
            case "VectorStyle.lineJoin": return c => LookStyle(new VectorStyleNode().Update(lineWidth: 20, lineJoin: c ? SKStrokeJoin.Bevel : SKStrokeJoin.Round), Scene());

            case "SymbolStyle.shape": return c => LookStyle(new SymbolStyleNode().Update(shape: c ? SymbolShape.Rectangle : SymbolShape.Ellipse), Scene());
            case "SymbolStyle.scale": return c => LookStyle(new SymbolStyleNode().Update(scale: c ? 2 : 1), Scene());
            case "SymbolStyle.fillColor": return c => LookStyle(new SymbolStyleNode().Update(fillColor: c ? red : null), Scene());
            case "SymbolStyle.outlineColor": return c => LookStyle(new SymbolStyleNode().Update(outlineColor: c ? red : null), Scene());

            case "SymbolStyle (Image).image": return c => LookStyle(new ImageSymbolStyleNode().Update(c ? Picture(Tile) : Picture(Plan), scale: 0.1f), Scene());
            case "SymbolStyle (Image).scale": return c => LookStyle(new ImageSymbolStyleNode().Update(Picture(Plan), scale: c ? 0.2f : 0.1f), Scene());
            case "SymbolStyle (Image).rotation": return c => LookStyle(new ImageSymbolStyleNode().Update(Picture(Plan), scale: 0.1f, rotation: c ? 0.125f : 0), Scene());
            case "SymbolStyle (Image).anchor": return c => LookStyle(new ImageSymbolStyleNode().Update(Picture(Plan), scale: 0.1f, anchor: c ? RectangleAnchor.BottomCenter : RectangleAnchor.Center), Scene());

            case "LabelStyle.attribute": return c => Label(l => l.Update(attribute: c ? "name" : ""));
            case "LabelStyle.color": return c => Label(l => l.Update(attribute: "name", color: c ? red : null));
            case "LabelStyle.size": return c => Label(l => l.Update(attribute: "name", size: c ? 24 : 12));
            case "LabelStyle.haloColor": return c => Label(l => l.Update(attribute: "name", haloColor: c ? red : null));
            case "LabelStyle.haloWidth": return c => Label(l => l.Update(attribute: "name", haloColor: red, haloWidth: c ? 6 : 2));
            case "LabelStyle.backgroundColor": return c => Label(l => l.Update(attribute: "name", backgroundColor: c ? red : null));
            case "LabelStyle.offset": return c => Label(l => l.Update(attribute: "name", offset: c ? new Vector2(0, 30) : default));
            case "LabelStyle.style": return c => Label(l => l.Update(c ? new SymbolStyleNode().Update() : null, "name"));

            case "StyleByGeometry.point": return c => LookStyle(new StyleByGeometryNode().Update(c ? new SymbolStyleNode().Update() : null, Red(), Blue()), Scene());
            case "StyleByGeometry.line": return c => LookStyle(new StyleByGeometryNode().Update(new SymbolStyleNode().Update(), c ? Red() : null, Blue()), Scene());
            case "StyleByGeometry.polygon": return c => LookStyle(new StyleByGeometryNode().Update(new SymbolStyleNode().Update(), Red(), c ? Blue() : null), Scene());

            case "StyleByValue.attribute": return c => Choropleth(n => n.Update(c ? "v" : "w", 0, 100, Red(), Blue()));
            case "StyleByValue.min": return c => Choropleth(n => n.Update("v", c ? 50 : 0, 100, Red(), Blue()));
            case "StyleByValue.max": return c => Choropleth(n => n.Update("v", 0, c ? 200 : 100, Red(), Blue()));
            case "StyleByValue.minStyle": return c => Choropleth(n => n.Update("v", 0, 100, c ? Green() : Red(), Blue()));
            case "StyleByValue.maxStyle": return c => Choropleth(n => n.Update("v", 0, 100, Red(), c ? Green() : Blue()));
            case "StyleByValue.colors": return c => Choropleth(n => n.Update("v", 0, 100, Red(), Blue(), c ? new[] { new Color4(1, 1, 0, 1), new Color4(0, 0, 0, 1) } : null));

            // Layers, drawn.
            case "FeatureLayer.features": return c => Look(new FeatureLayerNode().Update(out _, out _, out _, new[] { Nts(c ? b : a) }));
            case "FeatureLayer.style": return c => Look(new FeatureLayerNode().Update(out _, out _, out _, new[] { Nts(a) }, c ? Red() : null));

            case "Geometry.geometries": return c => Look(new GeometryLayerNode().Update(out _, out _, out _, new Geometry[] { c ? b : a }));
            case "Geometry.fillColor": return c => Look(new GeometryLayerNode().Update(out _, out _, out _, new Geometry[] { a }, fillColor: c ? red : null));
            case "Geometry.lineColor": return c => Look(new GeometryLayerNode().Update(out _, out _, out _, new Geometry[] { a }, lineColor: c ? red : null));
            case "Geometry.lineWidth": return c => Look(new GeometryLayerNode().Update(out _, out _, out _, new Geometry[] { a }, lineWidth: c ? 10 : 2));
            case "Geometry.pointSize": return c => Look(new GeometryLayerNode().Update(out _, out _, out _, new Geometry[] { new global::NetTopologySuite.Geometries.Point(0, 0) }, pointSize: c ? 8 : 0));

            case "Graticule.degreesSpacing": return c => Look(new GraticuleNode().Update(out _, out _, out _, out _, degreesSpacing: c ? 10 : 0), World);
            case "Graticule.showLabels": return c => Look(new GraticuleNode().Update(out _, out _, out _, out _, degreesSpacing: 30, showLabels: !c), World);
            case "Graticule.lineColor": return c => Look(new GraticuleNode().Update(out _, out _, out _, out _, degreesSpacing: 30, lineColor: c ? red : null), World);
            case "Graticule.lineWidth": return c => Look(new GraticuleNode().Update(out _, out _, out _, out _, degreesSpacing: 30, lineWidth: c ? 4 : 1), World);

            case "ImageLayer.image": return c => Look(new ImageLayerNode().Update(out _, out _, Picture(c ? Tile : Plan), a));
            case "ImageLayer.bounds": return c => Look(new ImageLayerNode().Update(out _, out _, Picture(Plan), c ? b : a));

            case "MovingPoints.features": return c => Moved(features: c ? 0.001 : 0);
            case "MovingPoints.key": return c => Moved(key: c ? "nothing here" : "ID");
            case "MovingPoints.duration": return c => Moved(duration: c ? 4 : 2);
            case "MovingPoints.transition": return c => Moved(transition: c ? TweenerTransition.Sine : TweenerTransition.Linear);
            case "MovingPoints.mode": return c => Moved(transition: TweenerTransition.Cubic, mode: c ? TweenerMode.Out : TweenerMode.In);
            case "MovingPoints.style": return c => Look(new MovingPointsNode(() => 0).Update(out _, out _, new[] { Nts(LonLat.CreatePoint(new Coordinate(0, 0)), 1) }, style: c ? new SymbolStyleNode().Update(scale: 2) : null));

            case "Rasterize.layer": return c =>
            {
                var source = new FeatureLayerNode().Update(out _, out _, out _, new[] { Nts(c ? b : a) });
                return ((new RasterizeNode().Update(out _, out _, source) as RasterizingTileLayer)?.SourceLayer.Extent)?.ToString() ?? "no layer";
            };

            case "TileFolder.folder": return c => { new TileFolderNode().Update(out _, out _, out _, out var s, new VLPath(c ? Help() : Help("plan tiles")), "jpg"); return s; };
            case "TileFolder.format": return c => { new TileFolderNode().Update(out _, out _, out _, out var s, new VLPath(Help("plan tiles")), c ? "png" : "jpg"); return s; };
            case "TileFolder.tms": return c => ((new TileFolderNode().Update(out _, out _, out _, out _, new VLPath(Help("plan tiles")), "jpg", tms: c) as TileLayer)?.TileSource.Schema.YAxis.ToString()) ?? "no layer";
            case "TileFolder.attribution": return c => Credit(new TileFolderNode().Update(out _, out _, out _, out _, new VLPath(Help("plan tiles")), "jpg", attribution: c ? "the plan's author" : ""));

            case "OpenStreetMap.cache": return c => CacheOf(cache => new OpenStreetMapLayerNode().Update(out _, out _, out _, cache: cache, enabled: true), c);

            case "XYZ.urlTemplate": return c => Uri(new XyzTileLayerNode().Update(out _, out _, out _, c ? "https://b.invalid/{z}/{x}/{y}.png" : "https://a.invalid/{z}/{x}/{y}.png", cache: NoDisk, enabled: true));
            case "XYZ.attribution": return c => Credit(new XyzTileLayerNode().Update(out _, out _, out _, "https://a.invalid/{z}/{x}/{y}.png", c ? "someone" : "", cache: NoDisk, enabled: true));
            case "XYZ.cache": return c => CacheOf(cache => new XyzTileLayerNode().Update(out _, out _, out _, "https://a.invalid/{z}/{x}/{y}.png", cache: cache, enabled: true), c);

            case "TMS.urlTemplate": return c => Uri(new TmsTileLayerNode().Update(out _, out _, out _, c ? "https://b.invalid/{z}/{x}/{y}.png" : "https://a.invalid/{z}/{x}/{y}.png", cache: NoDisk, enabled: true));
            case "TMS.attribution": return c => Credit(new TmsTileLayerNode().Update(out _, out _, out _, "https://a.invalid/{z}/{x}/{y}.png", c ? "someone" : "", cache: NoDisk, enabled: true));
            case "TMS.cache": return c => CacheOf(cache => new TmsTileLayerNode().Update(out _, out _, out _, "https://a.invalid/{z}/{x}/{y}.png", cache: cache, enabled: true), c);

            case "WMS.url": return c => Uri(Wms(url: c ? "https://b.invalid/wms" : "https://a.invalid/wms"));
            case "WMS.layers": return c => Uri(Wms(layers: c ? "rivers" : "roads"));
            case "WMS.styles": return c => Uri(Wms(styles: c ? "dark" : ""));
            case "WMS.transparent": return c => Uri(Wms(transparent: c));
            case "WMS.attribution": return c => Credit(Wms(attribution: c ? "someone" : ""));
            case "WMS.cache": return c => CacheOf(cache => new WmsLayerNode().Update(out _, out _, out _, "https://a.invalid/wms", "roads", cache: cache, enabled: true), c);

            // The map.
            case "Map.layers": return c => { var m = new MapNode().Update(out _, out var s, layers: c ? new[] { new MemoryLayer("one") } : null); return $"{m.Layers.Count} {s}"; };
            case "Map.initialCenterLongitude": return c => View(Sized(new MapNode().Update(out _, out _, initialCenterLongitude: c ? 10 : 0)));
            case "Map.initialCenterLatitude": return c => View(Sized(new MapNode().Update(out _, out _, initialCenterLatitude: c ? 10 : 0)));
            case "Map.initialZoomLevel": return c => View(Sized(new MapNode().Update(out _, out _, initialZoomLevel: c ? 5 : 12)));
            case "Map.srid": return c => { var m = new MapNode().Update(out _, out var s, srid: c ? 6677 : 3857); return $"{m.CRS} {s}"; };
            case "Map.minZoomLevel": return c => View(Sized(new MapNode().Update(out _, out _, minZoomLevel: c ? 14 : 0)));
            case "Map.maxZoomLevel": return c => View(Sized(new MapNode().Update(out _, out _, maxZoomLevel: c ? 10 : 0)));
            case "Map.maxBounds": return c => View(Sized(new MapNode().Update(out _, out _, initialCenterLongitude: 0, maxBounds: c ? Box(100, 10, 101, 11) : null)));

            // The Navigate nodes: the view after the action. A `map` case hands the node another map
            // and looks at the first: the node moves the map it is given and no other.
            case "CenterOn.map": return c => Acted(c, m => new CenterOnNode(() => 0).Update(m, 10, 10, trigger: true));
            case "CenterOn.longitude": return c => Glide(clk => { var n = new CenterOnNode(() => clk.T); return (m, t) => n.Update(m, c ? 20 : 10, 10, 2, trigger: t); });
            case "CenterOn.latitude": return c => Glide(clk => { var n = new CenterOnNode(() => clk.T); return (m, t) => n.Update(m, 10, c ? 20 : 10, 2, trigger: t); });
            case "CenterOn.duration": return c => Glide(clk => { var n = new CenterOnNode(() => clk.T); return (m, t) => n.Update(m, 10, 10, c ? 0 : 2, trigger: t); });
            case "CenterOn.transition": return c => Glide(clk => { var n = new CenterOnNode(() => clk.T); return (m, t) => n.Update(m, 10, 10, 2, c ? TweenerTransition.Linear : TweenerTransition.Sine, trigger: t); });
            case "CenterOn.mode": return c => Glide(clk => { var n = new CenterOnNode(() => clk.T); return (m, t) => n.Update(m, 10, 10, 2, TweenerTransition.Cubic, c ? TweenerMode.Out : TweenerMode.In, trigger: t); });
            case "CenterOn.trigger": return c => { var m = NewMap(); new CenterOnNode(() => 0).Update(m, 10, 10, trigger: c); return View(m); };

            case "ZoomToLevel.map": return c => Acted(c, m => new ZoomToLevelNode(() => 0).Update(m, 5, trigger: true));
            case "ZoomToLevel.zoomLevel": return c => Glide(clk => { var n = new ZoomToLevelNode(() => clk.T); return (m, t) => n.Update(m, c ? 3 : 6, 2, trigger: t); });
            case "ZoomToLevel.duration": return c => Glide(clk => { var n = new ZoomToLevelNode(() => clk.T); return (m, t) => n.Update(m, 5, c ? 0 : 2, trigger: t); });
            case "ZoomToLevel.transition": return c => Glide(clk => { var n = new ZoomToLevelNode(() => clk.T); return (m, t) => n.Update(m, 5, 2, c ? TweenerTransition.Linear : TweenerTransition.Sine, trigger: t); });
            case "ZoomToLevel.mode": return c => Glide(clk => { var n = new ZoomToLevelNode(() => clk.T); return (m, t) => n.Update(m, 5, 2, TweenerTransition.Cubic, c ? TweenerMode.Out : TweenerMode.In, trigger: t); });
            case "ZoomToLevel.trigger": return c => { var m = NewMap(); new ZoomToLevelNode(() => 0).Update(m, 5, trigger: c); return View(m); };

            case "FlyTo.map": return c => Acted(c, m => { var clk = new Clock(); var n = new FlyToNode(() => clk.T); n.Update(m, out _, 10, 10, 5, trigger: true); clk.T = 60; return n.Update(m, out _, 10, 10, 5); });
            case "FlyTo.longitude": return c => Glide(clk => { var n = new FlyToNode(() => clk.T); return (m, t) => n.Update(m, out _, c ? 20 : 10, 10, 5, 2, trigger: t); });
            case "FlyTo.latitude": return c => Glide(clk => { var n = new FlyToNode(() => clk.T); return (m, t) => n.Update(m, out _, 10, c ? 20 : 10, 5, 2, trigger: t); });
            case "FlyTo.zoomLevel": return c => Glide(clk => { var n = new FlyToNode(() => clk.T); return (m, t) => n.Update(m, out _, 10, 10, c ? 8 : 5, 2, trigger: t); });
            case "FlyTo.duration": return c => Glide(clk => { var n = new FlyToNode(() => clk.T); return (m, t) => n.Update(m, out _, 10, 10, 5, c ? 4 : 2, trigger: t); });
            case "FlyTo.transition": return c => Glide(clk => { var n = new FlyToNode(() => clk.T); return (m, t) => n.Update(m, out _, 10, 10, 5, 2, c ? TweenerTransition.Linear : TweenerTransition.Sine, trigger: t); });
            case "FlyTo.mode": return c => Glide(clk => { var n = new FlyToNode(() => clk.T); return (m, t) => n.Update(m, out _, 10, 10, 5, 2, TweenerTransition.Cubic, c ? TweenerMode.Out : TweenerMode.In, trigger: t); });
            case "FlyTo.trigger": return c => { var m = NewMap(); var clk = new Clock(); var n = new FlyToNode(() => clk.T); n.Update(m, out _, 10, 10, 5, trigger: c); clk.T = 60; n.Update(m, out _, 10, 10, 5); return View(m); };

            case "ZoomIn.map": return c => Acted(c, m => new ZoomInNode().Update(m, true));
            case "ZoomIn.trigger": return c => { var m = NewMap(); new ZoomInNode().Update(m, c); return Settled(m); };
            case "ZoomOut.map": return c => Acted(c, m => new ZoomOutNode().Update(m, true));
            case "ZoomOut.trigger": return c => { var m = NewMap(); new ZoomOutNode().Update(m, c); return Settled(m); };

            case "ZoomToLayer.map": return c => Acted(c, m => new ZoomToLayerNode().Update(m, Data(a), trigger: true));
            case "ZoomToLayer.layer": return c => { var m = NewMap(); new ZoomToLayerNode().Update(m, Data(c ? b : a), trigger: true); return View(m); };
            case "ZoomToLayer.margin": return c => { var m = NewMap(); new ZoomToLayerNode().Update(m, Data(a), c ? 1 : 0.1f, true); return View(m); };
            case "ZoomToLayer.trigger": return c => { var m = NewMap(); new ZoomToLayerNode().Update(m, Data(a), trigger: c); return View(m); };

            case "ZoomToLayers.map": return c => Acted(c, m => { m.Layers.Add(Data(a)); new ZoomToLayersNode().Update(m, trigger: true); return m; });
            case "ZoomToLayers.margin": return c => { var m = NewMap(); m.Layers.Add(Data(a)); new ZoomToLayersNode().Update(m, c ? 1 : 0.1f, true); return View(m); };
            case "ZoomToLayers.trigger": return c => { var m = NewMap(); m.Layers.Add(Data(a)); new ZoomToLayersNode().Update(m, trigger: c); return View(m); };

            case "Drag.map": return c => Acted(c, m => { var d = new DragNode(); d.Update(m, new Vector2(100, 100), true); return d.Update(m, new Vector2(150, 100), true); });
            case "Drag.position": return c => { var m = NewMap(); var d = new DragNode(); d.Update(m, new Vector2(100, 100), true); d.Update(m, new Vector2(c ? 150 : 100, 100), true); return View(m); };
            case "Drag.dragging": return c => { var m = NewMap(); var d = new DragNode(); d.Update(m, new Vector2(100, 100), c); d.Update(m, new Vector2(150, 100), c); return View(m); };

            case "DragBetween.map": return c => Acted(c, m => NavigateNodes.DragBetween(m, new Vector2(150, 100), new Vector2(100, 100)));
            case "DragBetween.position": return c => View(NavigateNodes.DragBetween(NewMap(), new Vector2(c ? 150 : 100, 100), new Vector2(100, 100)));
            case "DragBetween.previousPosition": return c => View(NavigateNodes.DragBetween(NewMap(), new Vector2(100, 100), new Vector2(c ? 150 : 100, 100)));

            case "ZoomByWheel.map": return c => Acted(c, m => NavigateNodes.ZoomByWheel(m, new Vector2(200, 200), 1), settle: true);
            case "ZoomByWheel.wheelDelta": return c => Settled(NavigateNodes.ZoomByWheel(NewMap(), new Vector2(200, 200), c ? 1 : 0));
            case "ZoomByWheel.notchSize": return c => Settled(NavigateNodes.ZoomByWheel(NewMap(), new Vector2(200, 200), 0.4f, c ? 0.2f : 1));
            case "ZoomByWheel.position": return c => Settled(NavigateNodes.ZoomByWheel(NewMap(), c ? new Vector2(0, 0) : new Vector2(200, 200), 1));

            case "Click.map": return c => Press(c ? NewMap() : WithButtons(), new Vector2(30, 30), true);
            case "Click.position": return c => Press(WithButtons(), c ? new Vector2(300, 300) : new Vector2(30, 30), true);
            case "Click.pressed": return c => Press(WithButtons(), new Vector2(30, 30), c);

            // Reading the map.
            case "Pick.map": return c => Picked(c ? NewMap() : WithData(a), new Vector2(200, 200));
            case "Pick.position": return c => Picked(WithData(a), c ? new Vector2(5, 5) : new Vector2(200, 200));
            case "ScreenToWorld.map": return c => { ProjectNodes.ScreenToWorld(NewMap(c ? 10 : 0), out var lon, out var lat, new Vector2(100, 100)); return $"{lon:F6} {lat:F6}"; };
            case "ScreenToWorld.position": return c => { ProjectNodes.ScreenToWorld(NewMap(), out var lon, out var lat, new Vector2(c ? 300 : 100, 100)); return $"{lon:F6} {lat:F6}"; };
            case "WorldToScreen.map": return c => { ProjectNodes.WorldToScreen(NewMap(c ? 0.001 : 0), out var p, 0, 0); return p.ToString(); };
            case "WorldToScreen.longitude": return c => { ProjectNodes.WorldToScreen(NewMap(), out var p, c ? 0.001 : 0, 0); return p.ToString(); };
            case "WorldToScreen.latitude": return c => { ProjectNodes.WorldToScreen(NewMap(), out var p, 0, c ? 0.001 : 0); return p.ToString(); };
            case "ViewportInfo.map": return c => { MapInfoNodes.ViewportInfo(NewMap(c ? 10 : 0), out var lon, out var lat, out var res, out var w, out var h); return $"{lon:F4} {lat:F4} {res:G6} {w} {h}"; };
            case "LayerInfo.map": return c => { MapInfoNodes.LayerInfo(c ? WithData(a) : NewMap(), out var n, out _, out var names); return $"{n} {names}"; };

            // Widgets.
            case "ScaleBar.map": return c => { var m = NewMap(); new ScaleBarWidgetNode().Update(c ? m : null); return Widgets(m); };
            case "ScaleBar.units": return c => { var m = NewMap(); new ScaleBarWidgetNode().Update(m, c ? ScaleBarUnits.Imperial : ScaleBarUnits.Metric); return Widgets(m); };
            case "ScaleBar.corner": return c => { var m = NewMap(); new ScaleBarWidgetNode().Update(m, corner: c ? WidgetCorner.TopRight : WidgetCorner.BottomLeft); return Widgets(m); };
            case "ScaleBar.enabled": return c => { var m = NewMap(); new ScaleBarWidgetNode().Update(m, enabled: !c); return Widgets(m); };
            case "ZoomButtons.map": return c => { var m = NewMap(); new ZoomButtonsWidgetNode().Update(c ? m : null); return Widgets(m); };
            case "ZoomButtons.corner": return c => { var m = NewMap(); new ZoomButtonsWidgetNode().Update(m, c ? WidgetCorner.TopLeft : WidgetCorner.TopRight); return Widgets(m); };
            case "ZoomButtons.enabled": return c => { var m = NewMap(); new ZoomButtonsWidgetNode().Update(m, enabled: !c); return Widgets(m); };

            // The cache node, the Skia layer, the visible range.
            case "TileCache.folder": return c =>
            {
                using var one = new TempCache(); using var two = new TempCache();
                new TileCacheNode().Update(out _, out _, out var s, out _, out _, new VLPath(c ? two.Folder : one.Folder));
                return s.Replace(one.Folder, "THE FOLDER").Replace(two.Folder, "ANOTHER FOLDER");
            };
            case "TileCache.enabled": return c =>
            {
                using var one = new TempCache();
                return new TileCacheNode().Update(out _, out _, out _, out _, out _, new VLPath(one.Folder), !c).IsOn.ToString();
            };

            case "ToSkiaLayer.map": return c => (new ToSkiaLayerNode().Update(c ? NewMap() : null) as MapsuiLayer)?.Map is null ? "no map" : "a map";
            case "ToSkiaLayer.diagnostics": return c => ((MapsuiLayer)new ToSkiaLayerNode().Update(NewMap(), diagnostics: c)!).Diagnostics.ToString();
            case "ToSkiaLayer.interactive": return c => ((MapsuiLayer)new ToSkiaLayerNode().Update(NewMap(), interactive: !c)!).Interactive.ToString();

            case "VisibleRange.layer": return c => VisibleRangeNodes.VisibleRange(c ? new MemoryLayer() : null, out _, out _, 3, 9) is { } l ? $"{l.MinVisible:G6}..{l.MaxVisible:G6}" : "no layer";
            case "VisibleRange.fromZoom": return c => { var l = VisibleRangeNodes.VisibleRange(new MemoryLayer(), out _, out _, c ? 5 : 0, 30)!; return $"{l.MinVisible:G6}..{l.MaxVisible:G6}"; };
            case "VisibleRange.toZoom": return c => { var l = VisibleRangeNodes.VisibleRange(new MemoryLayer(), out _, out _, 0, c ? 10 : 30)!; return $"{l.MinVisible:G6}..{l.MaxVisible:G6}"; };
        }
        return null;
    }

    // ---- helpers for the cases ------------------------------------------------------------------

    static Map Sized(Map map) { map.Navigator.SetSize(400, 400); return Nav.Drawn(map); }

    static string Label(Func<LabelStyleNode, IStyle?> make) =>
        LookStyle(make(new LabelStyleNode()), F("POINT (0 0)", "name", "Hello"));

    static string Choropleth(Func<StyleByValueNode, IStyle?> make) => LookStyle(make(new StyleByValueNode()),
        F("POLYGON ((-150 -50, -50 -50, -50 50, -150 50, -150 -50))", "v", 0),
        F("POLYGON ((-40 -50, 40 -50, 40 50, -40 50, -40 -50))", "v", 50),
        F("POLYGON ((50 -50, 150 -50, 150 50, 50 50, 50 -50))", "v", 100));

    // The cache a tile layer's source holds, with the caches off and with one in a folder of its own:
    // since phase 4 neither is an error, so the source itself is asked (a FileCache or none).
    static string CacheOf(Func<TileDiskCache, ILayer?> run, bool withFolder)
    {
        using var temp = new TempCache();
        var source = (run(withFolder ? temp.Cache : NoDisk) as TileLayer)?.TileSource as BruTile.Web.HttpTileSource;
        return source?.PersistentCache?.GetType().Name ?? "no source";
    }

    static ILayer? Wms(string url = "https://a.invalid/wms", string layers = "roads", string styles = "", bool transparent = false, string attribution = "") =>
        new WmsLayerNode().Update(out _, out _, out _, url, layers, styles, transparent, attribution, cache: NoDisk, enabled: true);

    // A point given ID 1 at t = 0, moved 0.001 degrees at t = 1, looked at a quarter of 2 s later.
    static string Moved(double features = 0, string key = "ID", float duration = 2,
        TweenerTransition transition = TweenerTransition.Linear, TweenerMode mode = TweenerMode.InOut)
    {
        var clock = new Clock();
        var node = new MovingPointsNode(() => clock.T);
        NtsFeature At(double lon) => Nts(LonLat.CreatePoint(new Coordinate(lon, 0)), 1);
        node.Update(out _, out _, new[] { At(features) }, key, duration: duration, transition: transition, mode: mode);
        clock.T = 1;
        node.Update(out _, out _, new[] { At(features + 0.001) }, key, duration: duration, transition: transition, mode: mode);
        clock.T = 1.5;
        var layer = (MemoryLayer)node.Update(out _, out var status, new[] { At(features + 0.001) }, key, duration: duration, transition: transition, mode: mode)!;
        var xs = layer.Features.Cast<GeometryFeature>().Select(f => f.Geometry!.Coordinate.X.ToString("F2"));
        return string.Join(" ", xs) + " | " + status;
    }

    // One node, triggered at t = 0 and looked at at t = 0.5.
    static string Glide(Func<Clock, Action<Map, bool>> make)
    {
        var map = NewMap();
        var clock = new Clock();
        var frame = make(clock);
        frame(map, true);
        clock.T = 0.5;
        frame(map, false);
        return View(map);
    }

    static string Settled(Map map)
    {
        // Mapsui animates the wheel and the zoom buttons; run its animations to their end.
        var until = DateTime.Now.AddSeconds(2);
        while (map.Navigator.UpdateAnimations() && DateTime.Now < until) System.Threading.Thread.Sleep(10);
        return View(map);
    }

    // The node handed map B (changed) or map A: what A looks like afterwards.
    static string Acted(bool other, Func<Map, Map> act, bool settle = false)
    {
        var a = NewMap();
        var b = NewMap();
        act(other ? b : a);
        return settle ? Settled(a) : View(a);
    }

    static ILayer Data(Polygon box) => new FeatureLayerNode().Update(out _, out _, out _, new[] { Nts(box) })!;

    static Map WithData(Polygon box) { var m = NewMap(); m.Layers.Add(Data(box)); return m; }

    static Map WithButtons()
    {
        var m = NewMap();
        new ZoomButtonsWidgetNode().Update(m);
        // The renderer writes the envelope while drawing; nothing has drawn here (WidgetTests).
        m.Widgets.Single().Envelope = new MRect(10, 10, 60, 110);
        return m;
    }

    static string Press(Map map, Vector2 position, bool pressed)
    {
        new WidgetClickNode().Update(map, out var handled, position, pressed);
        return $"{handled} {Settled(map)}";
    }

    static string Picked(Map map, Vector2 position)
    {
        new PickNode().Update(map, out var hit, out var layer, out var features, out _, position);
        return $"{hit} {layer} {features.Count}";
    }

    // ---- the test -------------------------------------------------------------------------------

    // Every input pin but the switches LayerSwitchesTests holds; a pin with no case fails here.
    public static IEnumerable<string> Pins() => NodeScan.Nodes()
        .SelectMany(n => n.Inputs.Select(p => $"{n.Name}.{p.Name}"))
        .Distinct().Where(p => !LayerSwitchesTests.Pins().Contains(p));

    public static IEnumerable<object[]> AllPins() => Pins().Select(p => new object[] { p });

    [Theory]
    [MemberData(nameof(AllPins))]
    public void Changing_the_pin_changes_what_comes_out(string pin)
    {
        var observe = Case(pin) ?? throw new Xunit.Sdk.XunitException($"{pin}: no case in PinSensitivityTests - write one");
        var before = observe(false);
        var after = observe(true);
        Assert.True(before != after, $"{pin}: the same either way - {before}");
    }
}
