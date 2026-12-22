using System.Reflection;
using Taxi.Host;
using Taxi.Shared.Errors;

namespace Taxi.IntegrationTests.Errors;

/// <summary>Every error code that the server declares, in the base and in the modules.</summary>
internal static class ErrorCodes
{
    public static IReadOnlyList<ErrorCode> Common { get; } = In(typeof(CommonErrors).Assembly);

    public static IReadOnlyList<ErrorCode> All { get; } =
        [.. Common, .. HostModules.All.SelectMany(module => In(module.GetType().Assembly))];

    private static IReadOnlyList<ErrorCode> In(Assembly assembly) =>
        [.. assembly.GetTypes()
            .SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .Where(field => field.FieldType == typeof(ErrorCode))
            .Select(field => (ErrorCode)field.GetValue(null)!)];
}
