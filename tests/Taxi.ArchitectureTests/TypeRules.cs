using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using Mono.Cecil;

namespace Taxi.ArchitectureTests;

/// <summary>A type and the full names of the types that it uses, also inside its methods.</summary>
internal sealed record TypeUses(string Name, IReadOnlyList<string> Uses);

/// <summary>
/// The rules about types. Each method returns the violations as readable lines, so that the same
/// rule runs on the modules and on the sample that breaks it.
/// </summary>
internal static class TypeRules
{
    /// <summary>Layer to the layers of the same module that it may use, beside itself.</summary>
    private static readonly Dictionary<string, string[]> AllowedLayers = new(StringComparer.Ordinal)
    {
        ["Domain"] = [],
        ["Application"] = ["Domain"],
        ["Infrastructure"] = ["Application", "Domain"],
        ["Api"] = ["Application", "Domain"],
    };

    /// <summary>The types that the source of an assembly declares. Generated types have other namespaces.</summary>
    public static IReadOnlyList<TypeUses> Load(System.Reflection.Assembly assembly, string rootNamespace)
    {
        var caught = CaughtTypes(assembly.Location);
        return
        [.. new ArchLoader().LoadAssemblies(assembly).Build().Types
            .Where(type => IsIn(type.FullName, rootNamespace))
            .Select(type => new TypeUses(
                type.FullName,
                [.. Dependencies(type).Concat(caught[type.FullName]).Distinct(StringComparer.Ordinal)]))];
    }

    /// <summary>ARCH-4, the place of a type: every type except the entry type is in a layer.</summary>
    public static IReadOnlyList<string> OutsideTheLayers(IEnumerable<TypeUses> types, string module, string entryType) =>
        [.. types
            .Select(type => type.Name)
            .Where(name => LayerOf(name, module) is null && name != entryType && !IsNestedIn(name, entryType))];

    /// <summary>ARCH-4, the direction: a layer uses only the layers below it.</summary>
    public static IReadOnlyList<string> WrongDirection(IEnumerable<TypeUses> types, string module) =>
        [.. from type in types
            let layer = LayerOf(type.Name, module)
            where layer is not null
            from used in type.Uses
            where IsIn(used, module)
            let usedLayer = LayerOf(used, module)
            where usedLayer != layer && !AllowedLayers[layer].Contains(usedLayer, StringComparer.Ordinal)
            select $"{type.Name} uses {used}"];

    /// <summary>ARCH-5: the domain knows no web, database or cache library, and not the base of the database.</summary>
    public static IReadOnlyList<string> DomainUsesTechnology(IEnumerable<TypeUses> types, string module) =>
        [.. from type in types
            where LayerOf(type.Name, module) == "Domain"
            from used in type.Uses
            where IsWeb(used) || IsStorage(used) || IsPersistence(used)
            select $"{type.Name} uses {used}"];

    /// <summary>ARCH-6: these types know no database or cache library.</summary>
    public static IReadOnlyList<string> UsesStorage(IEnumerable<TypeUses> types) =>
        [.. from type in types
            from used in type.Uses
            where IsStorage(used)
            select $"{type.Name} uses {used}"];

    /// <summary>ARCH-8: of the layers, only Infrastructure knows how data is stored.</summary>
    public static IReadOnlyList<string> StorageOutsideInfrastructure(IEnumerable<TypeUses> types, string module) =>
        [.. from type in types
            where LayerOf(type.Name, module) is not (null or "Infrastructure")
            from used in type.Uses
            where IsStorage(used) || IsPersistence(used)
            select $"{type.Name} uses {used}"];

    private static IEnumerable<string> Dependencies(IType type) =>
        type.Dependencies.SelectMany(dependency => dependency.TargetGenericArguments
            .Select(argument => argument.Type.FullName)
            .Prepend(dependency.Target.FullName));

    /// <summary>The types in catch clauses, by the type that catches them. ArchUnitNET does not report them.</summary>
    private static ILookup<string, string> CaughtTypes(string assemblyPath)
    {
        using var module = ModuleDefinition.ReadModule(assemblyPath);
        return module.GetTypes()
            .SelectMany(type => type.Methods.Where(method => method.HasBody), (type, method) => (type, method))
            .SelectMany(
                pair => pair.method.Body.ExceptionHandlers.Where(handler => handler.CatchType is not null),
                (pair, handler) => (Type: DeclaredType(pair.type), Caught: handler.CatchType))
            .ToLookup(pair => NameOf(pair.Type), pair => NameOf(pair.Caught), StringComparer.Ordinal);
    }

    /// <summary>The type in the source. The compiler moves async methods and lambdas into nested types.</summary>
    private static TypeDefinition DeclaredType(TypeDefinition type)
    {
        while (type.IsNested && type.Name.StartsWith('<'))
        {
            type = type.DeclaringType;
        }

        return type;
    }

    private static string NameOf(TypeReference type) => type.FullName.Replace('/', '+');

    private static string? LayerOf(string typeName, string module) =>
        AllowedLayers.Keys.FirstOrDefault(layer => IsIn(typeName, $"{module}.{layer}"));

    private static bool IsWeb(string typeName) => IsIn(typeName, "Microsoft.AspNetCore");

    private static bool IsStorage(string typeName) =>
        IsIn(typeName, "Microsoft.EntityFrameworkCore")
        || IsIn(typeName, "Npgsql")
        || typeName.Contains("Redis", StringComparison.Ordinal);

    private static bool IsPersistence(string typeName) => IsIn(typeName, "Taxi.Persistence");

    private static bool IsIn(string typeName, string space) =>
        typeName.StartsWith(space + ".", StringComparison.Ordinal);

    private static bool IsNestedIn(string typeName, string outer) =>
        typeName.StartsWith(outer + "+", StringComparison.Ordinal);
}
