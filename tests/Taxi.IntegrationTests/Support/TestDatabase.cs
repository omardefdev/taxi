using Npgsql;

namespace Taxi.IntegrationTests.Support;

/// <summary>A database for one test class. The class receives it as a fixture.</summary>
public sealed class TestDatabase(PostgresServer server) : IAsyncLifetime
{
    /// <summary>The connection of the application role, which is not a superuser.</summary>
    public string Connection { get; private set; } = "";

    public async ValueTask InitializeAsync() => Connection = await server.CreateDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    /// <summary>The first column of every row.</summary>
    public Task<List<T>> QueryAsync<T>(string sql) => QueryAsync<T>(Connection, sql);

    public static async Task<List<T>> QueryAsync<T>(string connection, string sql)
    {
        await using var source = NpgsqlDataSource.Create(connection);
        await using var command = source.CreateCommand(sql);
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
        await using var source = NpgsqlDataSource.Create(Connection);
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }
}
