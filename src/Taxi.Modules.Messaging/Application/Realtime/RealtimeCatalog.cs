using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>The events that the modules have registered. An event that is not here is known to no client.</summary>
internal sealed class RealtimeCatalog(IEnumerable<RealtimeEventDescription> events)
{
    private readonly Dictionary<Type, RealtimeEventDescription> _events = Read(events);

    /// <summary>All of them, by name and version.</summary>
    public IReadOnlyList<RealtimeEventDescription> All =>
        [.. _events.Values.OrderBy(known => known.Type.Name, StringComparer.Ordinal).ThenBy(known => known.Type.Version)];

    /// <summary>The type of an event for a receiver. Fails when no client of that hub knows it.</summary>
    public RealtimeEventType Find<T>(RealtimeReceiver receiver)
        where T : IRealtimeEvent
    {
        if (!_events.TryGetValue(typeof(T), out var known))
        {
            throw new InvalidOperationException($"{typeof(T).Name} is not registered. Call AddRealtimeEvent in the module that sends it.");
        }

        return known.Type.Hubs.HasFlag(receiver.Hub)
            ? known.Type
            : throw new InvalidOperationException($"{known.Type.Name} does not go to the hub {receiver.Hub}.");
    }

    private static Dictionary<Type, RealtimeEventDescription> Read(IEnumerable<RealtimeEventDescription> events)
    {
        var all = events.ToList();
        var twice = all.GroupBy(known => (known.Type.Name, known.Type.Version)).FirstOrDefault(same => same.Count() > 1);
        return twice is null
            ? all.ToDictionary(known => known.Data)
            : throw new InvalidOperationException($"The event {twice.Key.Name} of version {twice.Key.Version} is registered twice.");
    }
}
