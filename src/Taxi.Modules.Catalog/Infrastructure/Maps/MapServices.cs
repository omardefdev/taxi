using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Taxi.Modules.Catalog.Infrastructure.Maps;

/// <summary>
/// The two services of the maps with their addresses. An address is no secret, and only this module
/// knows it. The files of <c>maps/</c> say what the services are.
/// </summary>
internal sealed class MapServices
{
    /// <summary>The setting with the address of the route service, OSRM.</summary>
    public const string RoutesSetting = "Maps:RouteService";

    /// <summary>The setting with the address of the search service, Photon.</summary>
    public const string SearchSetting = "Maps:SearchService";

    /// <summary>The longest wait for a route, or for travel times.</summary>
    public static readonly TimeSpan RoutesPatience = TimeSpan.FromSeconds(3);

    /// <summary>
    /// The longest wait for a search, or for the address of a point. A search for a text with a typing error
    /// is heavy, and on a host that is busy with other work it can take more than two seconds (D-329).
    /// </summary>
    public static readonly TimeSpan SearchPatience = TimeSpan.FromSeconds(4);

    public MapServices(IConfiguration configuration, IHttpClientFactory clients, TimeProvider clock, ILogger<MapService> logger)
    {
        // "No road" comes with the status 400 and a body that says so.
        Routes = new(
            MapServiceName.Routes, AddressIn(configuration, RoutesSetting), RoutesPatience,
            [HttpStatusCode.OK, HttpStatusCode.BadRequest], clients, clock, logger);
        Search = new(
            MapServiceName.Search, AddressIn(configuration, SearchSetting), SearchPatience,
            [HttpStatusCode.OK], clients, clock, logger);
    }

    public MapService Routes { get; }

    public MapService Search { get; }

    /// <summary>Registers the services, with a client that is silent and goes to their addresses and nowhere else.</summary>
    public static void AddTo(IServiceCollection services)
    {
        services.AddHttpClient(MapService.Client, client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                // A question holds places of people. No proxy of the computer and no other address gets one.
                UseProxy = false,
                AllowAutoRedirect = false,
                UseCookies = false,
            })
            // The platform would write the address of every call, with its coordinates.
            .RemoveAllLoggers();
        services.AddSingleton<MapServices>();
        services.AddHostedService<MapServiceCheck>();
        services.AddOptions<SearchPracticeOptions>();
        services.AddHostedService<SearchPractice>();
    }

    private static Uri AddressIn(IConfiguration configuration, string setting)
    {
        if (configuration[setting] is not { Length: > 0 } text)
        {
            throw new InvalidOperationException($"The setting {setting} is missing. See docs/dev/README.md.");
        }

        return Uri.TryCreate(text, UriKind.Absolute, out var address)
            && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps)
            && address is { Query: "", Fragment: "", UserInfo: "" }
                ? address
                : throw new InvalidOperationException(
                    $"The setting {setting} is no address of the form http://<host>:<port>. See docs/dev/README.md.");
    }
}

/// <summary>Reads the addresses when the server starts, so that a server without them does not start at all.</summary>
internal sealed class MapServiceCheck(IServiceProvider services) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        services.GetRequiredService<MapServices>();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
