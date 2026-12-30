using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Infrastructure;

namespace Taxi.IntegrationTests.Identity;

/// <summary>AC-22-p: the riders, the codes and the sessions of the version of before, and what the migrations of PLAN-22 leave of them.</summary>
public class RidersFromBeforeTests(PostgresServer postgres)
{
    private const string Before = "PushTokens";

    [Fact]
    public async Task Every_rider_code_and_session_from_before_goes_on_as_it_was()
    {
        await using var server = new IdentityServer(postgres);
        await server.InitializeAsync();
        var active = await server.Rider().EnterAsync();
        var registering = server.Rider();
        await registering.SignInAsync();
        var waiting = server.Rider();
        var code = await waiting.NewCodeAsync();

        // The way back takes the new columns and tables away. What is left is what the version of before wrote.
        await MigrateAsync(server, Before);
        var before = await RowsAsync(server);
        Assert.Equal(2 + 3 + 2 + 2, before.Count);

        await server.Host.MigrateAsync();

        Assert.Equal(before, await RowsAsync(server));
        Assert.Equal(["SignIn"], await server.QueryAsync<string>("SELECT DISTINCT purpose FROM identity.verification_codes"));
        Assert.Equal([0L], await server.QueryAsync<long>("SELECT count(*) FROM identity.riders WHERE deleted_at IS NOT NULL"));

        // An account that was active stays so, and nobody asks it for an acceptance (PLAN-22 section 3.2).
        Assert.Equal(["0"], await server.QueryAsync<string>("SELECT count(*)::text FROM identity.consents"));
        Assert.Equal("200", await active.TryAsync("/rider/caller"));
        Assert.Equal(HttpStatusCode.OK, (await active.RefreshAsync()).Status);
        Assert.Equal("Active", (await active.OnAnotherDevice().SignInAsync()).Member("accountState"));
        Assert.Equal("403 identity.consent_required", await registering.TryAsync("/rider/caller"));
        // The code from before still signs in, and the rest goes the way of today.
        Assert.Equal("Registering", (await waiting.VerifyAsync(code)).Member("accountState"));
        await active.DeleteAccountAsync();
    }

    [Fact]
    public async Task The_way_back_works_with_deleted_accounts()
    {
        await using var server = new IdentityServer(postgres);
        await server.InitializeAsync();
        foreach (var rider in (AppUser[])[server.Rider(), server.Rider()])
        {
            await rider.EnterAsync();
            await rider.DeleteAccountAsync();
        }

        await MigrateAsync(server, Before);

        Assert.Equal(["true true"], await server.QueryAsync<string>(
            "SELECT DISTINCT concat_ws(' ', (phone = concat('deleted ', id))::text, (name IS NULL)::text) FROM identity.riders"));
        Assert.Equal(
            ["NO "], await server.QueryAsync<string>(
                "SELECT concat(is_nullable, ' ', column_default) FROM information_schema.columns WHERE table_schema = 'identity' AND table_name = 'riders' AND column_name = 'phone'"));
    }

    /// <summary>Each row with the columns that the version of before knows.</summary>
    private static async Task<List<string>> RowsAsync(IdentityServer server)
    {
        var rows = new List<string>();
        foreach (var table in (string[])["riders", "verification_codes", "devices", "sessions"])
        {
            rows.AddRange((await server.QueryAsync<string>(
                $"SELECT (to_jsonb(kept) - 'purpose' - 'deleted_at')::text FROM identity.{table} AS kept ORDER BY id")).Select(row => $"{table} {row}"));
        }

        return rows;
    }

    private static async Task MigrateAsync(IdentityServer server, string target)
    {
        await using var scope = server.Host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().GetService<IMigrator>()
            .MigrateAsync(target, TestContext.Current.CancellationToken);
    }
}
