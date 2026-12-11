using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace VL.Mapsui.Tests;

// A test for every input pin of every node (2026-12-09, before 0.1.0, the maintainer: "每个节点的每个
// pin 又要怎么去测"). Two files hold them: LayerSwitchesTests (Opacity, Name, Enabled on every
// layer node) and PinSensitivityTests (every other pin, changed, must change what comes out).
// The pins are read from the assembly, so a new pin fails this file until it has a case - and its
// node's own test file is where the case that says the change is the RIGHT one belongs.
public class PinCoverageTests
{
    static IEnumerable<string> Pins() =>
        NodeScan.Nodes().SelectMany(n => n.Inputs.Select(p => $"{n.Name}.{p.Name}")).Distinct();

    [Fact]
    public void Every_input_pin_has_a_test()
    {
        var switches = LayerSwitchesTests.Pins().ToHashSet();
        var missing = Pins()
            .Where(p => !switches.Contains(p) && PinSensitivityTests.Case(p) is null)
            .OrderBy(p => p, StringComparer.Ordinal).ToList();
        Assert.True(missing.Count == 0,
            $"{missing.Count} of {Pins().Count()} input pins have no test:\n  " + string.Join("\n  ", missing));
    }

    [Fact]
    public void The_switches_name_only_pins_that_exist()
    {
        var pins = Pins().ToHashSet();
        var stale = LayerSwitchesTests.Pins().Where(p => !pins.Contains(p)).ToList();
        Assert.True(stale.Count == 0, "no such pin:\n  " + string.Join("\n  ", stale));
    }

    [Fact]
    public void The_scan_sees_every_pin()
    {
        // 177 inputs on 39 C# nodes, 2026-12-09; 178 with Geometry's Point Size, 2026-12-10; 177 without TileFolder's Format, 2026-12-12 (read from the folder); 173 with longitude/latitude as one Coordinate (Map, CenterOn, FlyTo, WorldToScreen).
        // A scan that silently found fewer would pass anything.
        Assert.Equal(173, Pins().Count());
    }
}
