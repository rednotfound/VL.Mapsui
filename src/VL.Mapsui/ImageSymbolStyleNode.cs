using System;
using System.Collections.Concurrent;
using SkiaSharp;
using System.Globalization;
using System.IO;
using VL.Core.Import;
using VL.Lib.Mathematics;

using VLPath = VL.Lib.IO.Path;
using IStyle = global::Mapsui.Styles.IStyle;
using MapsuiSymbolStyle = global::Mapsui.Styles.SymbolStyle;
using BitmapRegistry = global::Mapsui.Styles.BitmapRegistry;
using Offset = global::Mapsui.Styles.Offset;

namespace VL.Mapsui;

// The /// text below is what vvvv shows on hover and in the NodeBrowser - user-facing, short, one
// sentence per line (a line break in the source is a line break in the tooltip). The reasoning
// lives here.
//
// docs/PLAN-NODES.md 2.3: a picture as a point marker - a pin, an icon, a logo. Measured first in
// ImageSymbolFacts: Mapsui 4.1.9 draws PNG/JPG bytes (and SVG text - in the test host only, below)
// registered in BitmapRegistry,
// centred, upright; scale and rotation apply; a relative SymbolOffset of (0, 0.5) puts the image's
// bottom edge on the point (y is up), which is what Anchor maps onto.
//
// WHO FREES THEM (docs/RULES.md rule 12). Two caches hold an image: BitmapRegistry (process-wide,
// by id) and each renderer's SymbolCache (by id, never evicted - decompiled). A new id per change
// would grow both for good, at the rate the patch changes the image - per frame, if it animates. So
// an image is registered once per FILE VERSION, under the key "VL.Mapsui:" + full path + last write
// time, through Mapsui's own key lookup: switching between two files reuses their two ids, and the
// memory is bounded by the distinct files a session shows. Nothing is unregistered, because another
// node may hold the same id; that is the price of the bound.
//
// The file is read in Update only when the path or its write time changes. Checking the write
// time is one stat call a frame; it is what lets an icon edited on disk show up without a restart.
// A path that is a folder - which is what an EMPTY Path IOBox produces (CLAUDE.md rule 8) - or a
// missing file draws nothing and says so on Error Message.
//
// SVG IS REFUSED, and only because of the host (seen in vvvv 2026-12-05): Mapsui's SvgHelper calls
// a constructor of ExCSS 4.2, vvvv 7.4 ships ExCSS 4.0.5 in its own folder, and that one is loaded -
// MissingMethodException inside the renderer on every frame. The test host loads 4.2.3, so no test
// here can see it. Until the SVG goes another way (vvvv's own SVG reader, rasterized), Error Message says
// so and nothing is registered: a style that throws in the renderer would break the whole map.
//
// A process node for the style's identity, like every style node here, and for the file read.

/// <summary>
/// Styles points with a picture: a PNG or JPG file.
/// </summary>
/// <remarks>
/// Anchor says which point of the picture sits on the feature: BottomCenter for a map pin.
/// </remarks>
[ProcessNode(Name = "SymbolStyle (Image)", Category = "Mapsui.Styles")]
public class ImageSymbolStyleNode
{
    MapsuiSymbolStyle? _style;
    string _key = "";
    float _scale = float.NaN;
    float _rotation = float.NaN;
    RectangleAnchor _anchor;
    string? _error;

    /// <summary>Styles built by this node. It should reach 1 and stay there.</summary>
    internal int StylesBuilt { get; private set; }

    /// <summary>Files this node has read.</summary>
    internal int FilesRead { get; private set; }

