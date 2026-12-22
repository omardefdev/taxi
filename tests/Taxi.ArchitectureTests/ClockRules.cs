using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Taxi.ArchitectureTests;

/// <summary>
/// ARCH-10: the time comes from a <see cref="TimeProvider"/> that somebody hands over. The calls
/// are read from the built assembly, so a call inside an async method or a lambda counts too.
/// </summary>
internal static class ClockRules
{
    private static readonly HashSet<string> Clocks = new(StringComparer.Ordinal)
    {
        "System.DateTime.get_Now",
        "System.DateTime.get_UtcNow",
        "System.DateTime.get_Today",
        "System.DateTimeOffset.get_Now",
        "System.DateTimeOffset.get_UtcNow",
        "System.TimeProvider.get_System",
        "System.Environment.get_TickCount",
        "System.Environment.get_TickCount64",
        "System.Diagnostics.Stopwatch.GetTimestamp",
        "System.Diagnostics.Stopwatch.StartNew",
        "System.Diagnostics.Stopwatch..ctor",
    };

    /// <summary>Every call that reads a clock, as <c>Type.Method calls Clock.Method</c>.</summary>
    public static IReadOnlyList<string> Readings(string assemblyPath)
    {
        using var module = ModuleDefinition.ReadModule(assemblyPath);
        return
        [.. (from type in module.GetTypes()
             from method in type.Methods
             where method.HasBody
             from instruction in method.Body.Instructions
             where IsCall(instruction.OpCode)
             let called = (MethodReference)instruction.Operand
             where ReadsTheClock(called)
             select $"{SourceName(type, method)} calls {called.DeclaringType.FullName}.{called.Name}")
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];
    }

    private static bool IsCall(OpCode code) =>
        code == OpCodes.Call || code == OpCodes.Callvirt || code == OpCodes.Newobj || code == OpCodes.Ldftn;

    private static bool ReadsTheClock(MethodReference called) =>
        Clocks.Contains($"{called.DeclaringType.FullName}.{called.Name}")
        // With a time this method is fine. Without one it asks the computer.
        || (called.DeclaringType.FullName == "System.Guid" && called.Name == "CreateVersion7" && called.Parameters.Count == 0);

    /// <summary>The names in the source. An async method <c>Load</c> is compiled into a type <c>&lt;Load&gt;d__1</c>.</summary>
    private static string SourceName(TypeDefinition type, MethodDefinition method)
    {
        var name = method.Name;
        while (type.IsNested && type.Name.StartsWith('<'))
        {
            var end = type.Name.IndexOf('>', StringComparison.Ordinal);
            name = end > 1 ? type.Name[1..end] : name;
            type = type.DeclaringType;
        }

        return $"{type.FullName}.{name}";
    }
}
