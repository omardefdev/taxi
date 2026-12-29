using Taxi.IntegrationTests.Identity;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-20-n and AC-20-q at one moment: two completions and two ratings of one trip.</summary>
public sealed class CompletionRaceTests(IdentityServer server) : CodeRaces(server)
{
    [Fact]
    public async Task Two_ratings_of_one_trip()
    {
        var ends = new HashSet<string>();
        for (var number = 0; number < Races.Count; number++)
        {
            var id = await InAsync(TripState.Completed);
            var (first, second) = await MeetAsync(number, id, () => RateAsync(id, 1), () => RateAsync(id, 5));

            Assert.Equal([Done, "409 trips.already_rated"], new[] { first, second }.Order(StringComparer.Ordinal));
            Assert.Equal([first == Done ? 1 : 5], await Host.QueryAsync<int>($"SELECT stars FROM trips.ratings WHERE trip_id = '{id}'"));
            ends.Add(first);
        }

        Assert.Equal(2, ends.Count);

        async Task<string> RateAsync(Guid id, int stars) => AppUser.Short(await StepAsync(Rider, id, "rating", new { stars }));
    }

    [Fact]
    public async Task A_completion_by_the_driver_and_one_by_staff()
    {
        var ends = new HashSet<(string, string)>();
        for (var number = 0; number < Races.Count; number++)
        {
            var id = await InAsync(TripState.AwaitingPayment);

            ends.Add(await MeetAsync(
                number, id,
                async () => AppUser.Short(await Driver.PostOnceAsync(
                    $"{Address}/{id}/cash-payment", Guid.NewGuid(), new { received = new { amount = "380", currency = "SYP" } })),
                () => Host.RefusalAsync<IStaffTrips>(trips => trips.ConfirmCashAsync(Sara, id, new(new(380, "SYP")), "هاتف معطل", Cancellation))));

            Assert.Single(await Host.EventsAsync(id, "completed"));
        }

        Assert.Equal([(Done, WrongState), (Lost, "")], ends.Order());
        // Every completion of this class has its number, and there is no gap.
        Assert.Equal(
            [true],
            await Host.QueryAsync<bool>(
                """
                SELECT count(*) = count(DISTINCT invoice_number) AND min(invoice_number) = 1 AND max(invoice_number) = count(*)
                FROM trips.trips WHERE state = 'Completed'
                """));
    }
}
