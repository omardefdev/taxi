using System.Globalization;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Identity;

/// <summary>
/// A saved address tells where a person lives (PLAN-23 section 3.1). After addresses that are saved, changed, refused by
/// each rule, read and deleted, no place and no description is in a line of the log, in an event, in a message, in a kept
/// answer, in an audit entry or in an answer of an error: AC-23-j. After the deletion of the account it is in no column of
/// any table: AC-23-h.
/// </summary>
public sealed class SavedAddressLeakTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Path = "/rider/saved-addresses";
    private const string Words = "zqaddress زقعنوان";

    /// <summary>Invented places, with digits that nothing else has.</summary>
    private static readonly (double Lat, double Lng)[] Places = [(34.713591, 38.924637), (34.862719, 38.517283)];

    /// <summary>The words, and each number as it is written and as the database keeps a point.</summary>
    private static readonly string[] Secrets =
    [
        "zqaddress", "زقعنوان",
        .. Places.SelectMany(place => (double[])[place.Lat, place.Lng]).SelectMany(number => (string[])
        [
            number.ToString(CultureInfo.InvariantCulture), number.ToString(CultureInfo.InvariantCulture).Replace('.', ','),
            Convert.ToHexString(BitConverter.GetBytes(number)),
        ]),
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Nothing_of_an_address_is_where_it_does_not_belong(bool byNumber)
    {
        var log = new CapturedLog();
        await using var host = server.Start(log.AddTo);
        var rider = server.Rider();
        rider.Host = host;
        await rider.EnterAsync();
        var account = await server.AccountOfAsync(rider);
        var (home, other) = (Guid.NewGuid(), Guid.NewGuid());

        await TakeAsync(rider.PostAsync(Path, Body(home, "Home", 0)));
        await TakeAsync(rider.PostAsync(Path, Body(other, "Other", 1)));
        await TakeAsync(rider.PatchAsync($"{Path}/{other}", new { type = "Work", place = Point(0), description = Words + " 2" }));
        await TakeAsync(rider.AskAsync(Path));

        // Refused by each rule. No refusal says what was sent.
        var refusals = new List<Answer>
        {
            await rider.PostAsync(Path, Body(Guid.NewGuid(), "Home", 1)),
            await rider.PatchAsync($"{Path}/{other}", new { type = "Home", place = Point(1), description = Words }),
            await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Other", place = Point(1), description = Words + "\n" + Words }),
            await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Other", place = Point(1), description = Words + new string('x', 100) }),
            await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = Words, place = Point(1) }),
            await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Other", place = new { lat = Places[0].Lat, lng = Words } }),
            await rider.PostAsync(Path, new { id = Guid.NewGuid(), type = "Other", place = new { lat = Places[0].Lat, lng = 180 + Places[0].Lng } }),
            await rider.PatchAsync($"{Path}/{Guid.NewGuid()}", new { place = Point(1), description = Words }),
        };
        await host.SetAsync("cfg.maps.saved_addresses_max", "2");
        refusals.Add(await rider.PostAsync(Path, Body(Guid.NewGuid(), "Other", 1)));
        // A write that fails in the database.
        await server.ExecuteAsync("ALTER TABLE identity.saved_addresses RENAME TO gone");
        try
        {
            refusals.Add(await rider.PostAsync(Path, Body(Guid.NewGuid(), "Other", 1)));
        }
        finally
        {
            await server.ExecuteAsync("ALTER TABLE identity.gone RENAME TO saved_addresses");
        }

        Assert.Equal([409, 409, 400, 400, 400, 400, 400, 404, 409, 500], refusals.Select(answer => (int)answer.Status));
        Assert.Equal("409 identity.address_limit_reached", AppUser.Short(refusals[8]));
        Assert.DoesNotContain(refusals, answer => IsSecret(answer.Text));

        // The search finds both, in the one table where they belong.
        var columns = await ColumnsAsync();
        Assert.Equal(["identity.saved_addresses.description", "identity.saved_addresses.place"], columns);

        await rider.DeleteAccountAsync(byNumber);

        Assert.Empty(await ColumnsAsync());
        Assert.Equal([0L], await server.QueryAsync<long>($"SELECT count(*) FROM identity.saved_addresses WHERE rider_id = '{account}'"));
        // The number that registers again has an empty list (F-12/AC-9).
        await rider.EnterAsync();
        Assert.NotEqual(account, await server.AccountOfAsync(rider));
        Assert.Equal("""{"items":[]}""", (await rider.AskAsync(Path)).Text);

        foreach (var part in (string[])["INSERT INTO identity.saved_addresses", "UPDATE identity.saved_addresses", Path])
        {
            Assert.Contains(log.Lines, line => line.Contains(part, StringComparison.Ordinal));
        }

        Assert.DoesNotContain(log.Lines, IsSecret);
        await host.SetAsync("cfg.maps.saved_addresses_max", "20");

        static async Task TakeAsync(Task<Answer> asked)
        {
            var answer = await asked;
            Assert.Equal("200", AppUser.Short(answer));
            Assert.True(IsSecret(answer.Text), "The owner reads his address.");
        }
    }

    private static object Point(int place) => new { lat = Places[place].Lat, lng = Places[place].Lng };

    private static object Body(Guid id, string type, int place) => new { id, type, place = Point(place), description = Words };

    private static bool IsSecret(string text) => Array.Exists(Secrets, secret => text.Contains(secret, StringComparison.OrdinalIgnoreCase));

    /// <summary>Every column of every table that holds a place or a word of an address: the events, the messages, the kept answers and the audit entries too.</summary>
    private async Task<SortedSet<string>> ColumnsAsync()
    {
        var found = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var table in await server.QueryAsync<string>(
            "SELECT concat(schemaname, '.', tablename) FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema', 'public')"))
        {
            var rows = await server.QueryAsync<string>(
                $"SELECT concat('{table}.', field.key, ' ', field.value) FROM {table} AS kept, jsonb_each_text(to_jsonb(kept)) AS field");
            found.UnionWith(rows.Where(IsSecret).Select(row => row.Split(' ')[0]));
        }

        return found;
    }
}
