using System;
using System.Globalization;
using VL.Core.Import;

using IStyle = global::Mapsui.Styles.IStyle;
using ThemeStyle = global::Mapsui.Styles.Thematics.ThemeStyle;
using GradientTheme = global::Mapsui.Styles.Thematics.GradientTheme;
using ColorBlend = global::Mapsui.Styles.Thematics.ColorBlend;
using Color4 = Stride.Core.Mathematics.Color4;
using MapsuiFeature = global::Mapsui.IFeature;
using PointFeature = global::Mapsui.Layers.PointFeature;
using IAttributesTable = NetTopologySuite.Features.IAttributesTable;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// The same shape as GeometryTheme and for the same reason: a theme is a function and a function is
// opaque, but FeatureLayer has to warn about features this style cannot draw, and it cannot call the
// function to find out - so the inputs are carried alongside as properties.
//
// The dispatch guards run in the factory, once, rather than per feature: an empty attribute name, an
// unwired pin or mismatched style kinds each produce a theme that draws nothing at all, and the
// per-feature closure only ever handles the case that varies per feature - whether ITS attribute
// reads as a number.

/// <summary>
/// The style StyleByValue builds: two styles blended by a numeric attribute.
/// </summary>
public sealed class ValueTheme : ThemeStyle
{
    /// <summary>How many distinct interpolated styles exist between the two ends. See the node's remarks.</summary>
    internal const int Steps = 64;

    internal ValueTheme(string attribute, double min, double max, IStyle? minStyle, IStyle? maxStyle, Color4[]? colors = null)
        : base(MakeDispatch(attribute, min, max, minStyle, maxStyle, colors))
    {
        Attribute = attribute;
        Min = min;
        Max = max;
        MinStyle = minStyle;
        MaxStyle = maxStyle;
        Colors = colors ?? Array.Empty<Color4>();
    }

    /// <summary>The attribute whose value picks the style.</summary>
    public string Attribute { get; }

    /// <summary>The value drawn with Min Style; smaller values are drawn the same.</summary>
    public double Min { get; }

    /// <summary>The value drawn with Max Style; larger values are drawn the same.</summary>
    public double Max { get; }

    /// <summary>What the low end of the range is drawn with.</summary>
    public IStyle? MinStyle { get; }

    /// <summary>What the high end of the range is drawn with.</summary>
    public IStyle? MaxStyle { get; }

    /// <summary>The fill colours from Min to Max, or none when the fill blends between the two styles.</summary>
    public Color4[] Colors { get; }

    static Func<MapsuiFeature, IStyle> MakeDispatch(string attribute, double min, double max, IStyle? minStyle, IStyle? maxStyle, Color4[]? colors)
    {
        // Theme-level refusals, decided once. Draw nothing; FeatureLayer's Status names the reason.
        if (string.IsNullOrWhiteSpace(attribute)
            || minStyle is null
            || maxStyle is null
            || minStyle.GetType() != maxStyle.GetType())
            return _ => null!;

        // A range of one value has one style. Mapsui's own Fraction() would divide zero by zero
        // here and the NaN comes out as a transparent colour - invisible features with every pin
        // wired, which is the silent failure this package exists to refuse.
        if (!(max > min))
            return feature => (TryRead(feature, attribute, out _) ? minStyle : null)!;

        var inner = new GradientTheme(attribute, min, max, minStyle, maxStyle);

        // Colors (2026-12-05, docs/PLAN-NODES.md 2.1): two or more give the fill a ramp, evenly
        // spaced from Min to Max, through Mapsui's own FillColorBlend (rendered in ColorRampTests).
        // Line colour and width still blend between the two styles.
        if (colors is { Length: >= 2 })
        {
            var positions = new double[colors.Length];
            for (int i = 0; i < colors.Length; i++) positions[i] = (double)i / (colors.Length - 1);
            inner.FillColorBlend = new ColorBlend(Array.ConvertAll(colors, global::VL.Mapsui.Colors.ToMapsui), positions);
        }
        var cache = new IStyle?[Steps];

        return feature =>
        {
            if (!TryRead(feature, attribute, out var value)) return null!;

            var fraction = (value - min) / (max - min);
            if (fraction < 0) fraction = 0;
            else if (fraction > 1) fraction = 1;
            var step = (int)Math.Round(fraction * (Steps - 1));

            // The probe is a fresh throwaway feature carrying an already-parsed double, so the
            // inner theme's Convert.ToDouble can never throw mid-render whatever the real
            // feature's attribute held. Built at most once per step; a benign race rebuilds one.
            if (cache[step] is { } cached) return cached;
            var probe = new PointFeature(0, 0);
            probe[attribute] = min + step * (max - min) / (Steps - 1);
            return (cache[step] = inner.GetStyle(probe))!;
        };
    }

    /// <summary>The feature-side read: present, convertible, finite.</summary>
    static bool TryRead(MapsuiFeature feature, string attribute, out double value)
    {
        object? raw;
        try { raw = feature[attribute]; }
        catch { value = 0; return false; }   // an indexer that throws for a missing key means absent
        return TryRead(raw, out value);
    }

    /// <summary>
    /// Whether a raw attribute value counts as numeric here: numbers and numeric strings
    /// (invariant culture) do, everything else is "not drawn" rather than 0 or an exception.
    /// </summary>
    internal static bool TryRead(object? raw, out double value)
    {
        value = 0;
        if (raw is null) return false;
        try { value = Convert.ToDouble(raw, CultureInfo.InvariantCulture); }
        catch { return false; }
        return double.IsFinite(value);
    }

    /// <summary>Whether this theme can draw a feature with the given attributes — what <c>Status</c> asks.</summary>
    internal bool CanStyle(IAttributesTable? attributes)
        => attributes is not null
        && attributes.Exists(Attribute)
        && TryRead(attributes[Attribute], out _);

    /// <summary>A theme-level reason nothing at all will be drawn, or null when the theme is usable.</summary>
    internal string? Refusal()
    {
        if (string.IsNullOrWhiteSpace(Attribute)) return "its Attribute pin is empty";
        if (MinStyle is null && MaxStyle is null) return "its Min Style and Max Style pins are unwired";
        if (MinStyle is null) return "its Min Style pin is unwired";
        if (MaxStyle is null) return "its Max Style pin is unwired";
        if (MinStyle.GetType() != MaxStyle.GetType())
            return $"Min Style is a {MinStyle.GetType().Name} and Max Style is a {MaxStyle.GetType().Name}, and they must be the same kind";
        return null;
    }
}
