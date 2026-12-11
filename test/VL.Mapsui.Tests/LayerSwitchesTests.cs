using System;
using System.IO;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using Xunit;

using ILayer = global::Mapsui.Layers.ILayer;
using VLPath = VL.Lib.IO.Path;

namespace VL.Mapsui.Tests;

// Opacity, Name and Enabled on every layer node, one node at a time (2026-12-09, PinCoverageTests):
// set, then CHANGED on the same node, then switched off - each read back on the layer. A fetching
// layer (rule 2) gives no layer at all when off and says so; the others keep theirs, hidden. No
// network: building a tile layer issues no request, and the caches are off.
public class LayerSwitchesTests
{
    delegate (ILayer? Layer, string Status) Switches(float opacity, string name, bool enabled);

    static readonly TileDiskCache NoDisk = TileCache.Off(Path.GetTempPath());
    static readonly GeometryFactory LonLat = new(new PrecisionModel(), 4326);

    static Feature[] OnePoint() =>
        [new Feature(LonLat.CreatePoint(new Coordinate(139.7, 35.6)), new AttributesTable { { "ID", 1 } })];

    static string Help()
    {
        var dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "VL.Mapsui.nuspec"))) dir = Path.GetDirectoryName(dir);
        return Path.Combine(dir!, "help", "VL.Mapsui");
    }

    // One node instance per case, so the second and third call act on the layer the first built.
    static (Switches Node, bool Fetches) Make(string node)
    {
        switch (node)
        {
            case "FeatureLayer":
            {
                var n = new FeatureLayerNode(); var f = OnePoint();
                return ((o, s, e) => (n.Update(out _, out _, out var st, f, null, o, s, e), st), false);
            }
            case "Geometry":
            {
                var n = new GeometryLayerNode(); var g = new Geometry[] { LonLat.CreatePoint(new Coordinate(139.7, 35.6)) };
                return ((o, s, e) => (n.Update(out _, out _, out var st, g, opacity: o, name: s, enabled: e), st), false);
            }
            case "Graticule":
            {
                var n = new GraticuleNode();
                return ((o, s, e) => (n.Update(out _, out _, out _, out var st, opacity: o, name: s, enabled: e), st), false);
            }
            case "ImageLayer":
            {
                var n = new ImageLayerNode(); var png = SkiaSharp.SKImage.FromEncodedData(File.ReadAllBytes(Path.Combine(Help(), "plan.png")));
                var box = LonLat.ToGeometry(new Envelope(0, 10, 0, 10));
                return ((o, s, e) => (n.Update(out _, out var st, png, box, o, s, e), st), false);
            }
            case "MovingPoints":
            {
                var n = new MovingPointsNode(() => 0); var f = OnePoint();
                return ((o, s, e) => (n.Update(out _, out var st, f, opacity: o, name: s, enabled: e), st), false);
            }
            case "Rasterize":
            {
                var n = new RasterizeNode(); var source = new FeatureLayerNode().Update(out _, out _, out _, OnePoint());
                return ((o, s, e) => (n.Update(out _, out var st, source, o, s, e), st), false);
            }
            case "TileFolder":
            {
                var n = new TileFolderNode(); var folder = new VLPath(Path.Combine(Help(), "plan tiles"));
                return ((o, s, e) => (n.Update(out _, out _, out _, out var st, folder, "jpg", opacity: o, name: s, enabled: e), st), false);
            }
            case "OpenStreetMap":
            {
                var n = new OpenStreetMapLayerNode();
                return ((o, s, e) => (n.Update(out _, out _, out var st, o, s, NoDisk, e), st), true);
            }
            case "XYZ":
            {
                var n = new XyzTileLayerNode();
                return ((o, s, e) => (n.Update(out _, out _, out var st, "https://tiles.invalid/{z}/{x}/{y}.png", opacity: o, name: s, cache: NoDisk, enabled: e), st), true);
            }
            case "TMS":
            {
                var n = new TmsTileLayerNode();
                return ((o, s, e) => (n.Update(out _, out _, out var st, "https://tiles.invalid/{z}/{x}/{y}.png", opacity: o, name: s, cache: NoDisk, enabled: e), st), true);
            }
            case "WMS":
            {
                var n = new WmsLayerNode();
                return ((o, s, e) => (n.Update(out _, out _, out var st, "https://wms.invalid/wms", "roads", opacity: o, name: s, cache: NoDisk, enabled: e), st), true);
            }
        }
        throw new ArgumentException(node);
    }

    public static readonly string[] Nodes = ["FeatureLayer", "Geometry", "Graticule", "ImageLayer", "MovingPoints", "Rasterize", "TileFolder", "OpenStreetMap", "XYZ", "TMS", "WMS"];

    // The pins this file covers, for PinCoverageTests and PinSensitivityTests.
    public static IEnumerable<string> Pins() => Nodes.SelectMany(n => new[] { $"{n}.opacity", $"{n}.name", $"{n}.enabled" });

    public static IEnumerable<object[]> AllNodes() => Nodes.Select(n => new object[] { n });

    [Theory]
    [MemberData(nameof(AllNodes))]
    public void Opacity_Name_and_Enabled_reach_the_layer(string node)
    {
        var (update, fetches) = Make(node);

        var (first, firstStatus) = update(1f, "First", true);
        Assert.True(first is not null, $"{node} gave no layer: {firstStatus}");
        Assert.Equal(1.0, first!.Opacity, precision: 3);
        Assert.Equal("First", first.Name);
        Assert.True(first.Enabled);

        // Changed on the same node: the new values reach a layer, not only the first build.
        var (changed, _) = update(0.4f, "Changed", true);
        Assert.NotNull(changed);
        Assert.Equal(0.4, changed!.Opacity, precision: 3);
        Assert.Equal("Changed", changed.Name);

        var (off, offStatus) = update(0.4f, "Changed", false);
        if (fetches)
        {
            Assert.Null(off);
            Assert.Equal("", offStatus);   // off is no failure
        }
        else
        {
            Assert.NotNull(off);
            Assert.False(off!.Enabled, $"{node} switched off still draws");
        }

        // And on again draws again.
        var (again, _) = update(0.4f, "Changed", true);
        Assert.True(again is not null && again.Enabled, $"{node} did not come back on");
    }
}
