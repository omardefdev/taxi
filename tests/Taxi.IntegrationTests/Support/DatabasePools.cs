using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.Persistence;

namespace Taxi.IntegrationTests.Support;

/// <summary>
/// The connections of the run: one pool for each database, which all its servers and the queries of the
/// tests share. The code of the server makes the pool. With a pool of its own, every server that a test
/// starts opened some twenty connections and closed them again, and Windows keeps the port of a closed one
/// for two minutes. Its 16,384 ports were nearly used up by one run of the pipeline.
/// </summary>
internal static class DatabasePools
{
    private static readonly ConcurrentDictionary<string, Lazy<ServiceProvider>> Pools = new(StringComparer.Ordinal);

    public static NpgsqlDataSource Of(string connection) =>
        Pools.GetOrAdd(connection, _ => new(() => MakerOf(connection))).Value.GetRequiredService<NpgsqlDataSource>();

    /// <summary>
    /// Gives a server the pool of the database that its configuration names. The server does not own the
    /// pool, so its end closes no connection.
    /// </summary>
    public static void AddTo(IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetConnectionString(PersistenceServices.ConnectionName) is { Length: > 0 } connection)
        {
            services.AddSingleton(Of(connection));
        }
    }

    /// <summary>Closes the connections to a database that no test needs any more.</summary>
    public static async ValueTask CloseAsync(string connection)
    {
        if (Pools.TryRemove(connection, out var maker))
        {
            await maker.Value.DisposeAsync();
        }
    }

    private static ServiceProvider MakerOf(string connection) => new ServiceCollection()
        .AddPersistence()
        .AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection([new($"ConnectionStrings:{PersistenceServices.ConnectionName}", connection)]).Build())
        .BuildServiceProvider();
}
