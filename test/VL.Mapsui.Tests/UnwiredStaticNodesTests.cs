using System;
using System.Linq;
using System.Reflection;
using Xunit;
using Xunit.Abstractions;

namespace VL.Mapsui.Tests;

// A static node runs every frame from the moment its document opens, wired or not, and an exception
// stops the whole frame at that node - so the nodes after it never run either. Found 2026-12-05: the
// Overview patch lists every node unwired, and ViewportInfo threw a NullReferenceException per frame.

/// <summary>
/// Every static node survives a frame with nothing connected.
/// </summary>
public class UnwiredStaticNodesTests
{
    readonly ITestOutputHelper _out;
    public UnwiredStaticNodesTests(ITestOutputHelper output) => _out = output;

    static MethodInfo[] StaticNodes() => typeof(MapNode).Assembly.GetExportedTypes()
        .Where(t => t.IsAbstract && t.IsSealed)                       // static classes
        .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
        .Where(m => !m.IsSpecialName && !m.IsGenericMethodDefinition)
        .ToArray();

    // What an unconnected pin gives: its default value if it has one, else default(T).
    static object? Unwired(ParameterInfo p)
    {
        var type = p.ParameterType.IsByRef ? p.ParameterType.GetElementType()! : p.ParameterType;
        if (!p.IsOut && p.HasDefaultValue) return p.DefaultValue;
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }

    [Fact]
    public void There_are_static_nodes_to_check()
    {
        var names = StaticNodes().Select(m => m.Name).ToArray();
        _out.WriteLine(string.Join(", ", names));
        Assert.Contains("ViewportInfo", names);
        Assert.Contains("ScreenToWorld", names);
    }

    [Fact]
    public void No_static_node_throws_with_nothing_connected()
    {
        var failures = StaticNodes()
            .Select(m =>
            {
                try { m.Invoke(null, m.GetParameters().Select(Unwired).ToArray()); return null; }
                catch (TargetInvocationException e) { return $"{m.DeclaringType!.Name}.{m.Name}: {e.InnerException!.GetType().Name}"; }
            })
            .Where(f => f is not null)
            .ToArray();

        Assert.True(failures.Length == 0, string.Join("\n", failures));
    }
}
