using System;
using System.Collections.Generic;
using System.Linq;
using SkiaSharp;
using Stride.Core.Mathematics;
using VL.Core.Import;

using IStyle = global::Mapsui.Styles.IStyle;
using MapsuiVectorStyle = global::Mapsui.Styles.VectorStyle;
using StyleCollection = global::Mapsui.Styles.StyleCollection;
using Brush = global::Mapsui.Styles.Brush;
using Pen = global::Mapsui.Styles.Pen;
using PenStyle = global::Mapsui.Styles.PenStyle;
using PenStrokeCap = global::Mapsui.Styles.PenStrokeCap;
using StrokeJoin = global::Mapsui.Styles.StrokeJoin;
using MapsuiColor = global::Mapsui.Styles.Color;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// A style is a value, and this node is still stateful - for a different reason than the layers are.
// It hands out the same object while its inputs are unchanged, because a style's IDENTITY matters
// downstream twice over:
// - a layer treats a new style as a change and rebuilds, so a fresh instance per frame would rebuild
//   the feature layer sixty times a second - the failure this package was rebuilt to undo, wearing a
//   colour picker;
// - Mapsui caches rendered geometry per style object: IFeature.RenderedGeometry is an
//   IDictionary<IStyle, object>. A new style per frame means a new key every frame, on every feature.
// So the rule "anything holding a resource is a process node" gains a second clause here: or
// anything whose identity is compared downstream. Nothing is held open; the object simply has to be
// the same object.
//
// The defaults are deliberately visible without configuration - a translucent red fill with a solid
// outline shows up on any basemap, which is what a first patch needs.
//
// Line Dash, Line Cap, Line Join (2026-12-05, docs/PLAN-NODES.md 2.2), each rendered first in
// PenRenderingFacts. Cap and Join take SkiaSharp's enums, the ones VL.Skia's Stroke node shows, so
// the IOBox is the one a vvvv user already knows; they map one to one onto Mapsui's. The dash is in
// LINE WIDTHS, measured, not guessed: Mapsui multiplies the array by the width, as MapLibre's
// line-dasharray does - so a pattern keeps its look when the width changes. Defaults are Mapsui's
// own (Butt, Round - measured, solid), so a patch that wires none of them draws what it drew before.

/// <summary>
/// Styles lines and polygons: fill colour, line colour, width, dash, caps and joins.
/// </summary>
[ProcessNode(Name = "VectorStyle", Category = "Mapsui.Styles")]
public class VectorStyleNode
{
    MapsuiVectorStyle? _style;
    Color4 _fill;
    Color4 _line;
    float _lineWidth = -1f;
    float[] _dash = Array.Empty<float>();
    SKStrokeCap _cap;
    SKStrokeJoin _join;

    /// <summary>Styles built by this node. It should reach 1 and stay there.</summary>
    internal int StylesBuilt { get; private set; }

    /// <summary>
    /// Configures the style.
    /// </summary>
    /// <param name="fillColor">The polygon fill. Unconnected gives a translucent red.</param>
    /// <param name="lineColor">Lines and polygon outlines. Unconnected gives red.</param>
    /// <param name="lineWidth">Line width in pixels.</param>
    /// <param name="lineDash">Dash and gap lengths, in line widths. Empty draws a solid line.</param>
    /// <param name="lineCap">How a line's ends are drawn.</param>
    /// <param name="lineJoin">How a line's corners are drawn.</param>
    /// <returns>A style for a layer, or for StyleByGeometry's Line and Polygon pins.</returns>
    public IStyle Update(
        Color4? fillColor = null,
        Color4? lineColor = null,
        float lineWidth = 2f,
        IEnumerable<float>? lineDash = null,
        SKStrokeCap lineCap = SKStrokeCap.Butt,
        SKStrokeJoin lineJoin = SKStrokeJoin.Round)
    {
        // A Color4 is not a compile-time constant either, so the default cannot sit in the
        // signature - the same rule as the cache folder, one type along.
        var fill = fillColor ?? new Color4(1f, 0.2f, 0.1f, 0.35f);
        var line = lineColor ?? new Color4(1f, 0.2f, 0.1f, 0.9f);

        var dash = lineDash?.ToArray() ?? Array.Empty<float>();
        if (_style is null || fill != _fill || line != _line || lineWidth != _lineWidth
            || lineCap != _cap || lineJoin != _join || !dash.AsSpan().SequenceEqual(_dash))
        {
            _style = new MapsuiVectorStyle
            {
                Fill = new Brush(Colors.ToMapsui(fill)),
                Outline = MakePen(line, lineWidth, dash, lineCap, lineJoin),
                Line = MakePen(line, lineWidth, dash, lineCap, lineJoin),
            };
            _fill = fill;
            _line = line;
            _lineWidth = lineWidth;
            _dash = dash;
            _cap = lineCap;
            _join = lineJoin;
            StylesBuilt++;
        }

        return _style;
    }

    // A dash needs at least one positive length; anything else (empty, all zero, negative) is solid
    // rather than an invisible line, which is what Skia would draw for an all-zero interval array.
    internal static Pen MakePen(Color4 color, float width, float[] dash, SKStrokeCap cap, SKStrokeJoin join)
    {
        var pen = new Pen(Colors.ToMapsui(color), width)
        {
            PenStrokeCap = cap switch { SKStrokeCap.Round => PenStrokeCap.Round, SKStrokeCap.Square => PenStrokeCap.Square, _ => PenStrokeCap.Butt },
            StrokeJoin = join switch { SKStrokeJoin.Round => StrokeJoin.Round, SKStrokeJoin.Bevel => StrokeJoin.Bevel, _ => StrokeJoin.Miter },
        };
        if (dash.Length > 0 && dash.All(d => d >= 0 && float.IsFinite(d)) && dash.Any(d => d > 0))
        {
            pen.PenStyle = PenStyle.UserDefined;
            pen.DashArray = dash.Length % 2 == 0 ? dash : dash.Concat(dash).ToArray();   // an odd list repeats, as in SVG
        }
        return pen;
    }
}
