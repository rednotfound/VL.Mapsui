using System;
using SkiaSharp;
using VL.Lib.Mathematics;
using Xunit;
using Xunit.Abstractions;

using MapsuiSymbolStyle = global::Mapsui.Styles.SymbolStyle;
using BitmapRegistry = global::Mapsui.Styles.BitmapRegistry;

namespace VL.Mapsui.Tests;

/// <summary>
/// SymbolStyle (Image): an SKImage in (as ImageReader gives it), a style out, one registry slot per node.
/// </summary>
public sealed class ImageSymbolStyleTests : IDisposable
{
    readonly ITestOutputHelper _out;
    // as ImageReader hands it out: one SKImage, the same reference every frame
    readonly SKImage _pin = SKImage.FromEncodedData(ImageSymbolFacts.Png());

    public ImageSymbolStyleTests(ITestOutputHelper output) => _out = output;

    public void Dispose() => _pin.Dispose();

    static bool Red(SKColor c) => c.Red > 200 && c.Green < 60 && c.Blue < 60;
    static bool Blue(SKColor c) => c.Blue > 200 && c.Red < 60 && c.Green < 60;

    static bool Registered(int id)
    {
        try { return BitmapRegistry.Instance.Get(id) is not null; }
        catch (Exception) { return false; }
    }

    [Fact]
    public void The_anchor_names_are_the_ones_the_offset_reads()
    {
        _out.WriteLine(string.Join(", ", Enum.GetNames<RectangleAnchor>()));
        foreach (var a in Enum.GetValues<RectangleAnchor>())
        {
            var o = ImageSymbolStyleNode.OffsetFor(a);
            var n = a.ToString();
            Assert.Equal(n.Contains("Left") ? 0.5 : n.Contains("Right") ? -0.5 : 0, o.X);
            Assert.Equal(n.Contains("Bottom") ? 0.5 : n.Contains("Top") ? -0.5 : 0, o.Y);
        }
        Assert.Equal(9, Enum.GetValues<RectangleAnchor>().Length);
    }

    [Fact]
    public void A_picture_is_drawn_and_Bottom_puts_its_bottom_on_the_point()
    {
        using var node = new ImageSymbolStyleNode();

        var centred = ImageSymbolFacts.Render(node.Update(_pin));
        Assert.InRange(ImageSymbolFacts.Rows(centred, Red).top, 178, 182);

        var bottom = ImageSymbolFacts.Render(node.Update(_pin, anchor: RectangleAnchor.BottomCenter));
        Assert.InRange(ImageSymbolFacts.Rows(bottom, Blue).bottom, 197, 201);
    }

    [Fact]
    public void Rotation_is_in_cycles_a_quarter_is_ninety_degrees()
    {
        using var node = new ImageSymbolStyleNode();
        var style = (MapsuiSymbolStyle)node.Update(_pin, rotation: 0.25f);
        Assert.Equal(90, style.SymbolRotation, 3);

        // and it turns the picture: red on top becomes red on the right, clockwise
        using var turned = ImageSymbolFacts.Render(style);
        using var upright = ImageSymbolFacts.Render(node.Update(_pin));
        Assert.NotEqual(ImageSymbolFacts.Rows(upright, Red), ImageSymbolFacts.Rows(turned, Red));
    }

    [Fact]
    public void Nothing_connected_draws_nothing_and_holds_no_slot()
    {
        using var node = new ImageSymbolStyleNode();
        var none = (MapsuiSymbolStyle)node.Update();
        Assert.False(none.Enabled);
        Assert.Equal(0, node.BitmapId);
        ImageSymbolFacts.Render(none);   // and drawing it throws nothing
    }

    [Fact]
    public void A_hundred_frames_register_once_and_build_one_style()
    {
        using var node = new ImageSymbolStyleNode();
        var first = node.Update(_pin);
        for (int i = 0; i < 100; i++) Assert.Same(first, node.Update(_pin));
        Assert.Equal(1, node.StylesBuilt);
        Assert.Equal(1, node.ImagesRegistered);
    }

    [Fact]
    public void A_new_image_gives_the_old_slot_back()
    {
        // who frees them: the registry holds one picture per node, however often it changes
        using var other = SKImage.FromEncodedData(ImageSymbolFacts.Png());
        using var node = new ImageSymbolStyleNode();
        var ids = new int[20];
        for (int i = 0; i < ids.Length; i++)
            ids[i] = ((MapsuiSymbolStyle)node.Update(i % 2 == 0 ? _pin : other)).BitmapId;

        for (int i = 0; i < ids.Length - 1; i++) Assert.False(Registered(ids[i]), $"slot {ids[i]} kept");
        Assert.True(Registered(ids[^1]));
        Assert.Equal(20, node.ImagesRegistered);
    }

    [Fact]
    public void Disconnecting_or_disposing_gives_the_slot_back()
    {
        var node = new ImageSymbolStyleNode();
        int id = ((MapsuiSymbolStyle)node.Update(_pin)).BitmapId;
        Assert.True(Registered(id));
        Assert.False(((MapsuiSymbolStyle)node.Update()).Enabled);
        Assert.False(Registered(id));

        id = ((MapsuiSymbolStyle)node.Update(_pin)).BitmapId;
        node.Dispose();
        Assert.False(Registered(id));
    }

    [Fact]
    public void Two_nodes_on_one_image_each_hold_their_own_slot()
    {
        using var a = new ImageSymbolStyleNode();
        using var b = new ImageSymbolStyleNode();
        int idA = ((MapsuiSymbolStyle)a.Update(_pin)).BitmapId;
        int idB = ((MapsuiSymbolStyle)b.Update(_pin)).BitmapId;
        Assert.NotEqual(idA, idB);

        // one disconnecting does not take the picture from the other
        a.Update();
        Assert.True(Registered(idB));
        Assert.InRange(ImageSymbolFacts.Rows(ImageSymbolFacts.Render(b.Update(_pin)), Red).top, 178, 182);
    }
}
