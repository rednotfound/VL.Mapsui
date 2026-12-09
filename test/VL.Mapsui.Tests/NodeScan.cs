using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using VL.Core.Import;

namespace VL.Mapsui.Tests;

// Every C# node of the package, as VL imports it: a [ProcessNode] class's Update, or a public
// static method of a *Nodes class. A C# parameter's order is its pin's order; `out` parameters are
// outputs. Shared by NodeShapeTests (the shape of every node) and PinCoverageTests (a test per pin).
static class NodeScan
{
    public static readonly Assembly Package = typeof(MapNode).Assembly;

    public record Node(string Name, MethodInfo Method, bool IsProcess)
    {
        public ParameterInfo[] Inputs => Method.GetParameters().Where(p => !p.IsOut).ToArray();
        public ParameterInfo[] Outputs => Method.GetParameters().Where(p => p.IsOut).ToArray();
        public override string ToString() => Name;
    }

    public static IEnumerable<Node> Nodes()
    {
        foreach (var type in Package.GetExportedTypes())
        {
            var process = type.GetCustomAttribute<ProcessNodeAttribute>();
            if (process is not null)
            {
                var update = type.GetMethod("Update", BindingFlags.Public | BindingFlags.Instance);
                if (update is not null)
                    yield return new Node(process.Name ?? type.Name, update, true);
            }
            else if (type.IsAbstract && type.IsSealed && type.Name.EndsWith("Nodes"))
            {
                foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                    yield return new Node(m.Name, m, false);
            }
        }
    }
}
