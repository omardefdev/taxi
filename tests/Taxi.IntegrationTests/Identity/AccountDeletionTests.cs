using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Identity;

/// <summary>
/// The deletion of an account by its rider, at the module Identity (PLAN-22 sections 3.6, 3.8 and 3.9): AC-22-f, AC-22-j,
/// AC-22-k and AC-22-l. The trips of an account are in DeletedRiderTests.
/// </summary>
public sealed class AccountDeletionTests(IdentityServer server, PostgresServer postgres) : IClassFixture<IdentityServer>
{
    private const string Expired = "409 identity.code_expired";
    private const string Ended = "401 identity.session_expired";
    private const string Blocked = "403 identity.account_blocked";
    private const string Limited = "429 common.rate_limited";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_right_code_deletes_the_account_with_everything_that_belongs_to_it(bool byNumber)
    {
        var rider = await server.Rider(language: "en").EnterAsync();
        var tablet = await rider.OnAnotherDevice().EnterAsync();
        await rider.PutAsync("/devices/current/push-token", new { service = "Fcm", token = "phone-" + rider.DeviceId });
        await tablet.PutAsync("/devices/current/push-token", new { service = "Fcm", token = "tablet-" + rider.DeviceId });
        var account = await server.AccountOfAsync(rider);
        Assert.Equal("2 2 2 2 2", await CountAsync(account, rider.Phone, rider.DeviceId));

        await rider.DeleteAccountAsync(byNumber);

        // The row keeps its identifier, its language and its state.
        Assert.Equal(
            [$"en Active {server.Clock.GetUtcNow().ToUnixTimeSeconds()} - -"],
            await server.QueryAsync<string>(
                $"""
                SELECT concat_ws(' ', language, state, floor(extract(epoch FROM deleted_at)), coalesce(phone, '-'), coalesce(name, '-'))
                FROM identity.riders WHERE id = '{account}'
                """));
        Assert.Equal("0 0 0 0 2", await CountAsync(account, rider.Phone, rider.DeviceId));
        foreach (var user in new[] { rider, tablet })
        {
            Assert.Equal(Ended, await user.TryAsync("/rider/profile"));
            Assert.Equal(Ended, AppUser.Short(await user.RefreshAsync()));
        }

        // Every session has told its end, as at a sign-out, and the account its deletion, with the identifier alone.
        var events = await server.QueryAsync<string>(
            $"""
            SELECT concat_ws(' ', type, coalesce(body ->> 'reason', body::text)) FROM identity.outbox_events
            WHERE body::text LIKE '%{account}%' AND type IN ('identity.session.ended.v1', 'identity.rider.deleted.v1') ORDER BY 1 DESC
            """);
        Assert.Equal(
            ["identity.session.ended.v1 SignedOut", "identity.session.ended.v1 SignedOut", $$"""identity.rider.deleted.v1 {"riderId": "{{account}}"}"""],
            events);
    }

    [Fact]
    public async Task A_wrong_code_changes_nothing_and_counts_an_attempt()
    {
        var rider = await server.Rider().EnterAsync();
        var code = await rider.NewDeletionCodeAsync();
        var answers = new List<string>();
        for (var turn = 0; turn < 5; turn++)
        {
            var answer = await rider.DeleteAccountAsync(CodeTests.Wrong(code), turn % 2 == 0 ? null : rider.Phone);
            answers.Add($"{AppUser.Short(answer)} {answer.Member("attemptsLeft")}".Trim());
        }

        Assert.Equal(
            ["422 identity.code_wrong 4", "422 identity.code_wrong 3", "422 identity.code_wrong 2", "422 identity.code_wrong 1", Expired],
            answers);
        Assert.Equal(Expired, AppUser.Short(await rider.DeleteAccountAsync(code)));
        Assert.Equal("200", await rider.TryAsync("/rider/caller"));
        Assert.Equal(["Active"], await server.QueryAsync<string>($"SELECT state FROM identity.riders WHERE phone = '{rider.Phone}'"));
    }

    [Theory]
    [InlineData(120, "204")]
    [InlineData(121, Expired)]
    public async Task A_code_deletes_within_its_time_and_not_a_second_longer(int seconds, string expected)
    {
        var rider = await server.Rider().EnterAsync();
        var code = await rider.NewDeletionCodeAsync();

        server.Clock.Advance(TimeSpan.FromSeconds(seconds));

        Assert.Equal(expected, AppUser.Short(await rider.DeleteAccountAsync(code)));
    }

