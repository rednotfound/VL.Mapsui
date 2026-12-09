using System;
using System.IO;
using SkiaSharp;
using VL.Lib.Mathematics;
using Xunit;
using Xunit.Abstractions;

using VLPath = VL.Lib.IO.Path;
using MapsuiSymbolStyle = global::Mapsui.Styles.SymbolStyle;

namespace VL.Mapsui.Tests;

/// <summary>
/// SymbolStyle (Image): a file in, a style out, each file read once.
/// </summary>
public sealed class ImageSymbolStyleTests : IDisposable
{
    readonly ITestOutputHelper _out;
    readonly string _dir = Path.Combine(Path.GetTempPath(), "vl-mapsui-image-" + Guid.NewGuid().ToString("N"));

    public ImageSymbolStyleTests(ITestOutputHelper output)
    {
        _out = output;
        Directory.CreateDirectory(_dir);
    }

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    string Write(string name, byte[] bytes) { var p = Path.Combine(_dir, name); File.WriteAllBytes(p, bytes); return p; }
    string Write(string name, string text) { var p = Path.Combine(_dir, name); File.WriteAllText(p, text); return p; }

    static RectangleAnchor BottomMiddle() => Array.Find(Enum.GetValues<RectangleAnchor>(), a => a.ToString().Contains("Bottom") && !a.ToString().Contains("Left") && !a.ToString().Contains("Right"));

    static bool Red(SKColor c) => c.Red > 200 && c.Green < 60 && c.Blue < 60;
    static bool Blue(SKColor c) => c.Blue > 200 && c.Red < 60 && c.Green < 60;
    static bool Green(SKColor c) => c.Green > 200 && c.Red < 60 && c.Blue < 60;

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
    public void A_png_file_is_drawn_and_Bottom_puts_its_bottom_on_the_point()
    {
        var file = Write("pin.png", ImageSymbolFacts.Png());
        var node = new ImageSymbolStyleNode();

        var centred = ImageSymbolFacts.Render(node.Update(out var success, out var status, new VLPath(file)));
        Assert.True(success);
        Assert.Equal("", status);
        Assert.InRange(ImageSymbolFacts.Rows(centred, Red).top, 178, 182);

        var bottom = ImageSymbolFacts.Render(node.Update(out _, out _, new VLPath(file), anchor: RectangleAnchor.BottomCenter));
        Assert.InRange(ImageSymbolFacts.Rows(bottom, Blue).bottom, 197, 201);
    }

    [Fact]
    public void An_svg_file_is_refused_with_the_reason()
    {
        // vvvv 7.4's ExCSS breaks Mapsui's SVG reader (ImageSymbolFacts); nothing may reach it
        var file = Write("icon.svg", ImageSymbolFacts.Svg);
        var style = (MapsuiSymbolStyle)new ImageSymbolStyleNode().Update(out _, out var status, new VLPath(file));
        _out.WriteLine(status);
        Assert.False(style.Enabled);
        Assert.Equal("icon.svg: SVG is not supported", status);
    }

    [Fact]
    public void Nothing_a_folder_or_a_missing_file_draws_nothing_and_says_why()
    {
        var node = new ImageSymbolStyleNode();
        var none = (MapsuiSymbolStyle)node.Update(out var noneOk, out var s1);
        Assert.False(none.Enabled);
        Assert.True(noneOk);           // nothing connected is no failure
        Assert.Equal("", s1);

        // an EMPTY Path IOBox hands the node the patch's folder (CLAUDE.md rule 8)
        Assert.False(((MapsuiSymbolStyle)node.Update(out _, out var s2, new VLPath(_dir))).Enabled);
        Assert.EndsWith(" is a folder", s2);

        Assert.False(((MapsuiSymbolStyle)node.Update(out _, out var s3, new VLPath(Path.Combine(_dir, "gone.png")))).Enabled);
        Assert.Equal("file not found: gone.png", s3);
        _out.WriteLine($"{s1}\n{s2}\n{s3}");
    }

    [Fact]
    public void A_hundred_frames_read_the_file_once_and_build_one_style()
    {
        var file = new VLPath(Write("pin.png", ImageSymbolFacts.Png()));
        var node = new ImageSymbolStyleNode();
        var first = node.Update(out _, out _, file);
        for (int i = 0; i < 100; i++) Assert.Same(first, node.Update(out _, out _, file));
        Assert.Equal(1, node.StylesBuilt);
        Assert.True(node.FilesRead <= 1);
    }

    [Fact]
    public void Switching_between_two_files_registers_each_once()
    {
        // the bound on Mapsui's caches: ids are per file version, not per change
        var a = new VLPath(Write("a.png", ImageSymbolFacts.Png()));
        var b = new VLPath(Write("b.png", ImageSymbolFacts.Png()));
        var node = new ImageSymbolStyleNode();
        int idA = ((MapsuiSymbolStyle)node.Update(out _, out _, a)).BitmapId;
        int idB = ((MapsuiSymbolStyle)node.Update(out _, out _, b)).BitmapId;
        for (int i = 0; i < 50; i++)
        {
            Assert.Equal(idA, ((MapsuiSymbolStyle)node.Update(out _, out _, a)).BitmapId);
            Assert.Equal(idB, ((MapsuiSymbolStyle)node.Update(out _, out _, b)).BitmapId);
        }
        Assert.NotEqual(idA, idB);
        Assert.Equal(2, node.FilesRead);
    }

    [Fact]
    public void A_file_changed_on_disk_is_read_again()
    {
        var path = Write("live.png", ImageSymbolFacts.Png());
        var node = new ImageSymbolStyleNode();
        int before = ((MapsuiSymbolStyle)node.Update(out _, out _, new VLPath(path))).BitmapId;
        File.WriteAllBytes(path, ImageSymbolFacts.Png());
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(5));
        int after = ((MapsuiSymbolStyle)node.Update(out _, out _, new VLPath(path))).BitmapId;
        Assert.NotEqual(before, after);
    }

    [Fact]
    public void A_file_that_is_not_an_image_says_so()
    {
        var path = Write("notes.png", "this is not a picture");
        var style = (MapsuiSymbolStyle)new ImageSymbolStyleNode().Update(out _, out var status, new VLPath(path));
        _out.WriteLine(status);
        Assert.False(style.Enabled);
        Assert.Equal("cannot read notes.png: not a picture", status);
        ImageSymbolFacts.Render(style);   // and drawing it throws nothing
    }

    [Fact]
    public void A_second_node_on_a_registered_picture_succeeds_too()
    {
        var file = new VLPath(Write("pin.png", ImageSymbolFacts.Png()));
        var first = (MapsuiSymbolStyle)new ImageSymbolStyleNode().Update(out var ok, out _, file);
        // a second node: the registry already holds the picture, and it is not read again
        var second = (MapsuiSymbolStyle)new ImageSymbolStyleNode().Update(out var again, out var message, file);
        Assert.True(ok && again);
        Assert.Equal("", message);
        Assert.Equal(first.BitmapId, second.BitmapId);
    }
}
