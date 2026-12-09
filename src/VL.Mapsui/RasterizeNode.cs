using System;
using VL.Core.Import;

using ILayer = global::Mapsui.Layers.ILayer;
using IStyle = global::Mapsui.Styles.IStyle;
using MapRenderer = global::Mapsui.Rendering.Skia.MapRenderer;
using RasterizingTileLayer = global::Mapsui.Tiling.Layers.RasterizingTileLayer;
using TileLayer = global::Mapsui.Tiling.Layers.TileLayer;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser. The reasoning lives here.
//
// docs/PLAN-NODES.md 2.15: many features drawn once into pictures, for speed. A node between a layer
// and the Map rather than a switch on FeatureLayer: it works on any layer (Geometry, FeatureLayer,
// Graticule), a patch adds or removes it without touching the layer's pins, and it is Mapsui's own
// shape - RasterizingTileLayer wraps a layer.
//
// Measured before choosing (RasterizingFacts, 2026-12-06): 20,000 polygons at 1280 x 720 cost about
// 160 ms a frame drawn directly, 0.5 ms as tiles, the same pixels at a slippy level. Of Mapsui's two,
// the TILE one: it draws on fetch workers, keeps each zoom level crisp, pans into tiles already drawn,
// and keeps the old tiles on screen until new data is drawn. RasterizingLayer (one picture of the
// view, drawn a second after the map stops) shows a stale picture while panning.
//
// What the wrapper does not see by itself, and this node tells it: a new style, opacity or Enabled
// on the source. Mapsui redraws on the source's DataChanged only (A_new_style_on_the_source_is_not_
// seen_without_a_data_change), so a change of any of the three raises it. Every style node of this
// package returns a new object only when a value changed, so comparing by reference redraws once per
// change, not per frame.
//
// The rasterizer is handed in. Left out, Mapsui uses DefaultRendererFactory, which throws until some
// MapRenderer has been constructed in the process - on a fetch worker, swallowed: no tiles, nothing
// said (With_no_rasterizer_given_the_default_factory_is_used).
//
// A pick goes through to the source's features (A_pick_on_a_rasterized_layer_finds_the_source_feature).
//
// Rebuilt only when the source layer itself is another object. The old wrapper is disposed, but stays
// subscribed to the old source's DataChanged (Mapsui subscribes a lambda and never removes it) - one
// per source, the same lifetime as the source.

/// <summary>
/// Draws a layer once into tiles, so a map with many features moves smoothly.
/// </summary>
/// <remarks>
/// For data that changes now and then, not every frame: each change draws the tiles again.
/// Pick still finds the features underneath.
/// </remarks>
[ProcessNode(Name = "Rasterize", Category = "Mapsui.Layers")]
public class RasterizeNode : IDisposable
{
    readonly MapRenderer _rasterizer = new();
    RasterizingTileLayer? _layer;
    ILayer? _source;
    IStyle? _style;
    double _sourceOpacity;
    bool _sourceEnabled;

    /// <summary>Wrappers built. It should settle at 1 per source layer.</summary>
    internal int LayersBuilt { get; private set; }

    /// <summary>How often the tiles were asked to be drawn again for a change the source did not announce.</summary>
    internal int Redraws { get; private set; }

    internal RasterizingTileLayer? Layer => _layer;

    /// <summary>
    /// Configures the rasterized layer.
    /// </summary>
    /// <param name="success">False when the layer is a tile layer already.</param>
    /// <param name="errorMessage">Why rasterizing is wrong here; empty otherwise.</param>
    /// <param name="layer">The layer to draw into tiles: Geometry, FeatureLayer, Graticule.</param>
    /// <param name="opacity">0 is invisible, 1 is opaque.</param>
    /// <param name="name">The layer's name, as LayerInfo reports it. Pick reports the source's.</param>
    /// <param name="enabled">Hides the layer while off, without rebuilding it.</param>
    /// <returns>The layer, for a Map's Layers, or nothing while no layer is connected.</returns>
    public ILayer? Update(
        out bool success,
        out string errorMessage,
        ILayer? layer = null,
        float opacity = 1f,
        string name = "Rasterize",
        bool enabled = true)
    {
        if (layer is null)
        {
            Release();
            Outcome.Set(null, out success, out errorMessage);
            return null;
        }

        if (!ReferenceEquals(layer, _source))
        {
            Release();
            _layer = new RasterizingTileLayer(layer, _rasterizer);
            _source = layer;
            _style = layer.Style;
            _sourceOpacity = layer.Opacity;
            _sourceEnabled = layer.Enabled;
            LayersBuilt++;
        }
        else if (!ReferenceEquals(layer.Style, _style) || layer.Opacity != _sourceOpacity || layer.Enabled != _sourceEnabled)
        {
            _style = layer.Style;
            _sourceOpacity = layer.Opacity;
            _sourceEnabled = layer.Enabled;
            // The wrapper listens to its source, so this is how it hears of a change it cannot see.
            layer.DataHasChanged();
            Redraws++;
        }

        var tiles = _layer!;
        tiles.Name = name;
        tiles.Opacity = Math.Clamp(opacity, 0f, 1f);
        tiles.Enabled = enabled && layer.Enabled;

        // A tile layer is drawn, but into tiles twice over for nothing: a misuse worth naming.
        // Off (here or at the source) is not a failure, and "drawing" or "drawn" was a reading only.
        Outcome.Set(layer is TileLayer ? $"'{layer.Name}' is a tile layer already" : null,
            out success, out errorMessage);
        return tiles;
    }

    void Release()
    {
        _layer?.Dispose();
        _layer = null;
        _source = null;
        _style = null;
    }

    /// <summary>Releases the tiles.</summary>
    public void Dispose() => Release();
}
