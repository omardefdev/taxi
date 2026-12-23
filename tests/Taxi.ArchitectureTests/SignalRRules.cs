using Mono.Cecil;

namespace Taxi.ArchitectureTests;

/// <summary>
/// ARCH-13: a module sends through <c>IRealtimeSender</c> and knows nothing of SignalR. The references
/// are read from the built assembly, so a type counts wherever the code names it.
/// </summary>
internal static class SignalRRules
{
    // The hubs and their protocol, and the way of a connection below them. The assembly decides and not
    // the namespace, because AddSignalR and MapHub are in namespaces of others.
    private static readonly string[] Assemblies = ["Microsoft.AspNetCore.SignalR", "Microsoft.AspNetCore.Http.Connections"];

    /// <summary>Every type of SignalR that an assembly names.</summary>
    public static IReadOnlyList<string> TypesIn(string assemblyPath)
    {
        using var module = ModuleDefinition.ReadModule(assemblyPath);
        return
        [.. module.GetTypeReferences()
            .Where(type => Array.Exists(Assemblies, name => IsOf(type, name)))
            .Select(type => type.FullName)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>The assembly itself, or a part of it such as <c>Microsoft.AspNetCore.SignalR.Core</c>.</summary>
    private static bool IsOf(TypeReference type, string assembly)
    {
        var scope = type.GetElementType().Scope.Name;
        return scope == assembly || scope.StartsWith(assembly + ".", StringComparison.Ordinal);
    }
}
