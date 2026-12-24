using System.Collections.Concurrent;
using Npgsql;

namespace Taxi.IntegrationTests.Support;

/// <summary>A database for one test class. The class receives it as a fixture.</summary>
public sealed class TestDatabase(PostgresServer server) : IAsyncLifetime
{
    // One pool for each database. A pool for each query opened a connection each time, and Windows keeps the
    // port of a closed one for two minutes. A pool closes its idle connections by itself.
    private static readonly ConcurrentDictionary<string, NpgsqlDataSource> Sources = new(StringComparer.Ordinal);

    private bool _isMigrated;

    /// <summary>The connection of the application role, which is not a superuser.</summary>
    public string Connection { get; private set; } = "";

    public async ValueTask InitializeAsync() => Connection = await server.CreateDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>
    /// Applies the migrations before the first test of the class. Again before each test they would only
    /// open connections.
    /// </summary>
    public async Task MigrateOnceAsync()
    {
        if (!_isMigrated)
        {
            await using var host = new TaxiHost(Connection);
            await host.MigrateAsync();
            _isMigrated = true;
        }
    }

    /// <summary>The first column of every row.</summary>
    public Task<List<T>> QueryAsync<T>(string sql) => QueryAsync<T>(Connection, sql);

    public static async Task<List<T>> QueryAsync<T>(string connection, string sql)
    {
        await using var command = SourceOf(connection).CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<T>();
        while (await reader.ReadAsync())
        {
            values.Add(reader.GetFieldValue<T>(0));
        }

        return values;
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var command = SourceOf(Connection).CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    private static NpgsqlDataSource SourceOf(string connection) => Sources.GetOrAdd(connection, NpgsqlDataSource.Create);
}
