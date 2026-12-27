using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Taxi.ArchitectureTests;

/// <summary>
/// One function moves a trip from one state to another (docs/spec/05-trip-lifecycle.md). The rule reads the
/// built assembly and names every place that sets the property: by its setter, by its field, and past the type
/// through EF Core or through SQL.
/// </summary>
internal static partial class TripStateRules
{
    /// <summary>With these the database, or the tracker of the context, gets a value that no function of the type saw.</summary>
    private static readonly HashSet<string> WaysPastTheType = new(StringComparer.Ordinal)
    {
        "ExecuteUpdate", "ExecuteUpdateAsync", "set_CurrentValue", "SetValues",
    };

    /// <summary>Every place that sets the state, as <c>Type.Method sets it by …</c>.</summary>
    /// <param name="assemblyPath">The built assembly.</param>
    /// <param name="type">The full name of the class of the trip.</param>
    public static IReadOnlyList<string> Places(string assemblyPath, string type)
    {
        using var module = ModuleDefinition.ReadModule(assemblyPath);
        var ownsTheType = module.GetType(type) is not null;
        return
        [.. (from holder in module.GetTypes()
             from method in holder.Methods
             where method.HasBody
             from instruction in method.Body.Instructions
             let way = WayOf(instruction, type, ownsTheType)
             // The setter that the compiler writes stores into the field.
             where way is not null && !(holder.FullName == type && method.Name == "set_State")
             select $"{ClockRules.SourceName(holder, method)} sets it by {way}")
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>Only the module of the trip can name the class, because it is internal. SQL can be written anywhere.</summary>
    private static string? WayOf(Instruction instruction, string type, bool ownsTheType) => instruction.Operand switch
    {
        MethodReference { Name: "set_State" } setter when setter.DeclaringType.FullName == type => "its setter",
        FieldReference { Name: "<State>k__BackingField" } field when field.DeclaringType.FullName == type && Stores(instruction.OpCode) => "its field",
        MethodReference called when ownsTheType && IsOfEntityFramework(called) && WaysPastTheType.Contains(called.Name) => called.Name,
        string text when UpdateOfTrips().IsMatch(text) => "SQL",
        _ => null,
    };

    // A reference to the field, as "ref" makes one, can store too.
    private static bool Stores(OpCode code) => code == OpCodes.Stfld || code == OpCodes.Ldflda;

    private static bool IsOfEntityFramework(MethodReference called) =>
        called.DeclaringType.Namespace.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal);

    [GeneratedRegex("""\bupdate\s+(only\s+)?("?trips"?\s*\.\s*)?"?trips"?(\s|$)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UpdateOfTrips();
}