    /// <summary>
    /// Configures the style.
    /// </summary>
    /// <param name="success">False while a connected Path cannot be drawn.</param>
    /// <param name="errorMessage">Why the picture is not drawn; empty when it is or no Path is connected. PNG or JPG.</param>
    /// <param name="path">A PNG or JPG file.</param>
    /// <param name="scale">1 draws the picture at its own size in pixels.</param>
    /// <param name="rotation">Clockwise, in degrees.</param>
    /// <param name="anchor">The point of the picture placed on the feature.</param>
    /// <returns>A style for a layer, or for StyleByGeometry's Point pin.</returns>
    public IStyle Update(
        out bool success,
        out string errorMessage,
        VLPath? path = null,
        float scale = 1f,
        float rotation = 0f,
        RectangleAnchor anchor = RectangleAnchor.Center)
    {
        var key = KeyFor(path, out var file, out var problem);
        if (key.Length == 0) key = "!" + problem;   // each reason is its own state, so Error Message follows it
        if (_style is null || key != _key || scale != _scale || rotation != _rotation || anchor != _anchor)
        {
            _style = new MapsuiSymbolStyle
            {
                SymbolScale = scale,
                SymbolRotation = rotation,
                SymbolOffset = OffsetFor(anchor),
                Enabled = file is not null,
            };
            if (file is not null)
            {
                try
                {
                    _style.BitmapId = Register(key, file);
                    _error = null;
                }
                catch (Exception e)
                {
                    _style.Enabled = false;
                    _error = $"cannot read {Path.GetFileName(file)}: {e.Message}";
                }
            }
            else _error = problem;
            _key = key;
            _scale = scale;
            _rotation = rotation;
            _anchor = anchor;
            StylesBuilt++;
        }
        Outcome.Set(_error, out success, out errorMessage);
        return _style;
    }

    // "" when there is nothing to draw, with the reason in problem - null for no Path at all, which
    // is nothing connected rather than a failure.
    internal static string KeyFor(VLPath? path, out string? file, out string? problem)
    {
        file = null; problem = null;
        var p = path?.ToString();
        if (string.IsNullOrWhiteSpace(p)) return "";
        if (Directory.Exists(p)) { problem = $"{Path.GetFileName(p.TrimEnd('\\', '/'))} is a folder"; return ""; }
        // the file name only: an Error Message IOBox is narrow, and a full path filled it with "C:\..."
        if (!File.Exists(p)) { problem = $"file not found: {Path.GetFileName(p)}"; return ""; }
        // vvvv ships ExCSS 4.0.5 and Mapsui's SVG reader wants 4.2: it threw inside vvvv (2026-12-05).
        if (string.Equals(Path.GetExtension(p), ".svg", StringComparison.OrdinalIgnoreCase))
        {
            problem = $"{Path.GetFileName(p)}: SVG is not supported";
            return "";
        }
        file = Path.GetFullPath(p);
        return "VL.Mapsui:" + file.ToLowerInvariant() + "|" + File.GetLastWriteTimeUtc(file).Ticks.ToString(CultureInfo.InvariantCulture);
    }

    // Mapsui decodes at draw time and draws nothing for bytes that are not a picture (measured:
    // no exception, no ink). So the bytes are checked here, once, with the decoder Mapsui uses -
    // SKCodec reads the header only - and a failure throws into Error Message instead of registering.
    int Register(string key, string file)
    {
        if (BitmapRegistry.Instance.TryGetBitmapId(key, out var id)) return id;
        FilesRead++;
        var bytes = File.ReadAllBytes(file);
        using (var skData = SKData.CreateCopy(bytes))
        using (var codec = SKCodec.Create(skData))
        {
            if (codec is null) throw new InvalidDataException("not a picture");
        }
        // bytes, never a string: Mapsui would hand a string containing "<svg" to its SVG reader
        return BitmapRegistry.Instance.Register(bytes, key);
    }

    // Relative offsets in image sizes, y up (ImageSymbolFacts): Bottom moves the image up by half.
    internal static Offset OffsetFor(RectangleAnchor anchor)
    {
        var name = anchor.ToString();
        double x = name.EndsWith("Left") ? 0.5 : name.EndsWith("Right") ? -0.5 : 0;
        double y = name.StartsWith("Bottom") ? 0.5 : name.StartsWith("Top") ? -0.5 : 0;
        return new Offset(x, y, true);
    }
}
