using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>Both services of the maps, played, with a clock that the test moves and a log that keeps every line.</summary>
internal sealed class PlayedMaps : IAsyncDisposable
{
    /// <summary>The category of the lines about the two services.</summary>
    private const string Category = "Taxi.Modules.Catalog.Infrastructure.Maps.MapService";

    private PlayedMaps(PlayedMapService routes, PlayedMapService search) => (Routes, Search) = (routes, search);

    public PlayedMapService Routes { get; }

    public PlayedMapService Search { get; }

    public TestClock Clock { get; } = new() { MovesPauses = true };

    public CapturedLog Log { get; } = new();

    public static async Task<PlayedMaps> StartAsync() =>
        new(await PlayedMapService.StartAsync(), await PlayedMapService.StartAsync());

    /// <summary>Gives a server the played services and the log.</summary>
    public void AddTo(IWebHostBuilder builder)
    {
        builder.UseSetting("Maps:RouteService", Routes.Address);
        builder.UseSetting("Maps:SearchService", Search.Address);
        Log.AddTo(builder);
    }

    /// <summary>A server without a database, for a question that needs none.</summary>
    public TaxiHost Host(Action<IServiceCollection>? configure = null) => new(TaxiHost.NoDatabase, builder =>
    {
        AddTo(builder);
        DefaultSettings.AddTo(builder);
        builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(Clock));
        builder.ConfigureServices(services => configure?.Invoke(services));
    });

    /// <summary>The warnings about the services, as <c>service failure status failures</c>.</summary>
    public IReadOnlyList<string> Warnings() =>
        [.. from entry in Log.Entries
            where entry.GetProperty("category").GetString() == Category
            let data = entry.GetProperty("data")
            select string.Create(
                CultureInfo.InvariantCulture,
                $"{entry.GetProperty("level").GetString()} {data.GetProperty("service").GetString()} {data.GetProperty("failure").GetString()} {StatusIn(data)} {data.GetProperty("failures").GetInt32()}")];

    public async ValueTask DisposeAsync()
    {
        await Routes.DisposeAsync();
        await Search.DisposeAsync();
    }

    private static string StatusIn(JsonElement data) =>
        data.GetProperty("status") is { ValueKind: JsonValueKind.Number } status ? status.ToString() : "-";
}
