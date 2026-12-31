using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;

namespace Taxi.IntegrationTests.Identity;

/// <summary>
/// Two things for the saved addresses of one rider at one moment (PLAN-23 section 3.18): AC-23-i. Both sides need the row
/// of the account, so a lock on it holds them until both wait, and they meet every time.
/// </summary>
public sealed class SavedAddressRaceTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Path = "/rider/saved-addresses";
    private const string Limit = "409 identity.address_limit_reached";
    private const string Taken = "409 identity.address_type_taken";
    private const string NotFound = "404 common.not_found";
    private const string Ended = "401 identity.session_expired";

    private static readonly object Somewhere = new { lat = 33.812345, lng = 38.654321 };

    [Fact]
    public async Task Two_homes_of_one_rider()
    {
        var ends = new HashSet<(string, string)>();
        await EachAsync(async (number, rider, account) =>
        {
            var (first, second) = (Guid.NewGuid(), Guid.NewGuid());

            var end = await MeetAsync(number, account, () => SaveAsync(rider, first, "Home"), () => SaveAsync(rider, second, "Home"));

            Assert.Equal([$"Home {(end.First == "200" ? first : second)}"], await RowsAsync(account));
            ends.Add(end);
        });

        Assert.Equal([("200", Taken), (Taken, "200")], ends.Order());
    }

    [Fact]
    public async Task Two_new_addresses_for_the_last_free_place()
    {
        var ends = new HashSet<(string, string)>();
        await EachAsync(async (number, rider, account) =>
        {
            await FillAsync(account, 19);
            var (first, second) = (Guid.NewGuid(), Guid.NewGuid());

            var end = await MeetAsync(number, account, () => SaveAsync(rider, first, "Other"), () => SaveAsync(rider, second, "Other"));

            var rows = await RowsAsync(account);
            Assert.Equal(20, rows.Count);
            Assert.Equal((end.First == "200", end.Second == "200"), (rows.Contains($"Other {first}"), rows.Contains($"Other {second}")));
            ends.Add(end);
        });

        Assert.Equal([("200", Limit), (Limit, "200")], ends.Order());
    }

    [Fact]
    public async Task A_change_and_a_deletion_of_one_address()
    {
        var ends = new HashSet<(string, string)>();
        await EachAsync(async (number, rider, account) =>
        {
            var id = Guid.NewGuid();
            Assert.Equal("200", await SaveAsync(rider, id, "Other"));

            ends.Add(await MeetAsync(
                number, account,
                async () => AppUser.Short(await rider.PatchAsync($"{Path}/{id}", new { type = "Home" })),
                async () => AppUser.Short(await rider.DeleteAsync($"{Path}/{id}"))));

            Assert.Empty(await RowsAsync(account));
        });

        // The change happened before the deletion, or it found nothing.
        Assert.Equal([("200", "204"), (NotFound, "204")], ends.Order());
    }

    [Fact]
    public async Task A_new_address_and_the_deletion_of_its_account()
    {
        var ends = new HashSet<(string, string)>();
        await EachAsync(async (number, rider, account) =>
        {
            Assert.Equal("200", await SaveAsync(rider, Guid.NewGuid(), "Home"));
            var code = await rider.NewDeletionCodeAsync();

            ends.Add(await MeetAsync(
                number, account, () => SaveAsync(rider, Guid.NewGuid(), "Other"), async () => AppUser.Short(await rider.DeleteAccountAsync(code))));

            Assert.Empty(await RowsAsync(account));
            Assert.Equal([true], await server.QueryAsync<bool>($"SELECT deleted_at IS NOT NULL FROM identity.riders WHERE id = '{account}'"));
        });

        // It went with the account, or it was refused.
        Assert.Equal([("200", "204"), (Ended, "204")], ends.Order());
    }

    private static async Task<string> SaveAsync(AppUser rider, Guid id, string type) =>
        AppUser.Short(await rider.PostAsync(Path, new { id, type, place = Somewhere, description = "عنوان" }));

    private Task FillAsync(Guid account, int count) => server.ExecuteAsync(
        $"""
        INSERT INTO identity.saved_addresses (rider_id, id, type, place, description, created_at, changed_at)
        SELECT '{account}', gen_random_uuid(), 'Other', ST_SetSRID(ST_MakePoint(36, 33), 4326)::geography, '', now(), now() FROM generate_series(1, {count})
        """);

    private Task<List<string>> RowsAsync(Guid account) =>
        server.QueryAsync<string>($"SELECT concat(type, ' ', id) FROM identity.saved_addresses WHERE rider_id = '{account}'");

    private Task<(string First, string Second)> MeetAsync(int number, Guid account, Func<Task<string>> first, Func<Task<string>> second) =>
        Races.MeetAsync(server, number, $"SELECT 1 FROM identity.riders WHERE id = '{account}' FOR UPDATE", first, second);

    /// <summary>Runs every race with a rider of its own. Only their accounts are made side by side.</summary>
    private async Task EachAsync(Func<int, AppUser, Guid, Task> race)
    {
        foreach (var numbers in Enumerable.Range(0, Races.Count).Chunk(10))
        {
            var riders = await Task.WhenAll(numbers.Select(_ => server.Rider().EnterAsync()));
            foreach (var (number, rider) in numbers.Zip(riders))
            {
                await race(number, rider, await server.AccountOfAsync(rider));
            }
        }
    }
}
