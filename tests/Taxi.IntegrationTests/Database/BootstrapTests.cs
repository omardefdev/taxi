using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Database;

public class BootstrapTests(PostgresServer server)
{
    [Fact]
    public async Task The_script_prepares_an_empty_database_and_runs_twice_without_harm()
    {
        var database = await server.CreateEmptyDatabaseAsync();

        await server.RunBootstrapAsync(database);
        await server.RunBootstrapAsync(database);

        var connection = server.ConnectionTo(database, PostgresServer.ApplicationRole);
        Assert.Equal(["postgis"], await TestDatabase.QueryAsync<string>(
            connection, "SELECT extname::text FROM pg_extension WHERE extname = 'postgis'"));
        Assert.Equal([true], await TestDatabase.QueryAsync<bool>(
            connection, "SELECT has_database_privilege(current_database(), 'CREATE')"));
    }

    [Fact]
    public async Task The_application_role_is_no_superuser_and_can_make_no_role_and_no_database()
    {
        var database = await server.CreateEmptyDatabaseAsync();
        await server.RunBootstrapAsync(database);

        var rights = await TestDatabase.QueryAsync<string>(
            server.ConnectionTo(database, PostgresServer.ApplicationRole),
            """
            SELECT concat_ws(' ', current_user, rolsuper, rolcreaterole, rolcreatedb, rolreplication, rolbypassrls)
            FROM pg_roles WHERE rolname = current_user
            """);

        Assert.Equal(["taxi_app f f f f f"], rights);
    }
}
