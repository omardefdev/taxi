using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// What the races of the codes and of the completion share. Each side gets the answer that fits the order in which the two
/// came, and the rows say the same. The races stand in three classes, because the tests of one class wait for each other.
/// </summary>
public abstract class CodeRaces(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private protected const string Done = "200";
    private protected const string Lost = "409 trips.invalid_transition";
    private protected const string WrongState = "trips.invalid_transition";

    private protected static readonly Actor Sara = CatalogCalls.StaffWith(Permissions.Trips.TripCodeView, Permissions.Trips.TripAssist);

    private Guid _account;

    private protected TripHost Host { get; private set; } = null!;

    private protected AppUser Rider { get; private set; } = null!;

    private protected AppUser Driver { get; private set; } = null!;

    private protected static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        Host = await StartAsync(server);
        (Rider, Driver) = (await Host.RiderAsync(), await Host.DriverAsync());
        _account = await Host.AccountOfAsync(Driver);
    }

    /// <summary>No pair of a class waited for each other for ever.</summary>
    public async ValueTask DisposeAsync()
    {
        Assert.Equal([0L], await Host.QueryAsync<long>("SELECT deadlocks FROM pg_stat_database WHERE datname = current_database()"));
        await Host.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    /// <summary>Lets two sides meet at a trip that nobody can change until both wait.</summary>
    private protected Task<(string First, string Second)> MeetAsync(int number, Guid trip, Func<Task<string>> first, Func<Task<string>> second) =>
        Races.MeetAsync(server, number, Races.HoldOf(trip), first, second);

    /// <summary>A hundred meetings of a driver who waits at the pickup point with somebody else.</summary>
    /// <param name="first">One side, with the trip and its code.</param>
    /// <param name="second">The other side.</param>
    /// <param name="ends">Every end that can be: both answers, and the state with its codes. Each comes at least once.</param>
    /// <param name="prepare">What happens to the code before, or null.</param>
    private protected async Task RaceAsync(
        Func<Guid, string, Task<string>> first, Func<Guid, string, Task<string>> second,
        IReadOnlyList<(string First, string Second, string Rows)> ends, string? prepare = null)
    {
        var seen = new HashSet<(string, string, string)>();
        for (var number = 0; number < Races.Count; number++)
        {
            var id = await InAsync(TripState.Arrived);
            var code = await Host.CodeOfAsync(id);
            if (prepare is not null)
            {
                await Host.QueryAsync<int>($"{prepare} WHERE trip_id = '{id}' RETURNING 1");
            }

            var end = await MeetAsync(number, id, () => first(id, code), () => second(id, code));

            seen.Add((end.First, end.Second, Assert.Single(await Host.QueryAsync<string>(
                $"""
                SELECT concat(trip.state, ' ', (
                    SELECT string_agg(concat(CASE WHEN ended_at IS NULL THEN 'counts' ELSE 'ended' END, CASE WHEN sealed IS NULL THEN ' gone' ELSE ' sealed' END), ', ' ORDER BY number)
                    FROM trips.trip_codes WHERE trip_id = trip.id),
                    (SELECT ' told' FROM trips.outbox_events WHERE ordering_key = '{id}' AND type = 'trips.trip.attention_needed.v1'))
                FROM trips.trips AS trip WHERE id = '{id}'
                """))));
            // Both are free for the next race.
            await Host.MoveAsync(id, (await TripRows.ReadAsync(Host.Host, id)).State == TripState.InProgress ? TripState.Completed : TripState.Cancelled, _account);
        }

        Assert.Equal(ends.Order(), seen.Order());
    }

    private protected async Task<Guid> InAsync(TripState state)
    {
        var id = await TripRows.SearchAsync(Host.Host, Host.Clock.GetUtcNow(), rider: await Host.AccountOfAsync(Rider));
        await Host.MoveAsync(id, state, _account);
        return id;
    }

    private protected async Task<string> TypeAsync(Guid trip, string code)
    {
        var answer = await StepAsync(Driver, trip, "start", new { code });
        return $"{AppUser.Short(answer)} {answer.Member("attemptsLeft")}".Trim();
    }

    private protected Task<string> RenewAsync(Guid trip) => Host.RefusalAsync<IStaffTrips>(trips => trips.RenewCodeAsync(Sara, trip, Cancellation));
}
