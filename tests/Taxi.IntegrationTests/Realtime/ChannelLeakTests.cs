using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Panel;
using Taxi.Shared.Realtime;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Realtime;

/// <summary>
/// AC-08-n: after connections, refusals and messages of both ways, the token of a connection, an
/// address that holds it and the data of an event are in no line of the log. No table has a token or
/// the data of a message that was sent at once (PLAN-08 section 3.11).
/// </summary>
public sealed class ChannelLeakTests(RealtimeServerWithoutDelivery server) : IClassFixture<RealtimeServerWithoutDelivery>
{
    private readonly List<KeyValuePair<string, string>> _secrets = [];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task After_the_life_of_a_connection_its_secrets_are_nowhere(string app)
    {
        var log = new CapturedLog();
        await using var host = server.Apps.Start(log.AddTo);
        var user = app == "rider" ? server.Apps.Rider() : await server.Apps.DriverAsync();
        user.Host = host;
        await user.EnterAsync();
        KeepToken("first access token", user.AccessToken);
        var account = await server.Apps.AccountOfAsync(user);
        var receiver = user.IsRider ? RealtimeReceiver.Rider(account) : RealtimeReceiver.Driver(account);
        var path = user.IsRider ? RealtimeRoutes.Rider : RealtimeRoutes.Driver;
        var stored = "stored-" + Guid.NewGuid().ToString("N");
        var atOnce = Keep("data of a message at once", "passing-" + Guid.NewGuid().ToString("N"));

        // A client with the token in the wrong place, one with a token that is none, and one at the other hub.
        await RefuseAsync(host, $"{path}?access_token={user.AccessToken}", null);
        await RefuseAsync(host, path, Keep("nonsense", "nonsense-" + Guid.NewGuid().ToString("N")));
        await RefuseAsync(host, user.IsRider ? RealtimeRoutes.Driver : RealtimeRoutes.Rider, user.AccessToken);

        await using (var channel = await ChannelClient.OfAsync(user))
        {
            await ChangeAsync(host, receiver, new ProbeNews(stored));
            await RealtimeServer.SendNowAsync(host, receiver, new ProbeNews(atOnce));
            await channel.WaitForAsync(stored);
            await channel.WaitForAsync(atOnce);
            // The time is in the token, so the second one is another text.
            server.Apps.Clock.Advance(TimeSpan.FromSeconds(1));
            await user.RefreshAsync();
            Assert.NotEqual(_secrets[0].Value, user.AccessToken);
            KeepToken("second access token", user.AccessToken);
            await user.SignOutAsync();
            await channel.WaitForCloseAsync();
        }

        await RefuseAsync(host, path, user.AccessToken);

        // The log at its finest level, also of what the settings of the server leave out
        await WaitForLineAsync(log, $"GET {path} 101");
        Assert.Contains(log.Lines, line => line.Contains("INSERT INTO identity.outbox_events", StringComparison.Ordinal));
        AssertClean("the log", log.Lines);
        Assert.DoesNotContain(log.Lines, line => line.Contains(stored, StringComparison.OrdinalIgnoreCase));

        await SearchTablesAsync(server.Apps.QueryAsync<string>, server.Apps.QueryAsync<long>);
        // The search sees what is there: a message with a change is an event of its module.
        Assert.Single(await server.Apps.QueryAsync<string>($"SELECT type FROM identity.outbox_events WHERE body::text LIKE '%{stored}%'"));
    }

    [Fact]
    public async Task After_the_life_of_a_connection_of_the_panel_its_secrets_are_nowhere()
    {
        var log = new CapturedLog();
        await using var host = server.Staff.Start(log.AddTo);
        var session = (await server.Staff.SignInAsync(await server.Staff.JoinAsync("Auditor")))!.Value;
        using var browser = Browser.Of(host, session);
        var cookie = Keep("cookie of the session", browser.Cookie(PanelCookies.Session)!);
        Keep("cookie of the session, its end", cookie[^40..]);
        var atOnce = Keep("data of a message at once", "passing-" + Guid.NewGuid().ToString("N"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => ChannelClient.OfAsync(host, browser, "https://elsewhere.example"));
        await using (var channel = await ChannelClient.OfAsync(host, browser))
        {
            await RealtimeServer.SendNowAsync(host, RealtimeReceiver.StaffWith(Permissions.Support.AuditView), new ProbeNews(atOnce));
            await channel.WaitForAsync(atOnce);
        }

        await WaitForLineAsync(log, $"GET {RealtimeRoutes.Admin} 101");
        AssertClean("the log", log.Lines);
        await SearchTablesAsync(server.Staff.QueryAsync<string>, server.Staff.QueryAsync<long>);
    }

    /// <summary>The line of a connection comes when it has ended, a moment after the client knows it.</summary>
    private static Task WaitForLineAsync(CapturedLog log, string start) =>
        EventHost.WaitUntilAsync(() => log.Lines.Any(line => line.Contains(start, StringComparison.Ordinal)));

    private string Keep(string name, string secret)
    {
        _secrets.Add(new(name, secret));
        return secret;
    }

    private void KeepToken(string name, string token)
    {
        Keep(name, token);
        Keep(name + ", its signature", token.Split('.')[2]);
    }

    private static async Task RefuseAsync(TaxiHost host, string path, string? token) =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => ChannelClient.ConnectAsync(host, path, request =>
        {
            if (token is not null)
            {
                request.Headers.Authorization = "Bearer " + token;
            }
        }));

    /// <summary>A change of the module Identity with its message.</summary>
    private async Task ChangeAsync(TaxiHost host, RealtimeReceiver receiver, ProbeNews data)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().RunAsync<bool>(
            null,
            async () =>
            {
                scope.ServiceProvider.GetRequiredService<ISessionStore>().Add(
                    Device.Create(AccountKind.Rider, Guid.NewGuid(), Guid.NewGuid(), server.Apps.Clock.GetUtcNow()));
                scope.ServiceProvider.GetRequiredService<IRealtimeSender>().SendWithChange(
                    receiver, RealtimeSubject.Record("probe", Guid.NewGuid(), sequence: 1), data);
                await Task.CompletedTask;
                return true;
            },
            Cancellation);
    }

    /// <summary>Every table of every module, after the last event was handled.</summary>
    private async Task SearchTablesAsync(Func<string, Task<List<string>>> texts, Func<string, Task<List<long>>> numbers)
    {
        var tables = await texts(
            "SELECT table_schema || '.' || table_name FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog', 'information_schema', 'public') AND table_type = 'BASE TABLE'");
        Assert.All(["identity.sessions", "identity.outbox_events", "messaging.outbox_events"], table => Assert.Contains(table, tables));
        await EventHost.WaitUntilAsync(async () =>
            await numbers("SELECT count(*) FROM identity.outbox_events WHERE handled_at IS NULL") is [0L]);
        foreach (var table in tables)
        {
            AssertClean(table, await texts($"SELECT row_to_json(row)::text FROM {table} row"));
        }
    }

    /// <summary>Names the secret and never shows it: the output of a test is a log too.</summary>
    private void AssertClean(string place, IReadOnlyList<string> texts)
    {
        var found = from secret in _secrets
                    where texts.Any(text => text.Contains(secret.Value, StringComparison.OrdinalIgnoreCase))
                    select secret.Key;
        Assert.True(!found.Any(), $"In {place}: {string.Join(", ", found)}");
    }
}
