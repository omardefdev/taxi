using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Shared.Realtime;

namespace Taxi.IntegrationTests.Realtime;

/// <summary>The official client of SignalR, connected to a hub of a host in memory.</summary>
internal sealed class ChannelClient : IAsyncDisposable
{
    private readonly ConcurrentQueue<JsonElement> _events = new();
    private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private ChannelClient(TaxiHost host, string path, Action<HttpRequest> prepare)
    {
        Connection = new HubConnectionBuilder()
            .WithUrl(new Uri("https://localhost" + path), options =>
            {
                options.SkipNegotiation = true;
                options.Transports = HttpTransportType.WebSockets;
                options.WebSocketFactory = async (context, cancellationToken) =>
                {
                    var client = host.Server.CreateWebSocketClient();
                    client.ConfigureRequest = prepare;
                    return await client.ConnectAsync(context.Uri, cancellationToken);
                };
            })
            .Build();
        Connection.On<JsonElement>(RealtimeRoutes.ClientMethod, envelope => _events.Enqueue(envelope.Clone()));
        Connection.Closed += _ =>
        {
            _closed.TrySetResult();
            return Task.CompletedTask;
        };
    }

    public HubConnection Connection { get; }

    public IReadOnlyList<JsonElement> Events => [.. _events];

    /// <summary>The notes of the events, in the order in which they came.</summary>
    public IEnumerable<string?> Notes => Events.Select(envelope => envelope.GetProperty("data").GetProperty("note").GetString());

    public bool IsOpen => Connection.State == HubConnectionState.Connected;

    /// <summary>Connects an app to the hub of its kind, or to another path.</summary>
    public static Task<ChannelClient> OfAsync(AppUser user, string? path = null, TaxiHost? host = null) => ConnectAsync(
        host ?? user.Host,
        path ?? (user.IsRider ? RealtimeRoutes.Rider : RealtimeRoutes.Driver),
        request => request.Headers.Authorization = "Bearer " + user.AccessToken);

    /// <summary>Connects a page of the panel with the cookies of its browser.</summary>
    public static Task<ChannelClient> OfAsync(TaxiHost host, Browser browser, string? origin = "https://localhost") =>
        ConnectAsync(host, RealtimeRoutes.Admin, request =>
        {
            request.Headers.Cookie = browser.Cookies.GetCookieHeader(new Uri("https://localhost" + RealtimeRoutes.Admin));
            if (origin is not null)
            {
                request.Headers.Origin = origin;
            }
        });

    public static async Task<ChannelClient> ConnectAsync(TaxiHost host, string path, Action<HttpRequest> prepare)
    {
        var client = new ChannelClient(host, path, prepare);
        var before = Connections(host);
        try
        {
            await client.Connection.StartAsync(TestContext.Current.CancellationToken);
            // The server answers the client, and right after that the connection joins its groups. An app
            // reads through REST in the meantime. A test that sends at once would be too early.
            await EventHost.WaitUntilAsync(() => client._closed.Task.IsCompleted || Connections(host).Except(before).Any());
            return client;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    private static HashSet<string> Connections(TaxiHost host) =>
    [
        .. host.Services.GetRequiredService<OpenConnections>().Of(RealtimeHubs.All)
            .SelectMany(session => session.Value).Select(connection => connection.Id),
    ];

    /// <summary>Waits until an event with a note is here.</summary>
    public Task WaitForAsync(string note) => EventHost.WaitUntilAsync(() => Notes.Contains(note));

    /// <summary>Waits until the server has closed the connection.</summary>
    public Task WaitForCloseAsync() => _closed.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => Connection.DisposeAsync();
}
