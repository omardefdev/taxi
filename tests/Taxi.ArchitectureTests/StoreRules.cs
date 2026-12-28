using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Taxi.ArchitectureTests;

/// <summary>
/// ARCH-14: only the base of the server, the host, the <c>Infrastructure</c> of a module and the module
/// <c>Messaging</c> name a type of the client of the fast store. The rule reads the built assembly, so a type
/// counts wherever the code names it: in a base, a field, a signature, a body, a catch clause or an attribute.
/// </summary>
internal static class StoreRules
{
    // The client, and the package that carries the channel over it.
    private static readonly string[] Assemblies = ["StackExchange.Redis", "Microsoft.AspNetCore.SignalR.StackExchangeRedis"];

    /// <summary>Every type of the source that names one of the client, as <c>Type uses Type</c>.</summary>
    public static IReadOnlyList<string> Uses(string assemblyPath)
    {
        using var module = ModuleDefinition.ReadModule(assemblyPath);
        return
        [.. (from type in module.GetTypes()
             from named in NamedBy(type).SelectMany(Parts)
             where Array.Exists(Assemblies, assembly => named.Scope.Name == assembly)
             select $"{SourceType(type).FullName.Replace('/', '+')} uses {named.FullName}")
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];
    }

    private static IEnumerable<TypeReference?> NamedBy(TypeDefinition type) =>
        type.Interfaces.Select(own => own.InterfaceType)
            .Append(type.BaseType)
            .Concat(AttributesOf(type))
            .Concat(ConstraintsOf(type))
            .Concat(type.Fields.SelectMany(field => AttributesOf(field).Append(field.FieldType)))
            .Concat(type.Properties.SelectMany(property => AttributesOf(property).Append(property.PropertyType)))
            .Concat(type.Methods.SelectMany(NamedBy));

    private static IEnumerable<TypeReference?> NamedBy(MethodDefinition method)
    {
        var named = NamedBy((MethodReference)method).Concat(AttributesOf(method)).Concat(ConstraintsOf(method));
        return !method.HasBody
            ? named
            : named
                .Concat(method.Body.Variables.Select(variable => variable.VariableType))
                .Concat(method.Body.ExceptionHandlers.Select(handler => handler.CatchType))
                .Concat(method.Body.Instructions.SelectMany(NamedBy));
    }

    private static IEnumerable<TypeReference?> NamedBy(Instruction instruction) => instruction.Operand switch
    {
        TypeReference type => [type],
        FieldReference field => [field.DeclaringType, field.FieldType],
        MethodReference method => NamedBy(method),
        _ => [],
    };

    private static IEnumerable<TypeReference?> NamedBy(MethodReference method) =>
        method.Parameters.Select(parameter => parameter.ParameterType)
            .Append(method.ReturnType)
            .Append(method.DeclaringType)
            .Concat(method is GenericInstanceMethod generic ? generic.GenericArguments : []);

    private static IEnumerable<TypeReference?> AttributesOf(ICustomAttributeProvider owner) =>
        owner.CustomAttributes.SelectMany(attribute => attribute.ConstructorArguments
            .Select(argument => argument.Value as TypeReference)
            .Append(attribute.AttributeType));

    private static IEnumerable<TypeReference?> ConstraintsOf(IGenericParameterProvider owner) =>
        owner.GenericParameters.SelectMany(parameter => parameter.Constraints).Select(constraint => constraint.ConstraintType);

    /// <summary>The type without its array, its pointer or its arguments, and each of the arguments.</summary>
    private static IEnumerable<TypeReference> Parts(TypeReference? type) => type switch
    {
        null or GenericParameter => [],
        GenericInstanceType generic => generic.GenericArguments.SelectMany(Parts).Append(generic.ElementType),
        TypeSpecification around => Parts(around.ElementType),
        _ => [type],
    };

    /// <summary>The type in the source. The compiler moves async methods and lambdas into nested types.</summary>
    private static TypeDefinition SourceType(TypeDefinition type)
    {
        while (type.IsNested && type.Name.StartsWith('<'))
        {
            type = type.DeclaringType;
        }

        return type;
    }
}
