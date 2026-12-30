using Taxi.IntegrationTests.Trips;

namespace Taxi.IntegrationTests.Identity;

/// <summary>
/// Two things for one account at one moment (PLAN-22 section 3.15): AC-22-o. A lock that both sides need holds them until
/// both wait, so that they meet every time.
/// </summary>
public sealed class AccountRaceTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Expired = "409 identity.code_expired";

    [Fact]
    public async Task Two_deletions_of_one_account()
    {
        var ends = new HashSet<(string, string)>();
        await EachAsync(EnteredAsync, async (number, rider) =>
        {
            var account = await server.AccountOfAsync(rider);
            var code = await rider.NewDeletionCodeAsync();

            ends.Add(await MeetAsync(
                number, rider, async () => AppUser.Short(await rider.DeleteAccountAsync(code)),
                async () => AppUser.Short(await rider.DeleteAccountAsync(code, rider.Phone))));

            Assert.Equal(["1 0 0 1"], await RowsAsync(account, rider.Phone));
        });

        Assert.Equal([("204", Expired), (Expired, "204")], ends.Order());
    }

    [Fact]
    public async Task A_deletion_and_a_sign_in_with_the_same_number()
    {
        var ends = new HashSet<(string, string, string)>();
        await EachAsync(EnteredAsync, async (number, rider) =>
        {
            var account = await server.AccountOfAsync(rider);
            var code = await rider.NewDeletionCodeAsync();
            var phone = rider.OnAnotherDevice();

            var (deletion, state) = await MeetAsync(
                number, rider, async () => AppUser.Short(await rider.DeleteAccountAsync(code)), async () => (await phone.SignInAsync()).Member("accountState")!);

            // Either the old account is gone and a new one stands, or the sign-in took the code away from the deletion.
            var isGone = deletion == "204";
            Assert.Equal(!isGone, account == await server.AccountOfAsync(phone));
            Assert.Equal([isGone ? "1 1 0 1" : "0 3 2 0"], await RowsAsync(account, rider.Phone));
            Assert.Equal("200", await phone.TryAsync("/rider/profile"));
            ends.Add((deletion, state, await rider.TryAsync("/rider/caller")));
        });

        Assert.Equal([("204", "Registering", "401 identity.session_expired"), (Expired, "Active", "200")], ends.Order());
    }

    [Fact]
    public async Task A_deletion_and_a_request_for_a_code()
    {
        var ends = new HashSet<(string, string)>();
        await EachAsync(EnteredAsync, async (number, rider) =>
        {
            var account = await server.AccountOfAsync(rider);
            var code = await rider.NewDeletionCodeAsync();

            var (deletion, request) = await MeetAsync(
                number, rider, async () => AppUser.Short(await rider.DeleteAccountAsync(code)), () => rider.RequestCodeAsync());

            // It is the third message of the window in both orders: the fingerprint kept what the deletion removed.
            Assert.Equal(600, request.Json.GetProperty("newCodeInSeconds").GetInt32());
            Assert.Equal("429 common.rate_limited", AppUser.Short(await rider.RequestCodeAsync()));
            var isGone = deletion == "204";
            Assert.Equal([isGone ? "1 1 0 1" : "0 3 1 0"], await RowsAsync(account, rider.Phone));
            ends.Add((deletion, AppUser.Short(request)));
        });

        Assert.Equal([("204", "200"), (Expired, "200")], ends.Order());
    }

    [Fact]
    public async Task Two_acceptances_of_one_version() => await EachAsync(SignedInAsync, async (number, rider) =>
    {
        var account = await server.AccountOfAsync(rider);

        var (first, second) = await Races.MeetAsync(
            server, number, HoldOf(account), () => rider.AcceptAsync("Terms"), () => rider.AcceptAsync("Terms"));

        Assert.Equal(("200", first.Text), (AppUser.Short(first), second.Text));
        Assert.Equal(["Terms"], await AcceptedAsync(account));
    });

    [Fact]
    public async Task The_name_and_the_last_acceptance()
    {
        var ends = new HashSet<(string, string)>();
        await EachAsync(SignedInAsync, async (number, rider) =>
        {
            var account = await server.AccountOfAsync(rider);
            await rider.AcceptAsync("Terms");

            ends.Add(await Races.MeetAsync(
                server, number, HoldOf(account),
                async () => (await rider.PostAsync("/rider/registration", new { name = "ليلى حداد" })).Member("accountState")!,
                async () => (await rider.AcceptAsync("PrivacyPolicy")).Member("accountState")!));

            Assert.Equal("200", await rider.TryAsync("/rider/caller"));
            Assert.Equal(["PrivacyPolicy", "Terms"], await AcceptedAsync(account));
            Assert.Single(await server.QueryAsync<Guid>(
                $"SELECT id FROM identity.outbox_events WHERE type = 'identity.rider.registered.v1' AND ordering_key = '{account}'"));
        });

        // Whoever comes second makes the account active.
        Assert.Equal([("Active", "Registering"), ("Registering", "Active")], ends.Order());
    }

    private static string HoldOf(Guid account) => $"SELECT 1 FROM identity.riders WHERE id = '{account}' FOR UPDATE";

    private Task<AppUser> EnteredAsync() => server.Rider().EnterAsync();

    private async Task<AppUser> SignedInAsync()
    {
        var rider = server.Rider();
        await rider.SignInAsync();
        return rider;
    }

    /// <summary>Runs every race with a rider of its own. Only their accounts are made side by side.</summary>
    private static async Task EachAsync(Func<Task<AppUser>> make, Func<int, AppUser, Task> race)
    {
        foreach (var numbers in Enumerable.Range(0, Races.Count).Chunk(10))
        {
            var riders = await Task.WhenAll(numbers.Select(_ => make()));
            foreach (var (number, rider) in numbers.Zip(riders))
            {
                await race(number, rider);
            }
        }
    }

    /// <summary>Both sides wait for the turn of the number.</summary>
    private Task<(TFirst First, TSecond Second)> MeetAsync<TFirst, TSecond>(
        int number, AppUser rider, Func<Task<TFirst>> first, Func<Task<TSecond>> second) => Races.MeetAsync(
        server, number, $"SELECT pg_advisory_xact_lock(hashtextextended('identity.phone {rider.Phone}', 0))", first, second);

    /// <summary>Whether the account is deleted, the codes of the number, the sessions of the account, and the events of its deletion.</summary>
    private Task<List<string>> RowsAsync(Guid account, string phone) => server.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ',
            (SELECT count(*) FROM identity.riders WHERE id = '{account}' AND deleted_at IS NOT NULL AND phone IS NULL),
            (SELECT count(*) FROM identity.verification_codes WHERE phone = '{phone}'),
            (SELECT count(*) FROM identity.sessions WHERE account_id = '{account}' AND ended_at IS NULL),
            (SELECT count(*) FROM identity.outbox_events WHERE type = 'identity.rider.deleted.v1' AND ordering_key = '{account}'))
        """);

    private Task<List<string>> AcceptedAsync(Guid account) =>
        server.QueryAsync<string>($"SELECT document_type FROM identity.consents WHERE account_id = '{account}' ORDER BY 1");
}
