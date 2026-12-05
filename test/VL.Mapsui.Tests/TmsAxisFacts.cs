using System.Linq;
using BruTile;
using BruTile.Predefined;
using BruTile.Web;
using Xunit;

namespace VL.Mapsui.Tests;

// Checked before wrapping (docs/PLAN-NODES.md 2.5). A TMS server counts tile rows from the bottom;
// BruTile does not read a {-y} placeholder (its BasicRequest replaces {x} {y} {z} {s} {k} {quadkey}
// only), but its schema can be built with YAxis.TMS, and then the row it puts into {y} is already
// the bottom-up one. The tile asserted here is the one LOOKED AT on 2026-12-05: IGN Argentina's
// z10 / x345 / TMS y 407 drew Tigre, San Isidro and Olivos, just north of Buenos Aires.

/// <summary>
/// BruTile's TMS axis puts the bottom-up row into {y}.
/// </summary>
public class TmsAxisFacts
{
    // Tigre, Buenos Aires province: lon -58.58, lat -34.43, in Web Mercator metres.
    static readonly (double X, double Y) Tigre = global::Mapsui.Projections.SphericalMercator.FromLonLat(-58.58, -34.43);

    static TileIndex TileAt(ITileSchema schema, int level)
    {
        var e = new Extent(Tigre.X - 1, Tigre.Y - 1, Tigre.X + 1, Tigre.Y + 1);
        return schema.GetTileInfos(e, level).Single().Index;
    }

    [Fact]
    public void The_same_place_is_row_616_from_the_top_and_407_from_the_bottom()
    {
        var osm = TileAt(new GlobalSphericalMercator(YAxis.OSM), 10);
        var tms = TileAt(new GlobalSphericalMercator(YAxis.TMS), 10);

        Assert.Equal((345, 616), (osm.Col, osm.Row));
        Assert.Equal((345, 407), (tms.Col, tms.Row));   // 1023 - 616
    }

    [Fact]
    public void The_bottom_up_row_is_what_the_template_receives()
    {
        var schema = new GlobalSphericalMercator(YAxis.TMS);
        var source = new HttpTileSource(schema, "https://tms.example/{z}/{x}/{y}.png");

        var uri = source.GetUri(new TileInfo { Index = TileAt(schema, 10) });

        Assert.Equal("https://tms.example/10/345/407.png", uri.ToString());
    }
}
