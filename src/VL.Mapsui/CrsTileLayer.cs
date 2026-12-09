using System.Collections.Generic;
using System.Linq;

using FetchInfo = global::Mapsui.Layers.FetchInfo;
using IAsyncDataFetcher = global::Mapsui.Fetcher.IAsyncDataFetcher;
using IFeature = global::Mapsui.IFeature;
using ITileSource = BruTile.ITileSource;
using MRect = global::Mapsui.MRect;
using TileLayer = global::Mapsui.Tiling.Layers.TileLayer;

namespace VL.Mapsui;

// A tile layer that fetches and draws only on a map in its own CRS (phase 3, 2026-12-06).
//
// Mapsui's TileLayer ignores the CRS the map hands it in FetchInfo: on a map in Japan's plane
// rectangular zone IX it fetched Web Mercator tiles of the Gulf of Guinea and drew them
// (CrsMapFacts). This one reads FetchInfo.CRS - the map's own word, with no frame of delay - and
// fetches nothing on another map, and draws nothing it already holds. The node says why in Error Message.
//
// TileLayer.RefreshData is not virtual; Map calls it through IAsyncDataFetcher, which this class
// implements again, so the map's call lands here first.
sealed class CrsTileLayer : TileLayer, IAsyncDataFetcher
{
    readonly string _crs;
    bool _offMap;

    /// <param name="crs">The CRS the tiles are cut in, as Mapsui writes it: "EPSG:3857".</param>
    internal CrsTileLayer(ITileSource source, string crs) : base(source) => _crs = crs;

    /// <summary>True after a map in another CRS asked for tiles.</summary>
    internal bool OffMap => _offMap;

    public new void RefreshData(FetchInfo fetchInfo)
    {
        // A FetchInfo with no CRS is from a caller that does not say; it is taken as ours, as before.
        _offMap = fetchInfo.CRS is { } crs && !string.Equals(crs, _crs, System.StringComparison.OrdinalIgnoreCase);
        if (_offMap) return;
        base.RefreshData(fetchInfo);
    }

    public override IEnumerable<IFeature> GetFeatures(MRect extent, double resolution)
        => _offMap ? Enumerable.Empty<IFeature>() : base.GetFeatures(extent, resolution);
}
