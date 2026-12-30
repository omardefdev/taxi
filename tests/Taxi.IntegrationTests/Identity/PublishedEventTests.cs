using System.Text.Json;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Identity;

/// <summary>The events of PLAN-05 section 3.8: AC-05-n.</summary>
public sealed class PublishedEventTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    [Fact]
    public async Task The_life_of_a_session_is_three_events_that_hold_identifiers_only()
    {
        var rider = await server.Rider().EnterAsync();
        await rider.RefreshAsync();
        await rider.SignOutAsync();

        var (account, session, device) = await FindAsync(rider);
        Assert.Equal(
            [
                $$"""identity.rider.registered.v1 {{account}} 3 {"riderId":"{{account}}"}""",
                $$"""identity.session.started.v1 {{session}} 1 {"accountId":"{{account}}","accountKind":"Rider","deviceId":"{{device}}","sessionId":"{{session}}"}""",
                $$"""identity.session.ended.v1 {{session}} 3 {"accountId":"{{account}}","accountKind":"Rider","deviceId":"{{device}}","reason":"SignedOut","sessionId":"{{session}}"}""",
            ],
            await EventsAsync(account));
    }

    [Fact]
    public async Task A_second_device_of_a_driver_ends_the_first_session_before_the_new_one_starts()
    {
        var first = await (await server.DriverAsync()).EnterAsync();
        var (account, session, device) = await FindAsync(first);
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        var second = await first.OnAnotherDevice().EnterAsync();

        var (_, newSession, newDevice) = await FindAsync(second);
        Assert.Equal(
            [
                $"started {session} {device} ", $"ended {session} {device} AnotherDevice", $"started {newSession} {newDevice} ",
            ],
            (await ReadAsync(account)).Select(stored =>
            {
                var body = JsonDocument.Parse(stored.Body).RootElement;
                var reason = body.TryGetProperty("reason", out var value) ? value.GetString() : "";
                return $"{stored.Type.Split('.')[2]} {body.GetProperty("sessionId")} {body.GetProperty("deviceId")} {reason}";
            }));
    }

    [Fact]
    public async Task What_is_refused_has_no_event()
    {
        var rider = server.Rider();
        var code = await rider.NewCodeAsync();
        var before = await server.QueryAsync<long>("SELECT count(*) FROM identity.outbox_events");

        await rider.VerifyAsync(code[..^1] + (code[^1] == '0' ? '1' : '0'));
        await rider.RefreshAsync("abc");

        Assert.Equal(before, await server.QueryAsync<long>("SELECT count(*) FROM identity.outbox_events"));
    }

    private async Task<(string Account, string Session, string Device)> FindAsync(AppUser user)
    {
        var row = Assert.Single(await server.QueryAsync<string>(
            $"""
            SELECT concat_ws(' ', session.account_id, session.id, device.id)
            FROM identity.sessions session JOIN identity.devices device ON device.id = session.device_id
            WHERE device.app_device_id = '{user.DeviceId}'
            """)).Split(' ');
        return (row[0], row[1], row[2]);
    }

    private async Task<IEnumerable<string>> EventsAsync(string account) =>
        (await ReadAsync(account)).Select(stored => $"{stored.Type} {stored.Key} {stored.Sequence} {Sorted(stored.Body)}")
        .OrderBy(text => text.Contains("registered", StringComparison.Ordinal) ? 0 : text.Contains("started", StringComparison.Ordinal) ? 1 : 2);

    /// <summary>In the order in which they were stored.</summary>
    private async Task<IReadOnlyList<Stored>> ReadAsync(string account) =>
        [.. (await server.QueryAsync<string>(
            $"""
            SELECT json_build_object('Type', type, 'Key', ordering_key, 'Sequence', sequence, 'Body', body::text)::text
            FROM identity.outbox_events WHERE body::text LIKE '%{account}%'
            ORDER BY occurred_at, ordinal
            """)).Select(row => JsonSerializer.Deserialize<Stored>(row)!)];

    private static string Sorted(string body) => JsonSerializer.Serialize(
        JsonDocument.Parse(body).RootElement.EnumerateObject().OrderBy(member => member.Name, StringComparer.Ordinal)
            .ToDictionary(member => member.Name, member => member.Value.GetString()));

    private sealed record Stored(string Type, string Key, long Sequence, string Body);
}
