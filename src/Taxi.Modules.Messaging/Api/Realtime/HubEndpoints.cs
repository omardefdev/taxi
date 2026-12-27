using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Json;
using Taxi.Shared.Panel;
using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging.Api.Realtime;

/// <summary>
/// Where the hubs are, and who may connect. A hub is an endpoint like any other one, so the steps of the
/// host check its caller: the token of an app, or the session of the panel.
/// </summary>
internal static class HubEndpoints
{
    public static ISignalRServerBuilder AddHubs(this IServiceCollection services)
    {
        services.AddSingleton<IHubs, Hubs>();
        return services
            .AddSignalR(options =>
            {
                options.KeepAliveInterval = RealtimeTimes.SignOfLife;
                options.ClientTimeoutInterval = RealtimeTimes.DeadAfter;
                options.HandshakeTimeout = RealtimeTimes.DeadAfter;
                options.MaximumReceiveMessageSize = RealtimeTimes.LargestClientMessage;
                options.MaximumParallelInvocationsPerClient = 1;
                options.StreamBufferCapacity = 1;
            })
            .AddJsonProtocol(options => JsonRules.Apply(options.PayloadSerializerOptions));
    }

    public static void MapHubs(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapChannel<RiderHub>(RealtimeRoutes.Rider).ForRiders();
        endpoints.MapChannel<DriverHub>(RealtimeRoutes.Driver).ForDrivers();
        endpoints.MapChannel<AdminHub>(RealtimeRoutes.Admin).WithMetadata(new NoActivity()).Add(RefuseForeignOrigin);
    }

    /// <summary>
    /// One <c>GET</c> that becomes a WebSocket, and nothing else. The protocol also has a <c>POST</c>
    /// that chooses between several ways. There is only one way here, so that address does not exist.
    /// </summary>
    private static HubEndpointConventionBuilder MapChannel<THub>(this IEndpointRouteBuilder endpoints, string path)
        where THub : ChannelHub
    {
        var own = new WithoutNegotiation(endpoints);
        var hub = own.MapHub<THub>(path, options =>
        {
            options.Transports = HttpTransportType.WebSockets;
            options.ApplicationMaxBufferSize = RealtimeTimes.LargestClientMessage;
        });
        hub.WithMetadata(new HttpMethodMetadata([HttpMethods.Get]));
        hub.Add(RefuseWhileNothingIsCarried);
        endpoints.DataSources.Add(own);
        return hub;
    }

    /// <summary>An app that hears no reads through REST and tries again. One that got a silent connection would wait.</summary>
    private static void RefuseWhileNothingIsCarried(EndpointBuilder endpoint)
    {
        var connect = endpoint.RequestDelegate!;
        endpoint.RequestDelegate = context => context.RequestServices.GetRequiredService<OpenConnections>().Turn is null
            ? throw new AppException(CommonErrors.TemporarilyUnavailable)
            : connect(context);
    }

    /// <summary>
    /// A browser names the site that opens a WebSocket, and does not stop it. The cookie of the panel does
    /// not travel from another site (D-102), so this is the second lock. A client that is no browser names none.
    /// </summary>
    private static void RefuseForeignOrigin(EndpointBuilder endpoint)
    {
        var connect = endpoint.RequestDelegate!;
        endpoint.RequestDelegate = context =>
        {
            if (context.Request.Headers.Origin is { Count: > 0 } origin
                && !string.Equals(origin, $"{context.Request.Scheme}://{context.Request.Host}", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            return connect(context);
        };
    }

    /// <summary>The endpoints of a hub except the one that negotiates.</summary>
    private sealed class WithoutNegotiation(IEndpointRouteBuilder outer) : EndpointDataSource, IEndpointRouteBuilder
    {
        public IServiceProvider ServiceProvider => outer.ServiceProvider;

        public ICollection<EndpointDataSource> DataSources { get; } = [];

        public override IReadOnlyList<Endpoint> Endpoints =>
            [.. DataSources.SelectMany(source => source.Endpoints).Where(endpoint => endpoint.Metadata.GetMetadata<NegotiateMetadata>() is null)];

        public IApplicationBuilder CreateApplicationBuilder() => outer.CreateApplicationBuilder();

        // The hubs do not change while the server runs.
        public override IChangeToken GetChangeToken() => NullChangeToken.Singleton;
    }
}
