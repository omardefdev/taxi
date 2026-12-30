using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Identity;

/// <summary>The number key, and the fingerprints that it makes: AC-22-m. Every test has a database of its own.</summary>
public sealed class NumberKeyTests(PostgresServer postgres) : IAsyncLifetime
{
    private const string Rows = "SELECT concat_ws(' ', id, encode(protected_key, 'hex'), created_at) FROM identity.number_keys";

    private readonly IdentityServer _server = new(postgres);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public async Task One_number_has_one_fingerprint_and_another_number_another_one()
    {
        var hash = await FindAsync(_server.Host);
        var forms = new[] { "+963944123456", "0944123456", " 0944123456 ", "٠٩٤٤١٢٣٤٥٦", "+٩٦٣٩٤٤١٢٣٤٥٦", "۰۹۴۴۱۲۳۴۵۶" };

        var prints = forms.Select(form => Print(hash!, TypedInput.Phone(form, "+9639", new())!)).ToList();

        Assert.Equal((32 * 2, 1), (prints[0].Length, prints.Distinct().Count()));
        Assert.NotEqual(prints[0], Print(hash!, PhoneNumber.Parse("+963944123457")));
        // Another database has another key.
        await using var other = new IdentityServer(postgres);
        await other.InitializeAsync();
        Assert.NotEqual(prints[0], await PrintAsync(other.Host));
    }

    [Fact]
    public async Task Many_servers_at_one_moment_make_one_key()
    {
        await using var second = _server.Start();
        await using var third = _server.Start();
        // Each question of its own scope, so that nobody waits for the first one.
        var servers = new[] { _server.Host, second, third };

        var prints = await Task.WhenAll(Enumerable.Range(0, 30).Select(number => PrintAsync(servers[number % 3])));

        Assert.Single(prints.Distinct());
        Assert.StartsWith("1 ", Assert.Single(await _server.QueryAsync<string>(Rows)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_change_of_another_key_changes_a_fingerprint()
    {
        var connection = _server.Connection;
        var (oldKey, newKey) = (TaxiHost.PanelKey, TaxiHost.NewKey());
        var before = await PrintAsync(_server.Host);
        var row = Assert.Single(await _server.QueryAsync<string>(Rows));

        await using (var restarted = _server.Start())
        {
            Assert.Equal(before, await PrintAsync(restarted));
        }

        await using (var signing = _server.Start(builder => builder.UseSetting("Identity:SigningKeys:Current", TaxiHost.NewKey())))
        {
            Assert.Equal(before, await PrintAsync(signing));
        }

        // The three steps of docs/dev/README.md section 6.
        foreach (var (current, previous) in new[] { (oldKey, newKey), (newKey, oldKey), (newKey, null) })
        {
            await using var changed = _server.Start(builder =>
            {
                builder.UseSetting("Identity:PanelKeys:Current", current);
                builder.UseSetting("Identity:PanelKeys:Previous", previous);
            });
            Assert.Equal(before, await PrintAsync(changed));
        }

        Assert.Equal([row], await _server.QueryAsync<string>(Rows));
        Assert.Equal(connection, _server.Connection);
    }

    [Fact]
    public async Task A_server_that_cannot_read_the_key_signs_riders_in_and_deletes_nobody()
    {
        // A blocked rider whose account is gone, a rider who stays, and the key of a server that knows them.
        var blocked = await _server.Rider().EnterAsync();
        await _server.BlockAsync(blocked);
        await blocked.DeleteAccountAsync(byNumber: true);
        Assert.Equal("403 identity.account_blocked", AppUser.Short(await blocked.VerifyAsync(await blocked.NewCodeAsync())));
        var row = Assert.Single(await _server.QueryAsync<string>(Rows));
        _server.Clock.Advance(TimeSpan.FromMinutes(11));

        var log = new CapturedLog();
        await using var host = _server.Start(builder =>
        {
            builder.UseSetting("Identity:PanelKeys:Current", TaxiHost.NewKey());
            log.AddTo(builder);
        });

        // A request for a code, a sign-in and a registration.
        var rider = _server.Rider();
        rider.Host = host;
        await rider.EnterAsync();
        Assert.Equal("200", await rider.TryAsync("/rider/caller"));
        // The kept block is not seen here.
        blocked.Host = host;
        Assert.Equal("Registering", (await blocked.SignInAsync()).Member("accountState"));

        // Both ways of a deletion. The code still works at a server that has the key.
        var code = await rider.NewDeletionCodeAsync();
        Assert.Equal("503 common.temporarily_unavailable", AppUser.Short(await rider.DeleteAccountAsync(code)));
        Assert.Equal("503 common.temporarily_unavailable", AppUser.Short(await rider.DeleteAccountAsync(code, rider.Phone)));
        Assert.Equal("200", await rider.TryAsync("/rider/caller"));
        Assert.Equal([row], await _server.QueryAsync<string>(Rows));
        Assert.Contains(log.Lines, line => line.Contains("The number key cannot be read", StringComparison.Ordinal));
        Assert.DoesNotContain(log.Lines, line => line.Contains(rider.Phone[4..], StringComparison.Ordinal));

        rider.Host = _server.Host;
        Assert.Equal("204", AppUser.Short(await rider.DeleteAccountAsync(code)));
    }

    private static async Task<NumberHash?> FindAsync(TaxiHost host) =>
        await host.Services.GetRequiredService<INumberKeys>().FindAsync(Cancellation);

    private static async Task<string> PrintAsync(TaxiHost host) =>
        Print(Assert.IsType<NumberHash>(await FindAsync(host)), PhoneNumber.Parse("+963944123456"));

    private static string Print(NumberHash hash, PhoneNumber phone) => Convert.ToHexString(hash.Of(phone));
}
