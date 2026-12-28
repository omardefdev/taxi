using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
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
    private readonly ConcurrentQueue<JsonElement> _all = new();
    private readonly TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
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
        // As the apps and the panel do. By itself this client gives a sign of life every 15 seconds, and after just
        // that time the server takes a silent connection for dead.
        Connection.KeepAliveInterval = RealtimeTimes.SignOfLife;
        Connection.ServerTimeout = RealtimeTimes.DeadAfter;
        Connection.On<JsonElement>(RealtimeRoutes.ClientMethod, envelope =>
        {
            _all.Enqueue(envelope.Clone());
            if (IsOpening(envelope))
            {
                _opened.TrySetResult();
            }
        });
        Connection.Closed += _ =>
        {
            _closed.TrySetResult();
            return Task.CompletedTask;
        };
    }

    public HubConnection Connection { get; }

    /// <summary>What came, except the first event, which every connection gets.</summary>
    public IReadOnlyList<JsonElement> Events => [.. _all.Where(envelope => !IsOpening(envelope))];

    /// <summary>What came, with the first event.</summary>
    public IReadOnlyList<JsonElement> All => [.. _all];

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
        try
        {
            await client.Connection.StartAsync(TestContext.Current.CancellationToken);
            // The server answers the client, and after that the connection joins its groups. It is open for an app
            // when its first event says so.
            await Task.WhenAny(client._opened.Task, client._closed.Task).WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
            return client;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    private static bool IsOpening(JsonElement envelope) => envelope.GetProperty("type").GetString() == ChannelOpened.EventType.Name;

    /// <summary>Waits until an event with a note is here.</summary>
    public Task WaitForAsync(string note) => EventHost.WaitUntilAsync(() => Notes.Contains(note));

    /// <summary>Waits until the server has closed the connection.</summary>
    public Task WaitForCloseAsync() => _closed.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => Connection.DisposeAsync();
}
