using System;
using SkiaSharp;
using VL.Core.Import;
using VL.Lib.Mathematics;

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
// ImageSymbolFacts: Mapsui 4.1.9 draws a picture registered in BitmapRegistry, centred, upright;
// scale and rotation apply; a relative SymbolOffset of (0, 0.5) puts the image's bottom edge on the
// point (y is up), which is what Anchor maps onto.
//
// THE PICTURE COMES IN AS AN SKImage, NOT A PATH (2026-12-12, the maintainer; NOTES 2026-12-12). In
// vvvv a Path appears only on reader nodes - Skia's ImageReader gives an SKImage, Stride's
// TextureReader a Texture - and every drawing node takes the loaded value (DrawImage). So the patch
// reads the file with ImageReader, which also owns the empty-Path, missing-file and format problems
// this node used to repeat. Mapsui's renderer takes an SKImage as it is (BitmapHelper.LoadBitmap,
// decompiled), so nothing is encoded or copied.
//
// ROTATION IS IN CYCLES, as every angle in vvvv's own packs (1 = a full turn, 0.25 a quarter,
// clockwise as Mapsui draws it); Mapsui wants degrees, so it is multiplied by 360 here.
//
// WHO FREES THEM (docs/RULES.md rule 12). BitmapRegistry holds what is registered, by id, process-
// wide; each renderer's SymbolCache keeps what it drew, by id, never evicted (decompiled). So the
// node holds ONE id at a time: a new image (a new reference - ImageReader hands out a new one only
// when the file changes) unregisters the old id and registers the new. The registry stays at one
// entry per node; a renderer's cache grows by one per image change, which is bounded by how often
// the patch changes the picture. An image changed every frame would grow it every frame - say so
// on the tooltip rather than hide it.
//
// A process node for the style's identity, like every style node here.

/// <summary>
/// Styles points with a picture.
/// </summary>
/// <remarks>
/// Read the file with ImageReader. Anchor says which point of the picture sits on the feature: BottomCenter for a map pin.
/// </remarks>
[ProcessNode(Name = "SymbolStyle (Image)", Category = "Mapsui.Styles")]
public class ImageSymbolStyleNode : IDisposable
{
    MapsuiSymbolStyle? _style;
    SKImage? _image;
    int _id;
    float _scale = float.NaN;
    float _rotation = float.NaN;
    RectangleAnchor _anchor;

    /// <summary>Styles built by this node. It should reach 1 and stay there.</summary>
    internal int StylesBuilt { get; private set; }

    /// <summary>Pictures this node has registered with Mapsui.</summary>
    internal int ImagesRegistered { get; private set; }

    /// <summary>The id this node holds in Mapsui's BitmapRegistry; 0 for none.</summary>
    internal int BitmapId => _id;

    /// <summary>
    /// Configures the style.
    /// </summary>
    /// <param name="image">The picture, e.g. from ImageReader.</param>
    /// <param name="scale">1 draws the picture at its own size in pixels.</param>
    /// <param name="rotation">Clockwise, in cycles: 0.25 is a quarter turn.</param>
    /// <param name="anchor">The point of the picture placed on the feature.</param>
    /// <returns>A style for a layer, or for StyleByGeometry's Point pin.</returns>
    public IStyle Update(
        SKImage? image = null,
        float scale = 1f,
        float rotation = 0f,
        RectangleAnchor anchor = RectangleAnchor.Center)
    {
        bool newImage = !ReferenceEquals(image, _image);
        if (newImage)
        {
            Release();
            if (image is not null)
            {
                _id = BitmapRegistry.Instance.Register(image);
                ImagesRegistered++;
            }
            _image = image;
        }
        if (_style is null || newImage || scale != _scale || rotation != _rotation || anchor != _anchor)
        {
            _style = new MapsuiSymbolStyle
            {
                SymbolScale = scale,
                SymbolRotation = rotation * 360f,
                SymbolOffset = OffsetFor(anchor),
                BitmapId = _id,
                Enabled = image is not null,
            };
            _scale = scale;
            _rotation = rotation;
            _anchor = anchor;
            StylesBuilt++;
        }
        return _style;
    }

    void Release()
    {
        if (_id > 0) BitmapRegistry.Instance.Unregister(_id);
        _id = 0;
    }

    /// <summary>Gives the picture's slot in Mapsui's registry back.</summary>
    public void Dispose() => Release();

    // Relative offsets in image sizes, y up (ImageSymbolFacts): Bottom moves the image up by half.
    internal static Offset OffsetFor(RectangleAnchor anchor)
    {
        var name = anchor.ToString();
        double x = name.EndsWith("Left") ? 0.5 : name.EndsWith("Right") ? -0.5 : 0;
        double y = name.StartsWith("Bottom") ? 0.5 : name.StartsWith("Top") ? -0.5 : 0;
        return new Offset(x, y, true);
    }
}
