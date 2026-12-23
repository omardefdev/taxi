using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;

namespace Taxi.Shared.Realtime;

/// <summary>An event that a module registered.</summary>
/// <param name="Type">Its name and its hubs.</param>
/// <param name="Data">The type of its data.</param>
public sealed record RealtimeEventDescription(RealtimeEventType Type, Type Data);

/// <summary>How a module registers its events.</summary>
public static partial class RealtimeEvents
{
    /// <summary>
    /// Registers an event that this module sends. One that is not registered cannot be sent, because no
    /// client would know it.
    /// </summary>
    public static IServiceCollection AddRealtimeEvent<T>(this IServiceCollection services)
        where T : IRealtimeEvent
    {
        var type = T.EventType;
        return NameForm().IsMatch(type.Name) && type.Version > 0 && type.Hubs != RealtimeHubs.None && ModuleNames.All.Contains(type.Module)
            ? services.AddSingleton(new RealtimeEventDescription(type, typeof(T)))
            : throw new ArgumentException($"{type} is no event: it needs a module, a name in PascalCase, a version from 1 and a hub.");
    }

    [GeneratedRegex(@"\A([A-Z][a-z0-9]+)+\z", RegexOptions.CultureInvariant)]
    private static partial Regex NameForm();
}
