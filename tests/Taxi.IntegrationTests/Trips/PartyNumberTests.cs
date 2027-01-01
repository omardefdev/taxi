using System.Net;
using System.Text.Json;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Messaging;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-25-c: each party of a trip reads the phone number of the other one while a driver holds the trip, and in no other
/// state and in no other answer (PLAN-25 section 3.1, RL-3, RL-4, F-07/BR-6, F-07/BR-7).
/// </summary>
public sealed class PartyNumberTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private NoticeHost _notices = null!;

    /// <summary>Each state in which a party reads a trip, and whether a driver holds it there.</summary>
    public static TheoryData<TripState, bool> States { get; } = new()
    {
        { TripState.Searching, false },
        { TripState.NoDriverFound, false },
        { TripState.Accepted, true },
        { TripState.Arrived, true },
        { TripState.InProgress, true },
        { TripState.AwaitingPayment, true },
        { TripState.Completed, false },
        { TripState.Cancelled, false },
    };

    private TripHost Host => _notices.Trips;

    public async ValueTask InitializeAsync() => _notices = await NoticeHost.StartAsync(fixture);

    public ValueTask DisposeAsync() => _notices.DisposeAsync();

    [Theory]
    [MemberData(nameof(States))]
    public async Task The_number_of_each_party_is_there_in_the_states_in_which_a_driver_holds_the_trip(TripState state, bool isThere)
    {
        var (person, chauffeur) = (await Host.RiderAsync(), await Host.DriverAsync());
        var id = await Host.SearchAsync(person);
        if (state == TripState.Cancelled)
        {
            // A driver held it, so a number was there before.
            await Host.MoveAsync(id, TripState.Accepted, await Host.AccountOfAsync(chauffeur));
        }

        await Host.MoveAsync(id, state, await Host.AccountOfAsync(chauffeur));

        foreach (var (reader, other, party) in new[] { (person, chauffeur, "driver"), (chauffeur, person, "rider") })
        {
            foreach (var path in (string[])[$"{Address}/{id}", $"{Address}/current"])
            {
                var text = (await reader.AskAsync(path)).Text;
                Assert.Equal((isThere ? 1 : 0, 0), (Count(text, other), Count(text, reader)));
            }

            var answer = await reader.AskAsync($"{Address}/{id}");
            if (state is not (TripState.Searching or TripState.NoDriverFound) || reader == person)
            {
                Assert.Equal(isThere ? other.Phone : null, NumberIn(answer, party));
            }
        }
    }

    /// <summary>A new state has to say whether it has a number. Nobody reads a trip in <see cref="TripState.Requested"/>.</summary>
    [Fact]
    public void Every_state_has_its_row() =>
        Assert.Equal(Enum.GetValues<TripState>().Except([TripState.Requested]).Order(), States.Select(row => row.Data.Item1).Order());

    [Fact]
    public async Task Every_step_answers_with_the_number_as_its_state_has_it_and_a_kept_answer_never_gets_one()
    {
        var (person, chauffeur) = (await Host.RiderAsync(), await Host.DriverAsync());
        var (estimate, key) = (await Host.EstimateAsync(person), Guid.NewGuid());
        var requested = await RequestAsync(person, estimate, key);
        Assert.Equal(HttpStatusCode.Created, requested.Status);
        var id = requested.Json.GetProperty("id").GetGuid();
        await Host.AcceptAsync(id, await Host.AccountOfAsync(chauffeur), await Host.AddVehicleAsync());
        Assert.Equal(chauffeur.Phone, NumberIn(await person.AskAsync($"{Address}/{id}"), "driver"));
        // The request is kept as it was answered, and it was answered in the search.
        Assert.Equal(requested.Text, (await RequestAsync(person, estimate, key)).Text);

        await Host.SendPlaceAsync(chauffeur, FromPickup(10));
        await HasNumberAsync(StepAsync(chauffeur, id, "arrive"));
        await Host.AdvanceAsync(TimeSpan.FromMinutes(10), chauffeur, person);
        await HasNumberAsync(StepAsync(chauffeur, id, "no-show"));
        await HasNumberAsync(StepAsync(chauffeur, id, "start", new { code = await Host.CodeOfAsync(id) }));
        var ended = await HasNumberAsync(StepAsync(chauffeur, id, "end"));
        var fare = ended.Json.GetProperty("finalFare").GetProperty("total").GetProperty("amount").GetString();
        var payment = Guid.NewGuid();
        var paid = await PayAsync();
        Assert.Equal(paid.Text, (await PayAsync()).Text);
        var rated = await StepAsync(person, id, "rating", new { stars = 5 });
        Assert.Equal(HttpStatusCode.OK, rated.Status);

        Assert.All(
            (Answer[])[requested, paid, rated], answer => Assert.Equal((0, 0), (Count(answer.Text, person), Count(answer.Text, chauffeur))));
        Assert.Null(NumberIn(paid, "rider"));
        Assert.Null(NumberIn(rated, "driver"));

        Task<Answer> PayAsync() => chauffeur.PostOnceAsync(
            $"{Address}/{id}/cash-payment", payment, new { received = new { amount = fare, currency = "SYP" } });

        async Task<Answer> HasNumberAsync(Task<Answer> step)
        {
            var answer = await step;
            Assert.True(answer.Status == HttpStatusCode.OK, answer.Text);
            Assert.Equal(person.Phone, NumberIn(answer, "rider"));
            return answer;
        }
    }

    [Fact]
    public async Task A_trip_that_was_given_back_has_no_number_until_its_next_driver_and_then_his()
    {
        var person = await Host.RiderAsync();
        var (first, second) = (await Host.DriverAsync(), await Host.DriverAsync());
        var vehicle = await Host.AddVehicleAsync();
        var id = await Host.SearchAsync(person);
        await Host.AcceptAsync(id, await Host.AccountOfAsync(first), vehicle);
        Assert.Equal(first.Phone, NumberIn(await person.AskAsync($"{Address}/{id}"), "driver"));

        await Host.GiveBackAsync(id, await Host.AccountOfAsync(first));
        var searching = await person.AskAsync($"{Address}/{id}");
        Assert.Equal((JsonValueKind.Null, 0), (searching.Json.GetProperty("driver").ValueKind, Count(searching.Text, first)));
        Assert.Equal("404 common.not_found", await first.TryAsync($"{Address}/{id}"));

        await Host.AcceptAsync(id, await Host.AccountOfAsync(second), vehicle);
        var again = await person.AskAsync($"{Address}/{id}");
        Assert.Equal((second.Phone, 0), (NumberIn(again, "driver"), Count(again.Text, first)));
        Assert.Equal(person.Phone, NumberIn(await second.AskAsync($"{Address}/{id}"), "rider"));
        Assert.Equal("404 common.not_found", await first.TryAsync($"{Address}/{id}"));
    }

    /// <summary>F-07/AC-8 and RL-8: the offer, the notifications, the past trips and the invoice.</summary>
    [Fact]
    public async Task No_other_answer_has_a_number()
    {
        var person = await _notices.RiderAsync();
        var driver = await _notices.DriverAsync();
        var texts = new List<string>();
        var id = await _notices.Search.SearchAsync(await _notices.AccountOfAsync(person));
        await _notices.Search.RoundAsync();
        await _notices.DeliverAsync();
        var offer = await driver.User.AskAsync("/driver/offers/current");
        Assert.Equal(JsonValueKind.Object, offer.Json.GetProperty("offer").ValueKind);
        texts.Add(offer.Text);
        _notices.PassSecond();
        var accepted = await driver.User.PostOnceAsync(
            $"/driver/offers/{offer.Json.GetProperty("offer").GetProperty("id").GetGuid()}/accept", Guid.NewGuid(), new { });
        Assert.Equal(HttpStatusCode.OK, accepted.Status);
        texts.Add(accepted.Text);
        await _notices.DeliverAsync();
        foreach (var state in (TripState[])[TripState.Arrived, TripState.InProgress, TripState.AwaitingPayment, TripState.Completed])
        {
            Assert.Equal(1, Count((await person.AskAsync($"{Address}/{id}")).Text, driver.User));
            await ReadAsync();
            _notices.PassSecond();
            await Host.MoveAsync(id, state, driver.Account);
            await _notices.DeliverAsync();
        }

        await ReadAsync();
        foreach (var reader in (AppUser[])[person, driver.User])
        {
            texts.Add((await reader.AskAsync($"{Address}/{id}/invoice")).Text);
            Assert.Contains("\"total\"", texts[^1], StringComparison.Ordinal);
        }

        Assert.Contains(texts, text => text.Contains(id.ToString(), StringComparison.Ordinal));
        Assert.All(texts, text => Assert.Equal((0, 0), (Count(text, person), Count(text, driver.User))));

        async Task ReadAsync()
        {
            foreach (var reader in (AppUser[])[person, driver.User])
            {
                foreach (var path in (string[])[Address, NoticeHost.PathOf(reader), $"{Address}/{id}/invoice"])
                {
                    texts.Add((await reader.AskAsync(path)).Text);
                }
            }
        }
    }

    /// <summary>A driver and a rider whom the module Identity does not know: the answer comes, without a number.</summary>
    [Fact]
    public async Task An_account_without_a_number_that_can_be_read_has_none_and_the_answer_is_no_failure()
    {
        var (person, chauffeur) = (await Host.RiderAsync(), await Host.DriverAsync());
        var vehicle = await Host.AddVehicleAsync();
        var id = await Host.SearchAsync(person);
        Assert.Equal(AcceptOutcome.Done, await Host.AcceptAsync(id, Guid.NewGuid(), vehicle));
        var read = await person.AskAsync($"{Address}/{id}");
        Assert.Equal((HttpStatusCode.OK, null), (read.Status, NumberIn(read, "driver")));
        await Host.MoveAsync(id, TripState.Cancelled, Guid.Empty);

        id = await Host.SearchAsync(person);
        await Host.AcceptAsync(id, await Host.AccountOfAsync(chauffeur), vehicle);
        await Host.QueryAsync<int>($"UPDATE trips.trips SET rider_id = '{Guid.NewGuid()}' WHERE id = '{id}' RETURNING 1");
        var held = await chauffeur.AskAsync($"{Address}/{id}");
        Assert.Equal((HttpStatusCode.OK, null), (held.Status, NumberIn(held, "rider")));
    }

    private static string? NumberIn(Answer trip, string party) => trip.Json.GetProperty(party) is { ValueKind: JsonValueKind.Object } other
        ? other.GetProperty("phone").GetString()
        : null;

    /// <summary>How often a text has the number of somebody, in the international form or in the one of the country.</summary>
    private static int Count(string text, AppUser user) => text.Split(user.Phone[4..]).Length - 1;
}
