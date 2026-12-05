using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BruTile;
using BruTile.Predefined;
using BruTile.Wmsc;
using Xunit;

namespace VL.Mapsui.Tests;

// Checked before wrapping (docs/PLAN-NODES.md 2.6). The WMS node asks a server for one GetMap per
// 256 px tile, as Leaflet's tileLayer.wms and OpenLayers' TileWMS do, through BruTile's WmscRequest
// over the same Web Mercator schema the XYZ layer uses. What has to be right is the BBOX: the tile's
// extent in metres, west,south,east,north, whatever the schema's row direction.

/// <summary>
/// BruTile's WmscRequest asks for a tile's own extent in EPSG:3857.
/// </summary>
public class WmsTileFacts
{
    const double Half = 20037508.342789244;   // half the Web Mercator world, metres

    static Dictionary<string, string> Query(Uri uri) => uri.Query.TrimStart('?').Split('&')
        .Select(p => p.Split('=', 2)).ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]));

    static double[] Bbox(Uri uri) => Query(uri)["BBOX"].Split(',')
        .Select(s => double.Parse(s, CultureInfo.InvariantCulture)).ToArray();

    static Uri TileUri(int col, int row, int level, string version = "1.1.1")
    {
        var schema = new GlobalSphericalMercator("image/png", YAxis.OSM, minZoomLevel: 0, maxZoomLevel: 19);
        var request = new WmscRequest("https://wms.example/service", schema, new[] { "a", "b" }, version: version,
            customParameters: new Dictionary<string, string> { ["TRANSPARENT"] = "TRUE" });
        return request.GetUri(new TileInfo { Index = new TileIndex(col, row, level) });
    }

    [Fact]
    public void The_north_west_tile_at_zoom_1_is_the_north_west_quarter_of_the_world()
    {
        // OSM rows count from the top, so row 0 is the northern half.
        var b = Bbox(TileUri(0, 0, 1));

        Assert.Equal(-Half, b[0], 0);
        Assert.Equal(0, b[1], 0);
        Assert.Equal(0, b[2], 0);
        Assert.Equal(Half, b[3], 0);
    }

    [Fact]
    public void The_request_names_the_map_the_server_must_draw()
    {
        var q = Query(TileUri(0, 0, 1));

        Assert.Equal("GetMap", q["REQUEST"]);
        Assert.Equal("WMS", q["SERVICE"]);
        Assert.Equal("1.1.1", q["VERSION"]);
        Assert.Equal("EPSG:3857", q["SRS"]);      // 1.1.1 says SRS, 1.3.0 says CRS
        Assert.Equal("image/png", q["FORMAT"]);
        Assert.Equal("256", q["WIDTH"]);
        Assert.Equal("a,b", q["LAYERS"]);
        Assert.Equal("TRUE", q["TRANSPARENT"]);
    }
}
