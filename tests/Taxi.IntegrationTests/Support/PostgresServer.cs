using System.Globalization;
using DotNet.Testcontainers.Builders;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace Taxi.IntegrationTests.Support;

/// <summary>
/// One container with PostgreSQL and PostGIS for the whole run. Its image is the one of
/// compose.dev.yaml. Every test class gets a database of its own.
/// </summary>
public sealed class PostgresServer : IAsyncLifetime
{
    public const string ApplicationRole = "taxi_app";

    private const string Administrator = "postgres";
    private const string Template = "taxi_template";
    private const string Bootstrap = "/bootstrap.sql";

    // Both exist only inside this container, and only while the tests run.
    private const string Password = "test-only";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image())
        .WithDatabase(Administrator)
        .WithUsername(Administrator)
        .WithPassword(Password)
        .WithEnvironment("TAXI_DB_APP_PASSWORD", Password)
        .WithResourceMapping(new FileInfo(Path.Combine(Repository.Root, "db", "bootstrap.sql")), new FileInfo(Bootstrap))
        // The data lives as long as the run, so nothing waits for a disk. On a computer with many cores
        // some thirty test classes run at one time, each with a pool of its own.
        .WithTmpfsMount("/var/lib/postgresql")
        .WithCommand("-c", "fsync=off", "-c", "full_page_writes=off", "-c", "synchronous_commit=off", "-c", "max_connections=900")
        .Build();

    // Two copies of one template at the same moment disturb each other. So do two runs of the script,
    // because every database of the server shares the role that it changes.
    private readonly SemaphoreSlim _preparing = new(1);
    private int _databases;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(TestContext.Current.CancellationToken);
        await RunAsAdministratorAsync($"CREATE DATABASE {Template}");
        await RunBootstrapAsync(Template);
    }

    public async ValueTask DisposeAsync()
    {
        _preparing.Dispose();
        await _container.DisposeAsync();
    }

    /// <summary>A new database, prepared by db/bootstrap.sql. Returns the connection of the application role.</summary>
    public async Task<string> CreateDatabaseAsync()
    {
        var name = string.Create(CultureInfo.InvariantCulture, $"test_{Interlocked.Increment(ref _databases)}");
        await _preparing.WaitAsync();
        try
        {
            await RunAsAdministratorAsync($"CREATE DATABASE {name} TEMPLATE {Template}");
        }
        finally
        {
            _preparing.Release();
        }

        // The copy has the extension. The rights on the database are not copied.
        await RunBootstrapAsync(name);
        return ConnectionTo(name, ApplicationRole);
    }

    /// <summary>A new database that nobody prepared.</summary>
    public async Task<string> CreateEmptyDatabaseAsync()
    {
        var name = string.Create(CultureInfo.InvariantCulture, $"empty_{Interlocked.Increment(ref _databases)}");
        await RunAsAdministratorAsync($"CREATE DATABASE {name}");
        return name;
    }

    /// <summary>Runs db/bootstrap.sql with psql, as an administrator does.</summary>
    public async Task RunBootstrapAsync(string database)
    {
        await _preparing.WaitAsync();
        try
        {
            var result = await _container.ExecAsync(
                ["psql", "--no-psqlrc", "--username", Administrator, "--dbname", database, "--file", Bootstrap]);
            Assert.True(result.ExitCode == 0, result.Stderr);
        }
        finally
        {
            _preparing.Release();
        }
    }

    public string ConnectionTo(string database, string role) =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = database,
            Username = role,
            MaxPoolSize = 30,
            // A pool ends with its test class. Until then a connection that a test has used waits for the next one:
            // a closed one costs a port for two minutes. The databases that a test makes beside the one of its class
            // have no end of their own, and give their connections back after this time.
            ConnectionIdleLifetime = 20,
            ConnectionPruningInterval = 5,
        }.ConnectionString;

    private async Task RunAsAdministratorAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionTo(Administrator, Administrator) + ";Pooling=false");
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static string Image() =>
        File.ReadLines(Path.Combine(Repository.Root, "compose.dev.yaml"))
            .Select(line => line.Trim())
            .Single(line => line.StartsWith("image: ", StringComparison.Ordinal))["image: ".Length..];
}
