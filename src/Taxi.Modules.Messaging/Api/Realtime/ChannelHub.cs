using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Shared.Realtime;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Messaging.Api.Realtime;

/// <summary>
/// What the three hubs have in common. A connection joins the groups that it receives, hears that it is open
/// after that, and its session can close it. A hub has no method that a client calls: whoever wants something uses REST.
/// </summary>
internal abstract class ChannelHub(OpenConnections connections, ChannelNews news) : Hub
{
    /// <summary>
    /// The request that opened the connection. The steps of the host have checked its caller as they do
    /// for a path. It is not injected, because a hub lives in a scope of its own.
    /// </summary>
    protected IRequestContext Request => Context.GetHttpContext()!.RequestServices.GetRequiredService<IRequestContext>();

    protected async Task OpenAsync(RealtimeHubs hub, Guid sessionId, IReadOnlySet<string> groups)
    {
        if (connections.Turn is not { } turn)
        {
            Context.Abort();
            return;
        }

        foreach (var group in groups)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
        }

        // After what can fail, because the framework reports no end of a connection that failed before this.
        connections.Add(new(Context.ConnectionId, hub, sessionId, groups, Context.Abort));
        Context.Items[nameof(OpenConnection.SessionId)] = sessionId;
        if (!connections.IsHeard(turn))
        {
            // A message got lost while it joined, and nobody would tell its client.
            Context.Abort();
            return;
        }

        await Clients.Caller.SendAsync(RealtimeRoutes.ClientMethod, news.Opened(), Context.ConnectionAborted);
    }

    /// <inheritdoc />
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(nameof(OpenConnection.SessionId), out var session))
        {
            connections.Remove((Guid)session!, Context.ConnectionId);
        }

        return Task.CompletedTask;
    }
}

/// <summary>A hub of an app. Every connection of an account receives the same.</summary>
internal abstract class AppHub(OpenConnections connections, ChannelNews news, Func<Guid, RealtimeReceiver> receiverOf) : ChannelHub(connections, news)
{
    /// <inheritdoc />
    public override Task OnConnectedAsync()
    {
        var caller = Request.RequireCaller();
        var receiver = receiverOf(caller.AccountId);
        return OpenAsync(receiver.Hub, caller.SessionId, new HashSet<string> { receiver.Group });
    }
}

/// <summary>Tells a rider at once what has changed.</summary>
internal sealed class RiderHub(OpenConnections connections, ChannelNews news) : AppHub(connections, news, RealtimeReceiver.Rider);

/// <summary>Tells a driver at once what has changed.</summary>
internal sealed class DriverHub(OpenConnections connections, ChannelNews news) : AppHub(connections, news, RealtimeReceiver.Driver);

/// <summary>Tells the pages of the panel what has changed. A connection receives by the permissions of its staff member.</summary>
internal sealed class AdminHub(OpenConnections connections, ChannelNews news) : ChannelHub(connections, news)
{
    /// <inheritdoc />
    public override Task OnConnectedAsync()
    {
        var staff = Request.RequireStaff();
        return OpenAsync(RealtimeHubs.Admin, staff.SessionId, staff.Permissions);
    }
}
