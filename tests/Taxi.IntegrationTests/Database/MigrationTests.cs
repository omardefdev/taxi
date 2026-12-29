using Microsoft.AspNetCore.Hosting;
using Npgsql;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Database;

public class MigrationTests(PostgresServer server, TestStore store) : IClassFixture<TestStore>
{
    private const string Schemas =
        "SELECT nspname::text FROM pg_namespace WHERE nspname IN ('identity', 'catalog', 'trips', 'dispatch', "
        + "'tracking', 'payments', 'messaging', 'support', 'admin') ORDER BY 1";

    private const string History = "SELECT migration_id FROM admin.__ef_migrations_history ORDER BY 1";

    [Fact]
    public async Task The_command_migrate_creates_the_schemas_and_a_second_run_changes_nothing()
    {
        var connection = await server.CreateDatabaseAsync();

        Assert.Equal(0, RunHost("migrate", "--ConnectionStrings:Taxi=" + connection));
        var first = await TestDatabase.QueryAsync<string>(connection, History);

        Assert.Equal(0, RunHost("migrate", "--ConnectionStrings:Taxi=" + connection));

        Assert.NotEmpty(first);
        Assert.Equal(first, await TestDatabase.QueryAsync<string>(connection, History));
        Assert.Equal(["admin", "catalog", "dispatch", "identity", "messaging", "payments", "support", "tracking", "trips"], await TestDatabase.QueryAsync<string>(connection, Schemas));
    }

    [Fact]
    public async Task The_command_that_waits_changes_nothing_before_the_word_and_needs_none_when_nothing_is_pending()
    {
        var connection = await server.CreateDatabaseAsync();
        var words = new[] { "migrate-when-told", "--ConnectionStrings:Taxi=" + connection };

        // Its input ends without the word, or says another one.
        foreach (var input in new[] { "", "no\n" })
        {
            var (refused, said, _) = await HostProcess.RunAsync(input, words);
            Assert.Equal(1, refused);
            Assert.Matches(@"(?m)^Pending migrations: [1-9]\d*\r?$", said);
            Assert.Contains("Nothing was changed", said, StringComparison.Ordinal);
            Assert.Empty(await TestDatabase.QueryAsync<string>(connection, Schemas));
        }

        var (told, _, errors) = await HostProcess.RunAsync("go\n", words);
        Assert.Equal((0, ""), (told, errors));
        Assert.Equal(9, (await TestDatabase.QueryAsync<string>(connection, Schemas)).Count);

        var (exitCode, output, _) = await HostProcess.RunAsync("", words);
        Assert.Equal(0, exitCode);
        Assert.Matches(@"(?m)^Pending migrations: 0\r?$", output);
    }

    [Theory]
    [InlineData("migrate")]
    [InlineData("migrate-when-told")]
    public void The_command_migrate_fails_with_an_exit_code_when_the_database_is_away(string command)
    {
        Assert.Equal(1, RunHost(command, "--ConnectionStrings:Taxi=" + TaxiHost.NoDatabase));
    }

    [Fact]
    public void An_unknown_command_does_not_start_the_server()
    {
        Assert.Equal(2, RunHost("migrat"));
    }

    [Theory]
    [InlineData("Development", 9)]
    [InlineData("Staging", 0)]
    [InlineData("Production", 0)]
    public async Task The_web_process_migrates_by_itself_only_in_development(string environment, int schemas)
    {
        var connection = await server.CreateDatabaseAsync();
        await using var host = new TaxiHost(connection, builder =>
        {
            builder.UseEnvironment(environment);
            store.AddTo(builder);
            SilentSmsProvider.AddTo(builder);
        });
        using var client = host.CreateClient();

        using var response = await client.GetAsync(
            new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal(schemas, (await TestDatabase.QueryAsync<string>(connection, Schemas)).Count);
    }

    [Theory]
    [InlineData("Staging")]
    [InlineData("Production")]
    public async Task Outside_development_the_server_knows_no_password_and_does_not_start(string environment)
    {
        var (exitCode, _, errors) = await HostProcess.RunAsync(
            "--environment", environment, "--ConnectionStrings:Store=" + StoreSettings.Nowhere, "--Store:Prefix=nowhere",
            "--Identity:SigningKeys:Current=" + TaxiHost.NewKey(), "--Identity:PanelKeys:Current=" + TaxiHost.NewKey());

        Assert.NotEqual(0, exitCode);
        Assert.Contains("ConnectionStrings:Taxi is missing", errors, StringComparison.Ordinal);
    }

    /// <summary>The entry point of the server, with the arguments of its command line.</summary>
    private static int RunHost(params string[] arguments) =>
        (int)typeof(Program).Assembly.EntryPoint!.Invoke(null, [arguments])!;
}
