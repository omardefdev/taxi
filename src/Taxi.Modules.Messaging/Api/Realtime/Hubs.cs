using Microsoft.AspNetCore.SignalR;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Api.Realtime;

/// <summary>Sends through SignalR.</summary>
internal sealed class Hubs(
    IChannelCarrier carrier, IHubContext<RiderHub> rider, IHubContext<DriverHub> driver, IHubContext<AdminHub> admin) : IHubs
{
    /// <inheritdoc />
    public Task<bool> SendAsync(RealtimeHubs hub, string group, RealtimeEnvelope envelope, CancellationToken cancellationToken)
    {
        var receivers = ClientsOf(hub).Group(group);
        return carrier.CarryAsync(() => receivers.SendAsync(RealtimeRoutes.ClientMethod, envelope, cancellationToken));
    }

    private IHubClients ClientsOf(RealtimeHubs hub) => hub switch
    {
        RealtimeHubs.Rider => rider.Clients,
        RealtimeHubs.Driver => driver.Clients,
        RealtimeHubs.Admin => admin.Clients,
        _ => throw new ArgumentOutOfRangeException(nameof(hub), hub, "A message goes to one hub."),
    };
}
