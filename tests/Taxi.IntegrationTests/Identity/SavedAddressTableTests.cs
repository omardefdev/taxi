using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Infrastructure;

namespace Taxi.IntegrationTests.Identity;

/// <summary>
/// What the database itself does with the saved addresses (PLAN-23 sections 3.6 and 3.17): it holds one home and one work,
/// it removes them with their account, and it takes none for an account that is deleted. AC-23-h and AC-23-j.
/// </summary>
public sealed class SavedAddressTableTests(IdentityServer server, PostgresServer postgres) : IClassFixture<IdentityServer>
{
    private const string Before = "DocumentsAndConsentsStay";

    [Fact]
    public async Task The_database_holds_one_home_and_one_work_of_a_rider()
    {
        var (first, second) = (await AccountAsync(), await AccountAsync());
        foreach (var type in (string[])["Home", "Work"])
        {
            await server.ExecuteAsync(Insert(first, type));
            Assert.Equal(PostgresErrorCodes.UniqueViolation, await RefusalAsync(Insert(first, type)));
            await server.ExecuteAsync(Insert(second, type));
        }

        await server.ExecuteAsync(Insert(first, "Other"));
        await server.ExecuteAsync(Insert(first, "Other"));
        Assert.Equal(
            PostgresErrorCodes.UniqueViolation,
            await RefusalAsync($"UPDATE identity.saved_addresses SET type = 'Home' WHERE rider_id = '{first}' AND type = 'Other'"));
        Assert.Equal(["Home", "Other", "Other", "Work"], await TypesAsync(first));
    }

    /// <summary>The statement is the one that every version of the server sends, also the one from before the saved addresses.</summary>
    [Fact]
    public async Task The_database_removes_the_addresses_with_their_account_and_takes_none_afterwards()
    {
        var (account, other) = (await AccountAsync(), await AccountAsync());
        foreach (var rider in (Guid[])[account, other])
        {
            await server.ExecuteAsync(Insert(rider, "Home"));
            await server.ExecuteAsync(Insert(rider, "Other"));
        }

        // Another change of the account leaves them.
        await server.ExecuteAsync($"UPDATE identity.riders SET name = 'ليلى' WHERE id = '{account}'");
        Assert.Equal(["Home", "Other"], await TypesAsync(account));

        await server.ExecuteAsync($"UPDATE identity.riders SET phone = NULL, name = NULL, deleted_at = now() WHERE id = '{account}'");
        Assert.Empty(await TypesAsync(account));
        Assert.Equal(["Home", "Other"], await TypesAsync(other));

        await AssertRefusedAsync();
        // The application owns the table, so it could give itself every right.
        await server.ExecuteAsync("GRANT ALL ON identity.saved_addresses TO CURRENT_USER");
        await AssertRefusedAsync();
        Assert.Empty(await TypesAsync(account));
        Assert.Equal(["Home", "Other"], await TypesAsync(other));

        async Task AssertRefusedAsync()
        {
            foreach (var sql in (string[])[Insert(account, "Other"), $"UPDATE identity.saved_addresses SET rider_id = '{account}' WHERE rider_id = '{other}'"])
            {
                Assert.Equal((sql, PostgresErrorCodes.InsufficientPrivilege), (sql, await RefusalAsync(sql)));
            }
        }
    }

    [Fact]
    public async Task The_database_takes_no_longer_description_and_no_address_of_nobody()
    {
        var account = await AccountAsync();

        Assert.Equal(PostgresErrorCodes.StringDataRightTruncation, await RefusalAsync(Insert(account, "Other", new string('x', 101))));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, await RefusalAsync(Insert(Guid.NewGuid(), "Other")));
        Assert.Empty(await TypesAsync(account));
    }

    /// <summary>AC-23-e and the way of the migrations: the riders of before are as they were, on the way there and on the way back.</summary>
    [Fact]
    public async Task The_riders_of_before_stay_as_they_were_on_both_ways()
    {
        await using var own = new IdentityServer(postgres);
        await own.InitializeAsync();
        var active = await own.Rider().EnterAsync();
        await own.Rider().SignInAsync();
        await (await own.Rider().EnterAsync()).DeleteAccountAsync();
        await own.ExecuteAsync(Insert(await own.AccountOfAsync(active), "Home"));
        var before = await RidersAsync();
        Assert.Equal(3, before.Count);

        await MigrateAsync(Before);
        Assert.Empty(await own.QueryAsync<string>(
            """
            SELECT tablename::text FROM pg_tables WHERE tablename = 'saved_addresses'
            UNION ALL SELECT tgname::text FROM pg_trigger WHERE tgname LIKE '%address%'
            UNION ALL SELECT proname::text FROM pg_proc WHERE pronamespace = 'identity'::regnamespace AND proname LIKE '%address%'
            """));
        Assert.Equal(before, await RidersAsync());

        await own.Host.MigrateAsync();
        Assert.Equal(before, await RidersAsync());
        Assert.Equal("""{"items":[]}""", (await active.AskAsync("/rider/saved-addresses")).Text);
        Assert.Equal("200", AppUser.Short(await active.PostAsync(
            "/rider/saved-addresses", new { id = Guid.NewGuid(), type = "Home", place = new { lat = 33.8, lng = 38.6 } })));
        await active.DeleteAccountAsync();
        Assert.Equal([0L], await own.QueryAsync<long>("SELECT count(*) FROM identity.saved_addresses"));

        Task<List<string>> RidersAsync() => own.QueryAsync<string>("SELECT to_jsonb(kept)::text FROM identity.riders AS kept ORDER BY id");

        async Task MigrateAsync(string target)
        {
            await using var scope = own.Host.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().GetService<IMigrator>()
                .MigrateAsync(target, TestContext.Current.CancellationToken);
        }
    }

    private static string Insert(Guid rider, string type, string description = "") =>
        $"""
        INSERT INTO identity.saved_addresses (rider_id, id, type, place, description, created_at, changed_at)
        VALUES ('{rider}', gen_random_uuid(), '{type}', ST_SetSRID(ST_MakePoint(38.6, 33.8), 4326)::geography, '{description}', now(), now())
        """;

    private async Task<Guid> AccountAsync() => await server.AccountOfAsync(await server.Rider().EnterAsync());

    private async Task<string> RefusalAsync(string sql) => (await Assert.ThrowsAsync<PostgresException>(() => server.ExecuteAsync(sql))).SqlState;

    private Task<List<string>> TypesAsync(Guid rider) =>
        server.QueryAsync<string>($"SELECT type FROM identity.saved_addresses WHERE rider_id = '{rider}' ORDER BY type");
}
