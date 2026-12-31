using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Identity;

/// <summary>
/// AC-22-v: after a registration, a deletion in both ways, a wrong code, a refusal for an open trip, a blocked number that
/// signs in again and a server whose number key cannot be read, no number, no name, no code, no text of an SMS, no
/// fingerprint and no key stands where none belongs.
/// </summary>
public sealed partial class DeletionLeakTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Name = "Zqnoura زقنورة";

    [Fact]
    public async Task Nothing_of_a_deletion_is_where_it_does_not_belong()
    {
        var log = new CapturedLog();
        await using var host = server.Start(log.AddTo);
        var codes = new List<string>();
        var texts = new List<string>();

        // A registration and a deletion with the session, after a wrong code, an ended one and an open trip.
        var first = await RegisterAsync(host);
        var account = await server.AccountOfAsync(first);
        server.Trips.Open(account);
        await RefuseAsync(first, null, "409 identity.open_trip_exists");
        server.Trips.Close(account);
        await DeleteAsync(first, null);

        // A blocked rider deletes with the number, and signs in again.
        var second = await RegisterAsync(host);
        await server.BlockAsync(second);
        await DeleteAsync(second, second.Phone);
        await RefuseSignInAsync(second);

        // A number without a rider.
        var stranger = On(host);
        await stranger.RequestDeletionCodeAsync(stranger.Phone);
        await stranger.DeleteAccountAsync("123456", stranger.Phone);

        // A server that cannot read the number key.
        await using var blind = server.Start(builder =>
        {
            builder.UseSetting("Identity:PanelKeys:Current", TaxiHost.NewKey());
            log.AddTo(builder);
        });
        var third = await RegisterAsync(blind);
        var refused = Keep(await third.NewDeletionCodeAsync());
        Assert.Equal("503 common.temporarily_unavailable", AppUser.Short(await third.DeleteAccountAsync(refused)));

        var hash = (await host.Services.GetRequiredService<INumberKeys>().FindAsync(TestContext.Current.CancellationToken))!;
        var key = await KeyAsync(host);
        var users = (AppUser[])[first, second, stranger, third];
        texts.AddRange(users.SelectMany(user => user.Messages()));
        var bytes = users.Select(user => hash.Of(PhoneNumber.Parse(user.Phone))).Append(key).ToList();
        var secrets = (string[])
        [
            "Zqnoura", "زقنورة", .. users.Select(user => user.Phone[4..]), .. texts,
            .. bytes.Select(Convert.ToHexString), .. bytes.Select(Convert.ToBase64String),
        ];

        // The log at its finest level
        Assert.True(log.Lines.Count > 200, "There are not enough lines to read.");
        foreach (var part in (string[])
            ["INSERT INTO identity.number_fingerprints", "DELETE FROM identity.sessions", "/api/v1/auth/account-deletion", "The number key cannot be read"])
        {
            Assert.Contains(log.Lines, line => line.Contains(part, StringComparison.Ordinal));
        }

        AssertWithout(log.Lines, secrets, codes);

        // Every table of every module: the events, the messages of the channel, the kept answers and the audit entries among them
        var places = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var table in await server.QueryAsync<string>(
            "SELECT concat(schemaname, '.', tablename) FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema', 'public')"))
        {
            var rows = await server.QueryAsync<string>(
                $"SELECT concat('{table}.', field.key, ' ', field.value) FROM {table} AS kept, jsonb_each_text(to_jsonb(kept)) AS field");
            places.UnionWith(rows.Where(row => Array.Exists(secrets, secret => row.Contains(secret, StringComparison.OrdinalIgnoreCase))).Select(row => row.Split(' ')[0]));
            Assert.DoesNotContain(rows, row => codes.Exists(code => HasCode(row, code)));
        }

        Assert.Equal(
            ["identity.number_fingerprints.fingerprint", "identity.riders.name", "identity.riders.phone", "identity.verification_codes.phone"], places);
        // Of the accounts only the third one stands there with a name and a number.
        Assert.Equal([third.Phone], await server.QueryAsync<string>($"SELECT phone FROM identity.riders WHERE name = '{Name}'"));
        Assert.Equal(
            [$$"""{"riderId": "{{account}}"}"""],
            await server.QueryAsync<string>($"SELECT body::text FROM identity.outbox_events WHERE type = 'identity.rider.deleted.v1' AND ordering_key = '{account}'"));

        AppUser On(TaxiHost where)
        {
            var user = server.Rider();
            user.Host = where;
            return user;
        }

        string Keep(string code)
        {
            codes.Add(code);
            return code;
        }

        async Task<AppUser> RegisterAsync(TaxiHost where)
        {
            var user = On(where);
            Assert.Equal("200", AppUser.Short(await user.VerifyAsync(Keep(await user.NewCodeAsync()))));
            await user.PostAsync("/rider/registration", new { name = Name });
            await user.AcceptAsync("Terms");
            Assert.Equal("Active", (await user.AcceptAsync("PrivacyPolicy")).Member("accountState"));
            return user;
        }

        async Task RefuseAsync(AppUser user, string? phone, string expected)
        {
            var code = Keep(await user.NewDeletionCodeAsync(phone));
            Assert.Equal("422 identity.code_wrong", AppUser.Short(await user.DeleteAccountAsync(Keep(CodeTests.Wrong(code)), phone)));
            Assert.Equal(expected, AppUser.Short(await user.DeleteAccountAsync(code, phone)));
        }

        async Task DeleteAsync(AppUser user, string? phone) =>
            Assert.Equal("204", AppUser.Short(await user.DeleteAccountAsync(Keep(await user.NewDeletionCodeAsync(phone)), phone)));

        async Task RefuseSignInAsync(AppUser user) =>
            Assert.Equal("403 identity.account_blocked", AppUser.Short(await user.VerifyAsync(Keep(await user.NewCodeAsync()))));
    }

    /// <summary>The number of a migration held the digits of a random code once, and the test failed for it.</summary>
    [Fact]
    public void The_search_finds_a_code_and_takes_no_number_of_a_migration_for_one()
    {
        Assert.All(
            ["identity.outbox_events.body {\"code\": \"122719\"}", "Your code is 122719.", "identity.riders.migration 20261227190000", "9122719"],
            text => Assert.True(HasCode(text, "122719"), text));
        Assert.False(HasCode("tracking.__ef_migrations_history.migration_id 20261227190000_Places", "122719"));
    }

    /// <summary>The number key itself, as the server opens it.</summary>
    private async Task<byte[]> KeyAsync(TaxiHost host)
    {
        var stored = Assert.Single(await server.QueryAsync<byte[]>("SELECT protected_key FROM identity.number_keys"));
        var key = host.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("taxi number key 1").Unprotect(stored);
        Assert.Equal(32, key.Length);
        return key;
    }

    private static void AssertWithout(IReadOnlyList<string> lines, string[] secrets, List<string> codes)
    {
        for (var place = 0; place < secrets.Length; place++)
        {
            // The secret itself does not belong into the output of a test either.
            Assert.False(lines.Any(line => line.Contains(secrets[place], StringComparison.OrdinalIgnoreCase)), $"The log has the secret {place}.");
        }

        Assert.DoesNotContain(lines, line => codes.Exists(code => HasCode(line, code)));
    }

    /// <summary>Six digits also turn up by chance in an identifier, in a hash, in the parts of a second and in the number of a migration.</summary>
    private static bool HasCode(string text, string code) => ByChance().Replace(text, " ").Contains(code, StringComparison.Ordinal);

    [GeneratedRegex(
        @"[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}|[0-9a-f]{16,}|:[0-9]{2}\.[0-9]+|[0-9]+\.[0-9]+|(?<=\bmigration_id )[0-9]{14}",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ByChance();
}