    [Theory]
    [InlineData("", "code: required")]
    [InlineData("12a456", "code: malformed")]
    public async Task What_is_no_code_is_refused_at_its_field(string typed, string error)
    {
        var rider = await server.Rider().EnterAsync();

        Assert.Equal([error], (await rider.DeleteAccountAsync(typed)).FieldErrors());
        Assert.Equal([error], (await rider.DeleteAccountAsync(typed, rider.Phone)).FieldErrors());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_rider_who_is_registering_can_delete_too(bool hasName)
    {
        var rider = server.Rider();
        await rider.SignInAsync();
        await rider.AcceptAsync("Terms");
        if (hasName)
        {
            await rider.PostAsync("/rider/registration", new { name = "ليلى حداد" });
        }

        var account = await server.AccountOfAsync(rider);
        await rider.DeleteAccountAsync();

        Assert.Equal(
            ["Registering - -"],
            await server.QueryAsync<string>($"SELECT concat_ws(' ', state, coalesce(phone, '-'), coalesce(name, '-')) FROM identity.riders WHERE id = '{account}'"));
        // What the account accepted stays.
        Assert.Single(await server.QueryAsync<Guid>($"SELECT id FROM identity.consents WHERE account_id = '{account}'"));
    }

    /// <summary>F-12/AC-9.</summary>
    [Fact]
    public async Task The_same_number_begins_again_with_nothing_of_before()
    {
        var rider = await server.Rider().EnterAsync();
        var before = await server.AccountOfAsync(rider);
        await rider.DeleteAccountAsync();

        rider.Language = "en";
        Assert.Equal("Registering", (await rider.SignInAsync()).Member("accountState"));

        Assert.NotEqual(before, await server.AccountOfAsync(rider));
        Assert.Equal("""{"name":null,"language":"en","accountState":"Registering"}""", (await rider.AskAsync("/rider/profile")).Text);
        Assert.DoesNotContain("true", (await rider.AskAsync("/rider/consents")).Text, StringComparison.Ordinal);
        server.Clock.Advance(TimeSpan.FromMinutes(11));
        await rider.EnterAsync();
        Assert.Equal("200", await rider.TryAsync("/rider/caller"));
    }

    /// <summary>F-12/AC-10.</summary>
    [Fact]
    public async Task A_blocked_rider_deletes_with_the_number_and_the_block_stays()
    {
        var rider = await server.Rider().EnterAsync();
        await server.BlockAsync(rider);
        Assert.Equal(Blocked, await rider.TryAsync("/rider/profile"));
        Assert.Equal(Blocked, AppUser.Short(await rider.RequestDeletionCodeAsync()));

        await rider.DeleteAccountAsync(byNumber: true);
        Assert.Empty(await server.QueryAsync<Guid>($"SELECT id FROM identity.riders WHERE phone = '{rider.Phone}'"));

        // After the right code alone, again and again, and long after the code and the limit are gone.
        for (var turn = 0; turn < 2; turn++)
        {
            var code = await rider.NewCodeAsync();
            Assert.Equal("422 identity.code_wrong", AppUser.Short(await rider.VerifyAsync(CodeTests.Wrong(code))));
            Assert.Equal(Blocked, AppUser.Short(await rider.VerifyAsync(code)));
            Assert.Equal(Expired, AppUser.Short(await rider.VerifyAsync(code)));
            server.Clock.Advance(TimeSpan.FromDays(400));
        }

        // There is no account that a second deletion could delete, and the block does not follow the number to another one.
        Assert.Equal("200", AppUser.Short(await rider.RequestDeletionCodeAsync(rider.Phone)));
        Assert.Empty(await server.QueryAsync<Guid>($"SELECT id FROM identity.riders WHERE phone = '{rider.Phone}'"));
        await server.Rider().EnterAsync();
    }

    [Fact]
    public async Task An_open_trip_keeps_the_account_and_only_its_owner_hears_of_it()
    {
        var rider = await server.Rider().EnterAsync();
        var account = await server.AccountOfAsync(rider);
        server.Trips.Open(account);
        var code = await rider.NewDeletionCodeAsync();

        Assert.Equal("422 identity.code_wrong", AppUser.Short(await rider.DeleteAccountAsync(CodeTests.Wrong(code), rider.Phone)));
        var refused = await rider.DeleteAccountAsync(code, rider.Phone);
        Assert.Equal(
            ("409 identity.open_trip_exists", "لديك رحلة مفتوحة", "لا يمكن حذف الحساب قبل انتهاء الرحلة."),
            (AppUser.Short(refused), refused.Member("title"), refused.Member("detail")));
        // The code is used up.
        server.Trips.Close(account);
        Assert.Equal(Expired, AppUser.Short(await rider.DeleteAccountAsync(code)));
        Assert.Equal("200", await rider.TryAsync("/rider/caller"));

        await rider.DeleteAccountAsync();
    }

    [Fact]
    public async Task While_nobody_answers_for_the_trips_nothing_changes_and_the_code_still_works()
    {
        var rider = await server.Rider().EnterAsync();
        var code = await rider.NewDeletionCodeAsync();
        await using var alone = server.Start(builder => builder.ConfigureServices(services => services.AddSingleton<IOpenTrips, SilentTrips>()));
        rider.Host = alone;

        Assert.Equal("503 common.temporarily_unavailable", AppUser.Short(await rider.DeleteAccountAsync(code)));
        Assert.Equal("503 common.temporarily_unavailable", AppUser.Short(await rider.DeleteAccountAsync(code, rider.Phone)));
        Assert.Equal("200", await rider.TryAsync("/rider/caller"));

        rider.Host = server.Host;
        Assert.Equal("204", AppUser.Short(await rider.DeleteAccountAsync(code)));
    }

    // The limit and the fingerprint (AC-22-l)

    [Fact]
    public async Task A_deletion_does_not_give_the_number_new_messages()
    {
        var rider = await server.Rider().EnterAsync();
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        await rider.SignInAsync();
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        await rider.DeleteAccountAsync();

        Assert.Equal((Limited, 480), Limit(await rider.RequestCodeAsync()));
        Assert.Equal((Limited, 480), Limit(await rider.RequestDeletionCodeAsync(rider.Phone)));
        server.Clock.Advance(TimeSpan.FromSeconds(479));
        Assert.Equal((Limited, 1), Limit(await rider.RequestCodeAsync()));
        server.Clock.Advance(TimeSpan.FromSeconds(1));

        // The new account goes too. The moments of both deletions count together.
        await rider.SignInAsync();
        Assert.Equal((Limited, 60), Limit(await rider.RequestDeletionCodeAsync()));
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        await rider.DeleteAccountAsync();
        Assert.Equal((Limited, 60), Limit(await rider.RequestCodeAsync()));

        static (string, double?) Limit(Answer answer) => (AppUser.Short(answer), answer.PauseSeconds);
    }

    [Fact]
    public async Task A_fingerprint_goes_after_a_day_and_one_with_a_block_stays()
    {
        await using var own = new IdentityServer(postgres);
        await own.InitializeAsync();
        var blocked = await own.Rider().EnterAsync();
        await own.BlockAsync(blocked);
        await blocked.DeleteAccountAsync(byNumber: true);
        await DeleteOneAsync();
        Assert.Equal(["f 2", "t 2"], await OwnPrintsAsync());

        own.Clock.Advance(TimeSpan.FromDays(1));
        await DeleteOneAsync();
        Assert.Equal(["f 2", "f 2", "t 2"], await OwnPrintsAsync());
        own.Clock.Advance(TimeSpan.FromTicks(TimeSpan.TicksPerMillisecond));
        await DeleteOneAsync();
        // The first one is older than a day now, and the second one is not.
        Assert.Equal(["f 2", "f 2", "t 2"], await OwnPrintsAsync());
        own.Clock.Advance(TimeSpan.FromDays(400));
        await DeleteOneAsync();
        Assert.Equal(["f 2", "t 2"], await OwnPrintsAsync());
        Assert.Equal(Blocked, AppUser.Short(await blocked.VerifyAsync(await blocked.NewCodeAsync())));

        async Task DeleteOneAsync() => await (await own.Rider().EnterAsync()).DeleteAccountAsync();

        Task<List<string>> OwnPrintsAsync() =>
            own.QueryAsync<string>("SELECT concat_ws(' ', is_blocked, cardinality(sent_at)) FROM identity.number_fingerprints ORDER BY 1");
    }

    // What the database refuses (AC-22-p)

    [Fact]
    public async Task The_database_knows_no_deleted_account_with_a_name_or_a_number_and_no_other_one_without_a_number()
    {
        var (deleted, alive) = (await server.Rider().EnterAsync(), await server.Rider().EnterAsync());
        var (first, second) = (await server.AccountOfAsync(deleted), await server.AccountOfAsync(alive));
        await deleted.DeleteAccountAsync();

        foreach (var (id, change) in new[]
            {
                (first, "name = 'x'"), (first, $"phone = '{IdentityServer.NewPhone()}'"), (first, "deleted_at = NULL"),
                (second, "phone = NULL"), (second, "deleted_at = now()"), (second, "deleted_at = now(), phone = NULL"),
            })
        {
            var refusal = await Assert.ThrowsAsync<Npgsql.PostgresException>(
                () => server.ExecuteAsync($"UPDATE identity.riders SET {change} WHERE id = '{id}'"));
            Assert.Equal((change, Npgsql.PostgresErrorCodes.CheckViolation, "ck_riders_deleted_at"), (change, refusal.SqlState, refusal.ConstraintName));
        }
    }

    /// <summary>The codes of a number, and the sessions, the devices, the push tokens and the acceptances of its account.</summary>
    private async Task<string> CountAsync(Guid account, string phone, Guid mark) => Assert.Single(await server.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ',
            (SELECT count(*) FROM identity.verification_codes WHERE phone = '{phone}'),
            (SELECT count(*) FROM identity.sessions WHERE account_id = '{account}'),
            (SELECT count(*) FROM identity.devices WHERE account_id = '{account}'),
            (SELECT count(*) FROM identity.push_tokens WHERE value LIKE '%{mark}'),
            (SELECT count(*) FROM identity.consents WHERE account_id = '{account}'))
        """));

    /// <summary>A module Trips that does not answer.</summary>
    private sealed class SilentTrips : IOpenTrips
    {
        public Task<bool> HasOpenTripAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken) =>
            throw new TimeoutException("The secret of a played failure");

        public Task<IReadOnlyDictionary<Guid, Guid>> FindHeldTripsAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken) =>
            throw new TimeoutException("The secret of a played failure");
    }
}
