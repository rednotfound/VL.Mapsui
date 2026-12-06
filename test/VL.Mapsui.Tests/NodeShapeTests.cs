using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using VL.Core.Import;
using Xunit;

using MapsuiLayerType = global::Mapsui.Layers.ILayer;

namespace VL.Mapsui.Tests;

// The shape of every node, held the way NodeDocsTests holds the tooltips: rules kept only in a
// document drifted (2026-12-05: Enabled out of place on six nodes, missing on two layers, a week
// after the rule was written). The rules are the vvvv-node-design skill's, section 4 and 5, and
// docs/PLAN-NODES.md. (Not "MapsuiLayer": VL.Mapsui has an internal type of that name, which wins
// over a file-level alias and made the layer check silently compare against the wrong type.) A C# parameter's order is its pin's order; `out` parameters are outputs.

/// <summary>
/// Pin order and the pins every node of a kind must have, checked over the whole assembly.
/// </summary>
public class NodeShapeTests
{
    static readonly Assembly Package = typeof(MapNode).Assembly;

    record NodeShape(string Name, MethodInfo Method, bool IsProcess)
    {
        public ParameterInfo[] Inputs => Method.GetParameters().Where(p => !p.IsOut).ToArray();
        public ParameterInfo[] Outputs => Method.GetParameters().Where(p => p.IsOut).ToArray();
        public override string ToString() => Name;
    }

    static IEnumerable<NodeShape> Nodes()
    {
        foreach (var type in Package.GetExportedTypes())
        {
            var process = type.GetCustomAttribute<ProcessNodeAttribute>();
            if (process is not null)
            {
                var update = type.GetMethod("Update", BindingFlags.Public | BindingFlags.Instance);
                if (update is not null)
                    yield return new NodeShape(process.Name ?? type.Name, update, true);
            }
            else if (type.IsAbstract && type.IsSealed && type.Name.EndsWith("Nodes"))
            {
                foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                    yield return new NodeShape(m.Name, m, false);
            }
        }
    }

    static NodeShape Node(string name) => Nodes().Single(n => n.Name == name);

    static IEnumerable<string> Problems()
    {
        foreach (var node in Nodes())
        {
            var inputs = node.Inputs.Select(p => p.Name!).ToList();
            var outputs = node.Outputs.Select(p => p.Name!).ToList();

            int enabled = inputs.IndexOf("enabled");
            if (enabled >= 0 && enabled != inputs.Count - 1)
                yield return $"{node}: Enabled is input {enabled + 1} of {inputs.Count}, not the last";

            int trigger = inputs.IndexOf("trigger");
            int lastBeforeEnabled = enabled >= 0 ? inputs.Count - 2 : inputs.Count - 1;
            if (trigger >= 0 && trigger != lastBeforeEnabled)
                yield return $"{node}: Trigger is input {trigger + 1} of {inputs.Count}, not the last (before Enabled)";

            int status = outputs.IndexOf("status");
            if (status >= 0 && status != outputs.Count - 1)
                yield return $"{node}: Status is not the last output";

            foreach (var axis in new[] { "x", "y", "previousX", "previousY" })
                if (inputs.Contains(axis) || outputs.Contains(axis))
                    yield return $"{node}: takes '{axis}' - a pointer position is one Position (Vector2), as vvvv's Mouse gives it";

            // Every layer node carries the switches every map library's layer has.
            if (node.IsProcess && typeof(MapsuiLayerType).IsAssignableFrom(node.Method.ReturnType))
            {
                foreach (var pin in new[] { "opacity", "name", "enabled" })
                    if (!inputs.Contains(pin))
                        yield return $"{node}: a layer node without {pin}";
                if (!outputs.Contains("status"))
                    yield return $"{node}: a layer node without a Status output";
            }
        }
    }

    [Fact]
    public void Every_node_has_the_family_shape()
    {
        var problems = Problems().ToList();
        Assert.True(problems.Count == 0, $"{problems.Count} shape problem(s):\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void The_scan_sees_every_node()
    {
        // 37 C# nodes since MovingPoints, 2026-12-06 (MapWindow is patched). A scan that silently found fewer would pass anything.
        Assert.Equal(37, Nodes().Count());
    }

    [Theory]
    [InlineData("OpenStreetMap")]
    [InlineData("XYZ")]
    [InlineData("TMS")]
    [InlineData("WMS")]
    public void A_layer_that_fetches_is_off_by_default(string name)
    {
        // The maintainer, 2026-11-28 ("我以为xyz什么的默认也是关的"), confirmed for this package 2026-12-05.
        var enabled = Node(name).Inputs.Single(p => p.Name == "enabled");
        Assert.Equal(false, enabled.DefaultValue);
    }

    [Theory]
    [InlineData("CenterOn")]
    [InlineData("ZoomToLevel")]
    public void A_node_that_sets_the_view_does_it_on_a_trigger(string name)
    {
        // Applied every frame, a view wired to an IOBox is held there and the mouse cannot move it.
        var node = Node(name);
        Assert.True(node.IsProcess, $"{name} is a static method: it sets the view every frame");
        Assert.Contains(node.Inputs, p => p.Name == "trigger");
    }
}
