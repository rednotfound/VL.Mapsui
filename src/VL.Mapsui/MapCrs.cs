using System.Globalization;
using System.Runtime.CompilerServices;

using ILayer = global::Mapsui.Layers.ILayer;
using Map = global::Mapsui.Map;

namespace VL.Mapsui;

// Which CRS the map a layer is on draws in (PLAN-NODES phase 3, the small version agreed 2026-12-06).
//
// A layer node sits upstream of Map, and nothing is wired back from downstream in a patch, so the
// layer cannot be told by a pin. The Map tells the layers it holds instead, as Mapsui itself hands
// Map.CRS to its layers in FetchInfo (CrsMapFacts): MapNode assigns its SRID to each layer it is given,
// and a layer node reads it on its next frame. One frame late, which nobody sees.
//
// A layer that was never on a map is on a Web Mercator one: that is every map before phase 3, and
// what a layer node assumes on its first frame. A layer kept by a node must stay a layer while the
// node has input, even when nothing in it suits the map: a node returning no layer would leave the
// map, never hear its SRID again, and fall back to 3857 - and oscillate.
//
// Held weakly: the table must not keep a layer alive that its node has let go.
static class MapCrs
{
    internal const int WebMercator = 3857;

    sealed class Box { public int Srid = WebMercator; public int? BuiltFor; }
    static readonly ConditionalWeakTable<ILayer, Box> Of_ = new();

    /// <summary>Tells a layer which SRID the map it is on draws in.</summary>
    internal static void Assign(ILayer layer, int srid) => Of_.GetOrCreateValue(layer).Srid = srid;

    // A data layer says which SRID its features were last built for. A Map in another CRS frames its
    // layers (degrees cannot place it there), and must wait until they have caught up with its SRID:
    // the frame after a change, they still hold the old map's coordinates.

    /// <summary>A data layer's mark: its features are in this SRID's coordinates now.</summary>
    internal static void MarkBuilt(ILayer layer, int srid) => Of_.GetOrCreateValue(layer).BuiltFor = srid;

    /// <summary>The SRID a data layer's features were built for, or null for a layer that holds no data of ours.</summary>
    internal static int? BuiltFor(ILayer layer) => Of_.TryGetValue(layer, out var box) ? box.BuiltFor : null;

    /// <summary>The SRID of the map the layer is on, when a map has told it.</summary>
    /// <remarks>
    /// For a node that keeps the last SRID it heard (WMS): a layer it has just built, or none after
    /// Enabled was off, has not been told, and reading 3857 off it would build a layer for nothing.
    /// </remarks>
    internal static bool TryOf(ILayer? layer, out int srid)
    {
        srid = WebMercator;
        if (layer is null || !Of_.TryGetValue(layer, out var box)) return false;
        srid = box.Srid;
        return true;
    }

    /// <summary>The SRID of the map the layer is on; 3857 for a layer on no map yet.</summary>
    internal static int Of(ILayer? layer)
        => layer is not null && Of_.TryGetValue(layer, out var box) ? box.Srid : WebMercator;

    /// <summary>The SRID a Mapsui map draws in, read off its CRS ("EPSG:6677"); 3857 when it says nothing else.</summary>
    internal static int Of(Map? map)
    {
        var crs = map?.CRS;
        if (crs is not null && crs.StartsWith("EPSG:", System.StringComparison.OrdinalIgnoreCase)
            && int.TryParse(crs.Substring(5), NumberStyles.Integer, CultureInfo.InvariantCulture, out var srid))
            return srid;
        return WebMercator;
    }

    internal static bool IsWebMercator(int srid) => srid == WebMercator;

    /// <summary>A Web Mercator tile layer's Status on a map in another CRS, or null on a 3857 map.</summary>
    internal static string? OffMap(string kind, ILayer? layer)
        => layer is not null && Of(layer) is var srid && !IsWebMercator(srid)
            ? $"nothing drawn: {kind} tiles are cut in Web Mercator (EPSG:3857), and the map draws in {Code(srid)}"
            : null;

    internal static string Code(int srid) => "EPSG:" + srid.ToString(CultureInfo.InvariantCulture);
}
