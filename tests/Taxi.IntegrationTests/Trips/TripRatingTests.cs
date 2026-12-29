using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-20-q and AC-20-r: a rider rates a trip, and the next rider reads the average (F-11, PLAN-20 sections 3.10 and 3.11).</summary>
public sealed class TripRatingTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string Closed = "409 trips.rating_closed";
    private const string Rated = "409 trips.already_rated";
    private const string WrongState = "409 trips.invalid_transition";
    private const string NotFound = "404 common.not_found";
    private const string Refused = "400 common.validation_failed";

    private TripHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>F-11/AC-1.</summary>
    [Fact]
    public async Task A_rating_stands_with_its_trip_and_its_rider_reads_it()
    {
        var (person, id, driver) = await CompletedAsync();
        var before = await person.AskAsync($"{Address}/{id}");
        Assert.Equal((await TripRows.ReadAsync(_host.Host, id)).RatingEndsAt, before.Json.GetProperty("ratingOpenUntil").GetDateTimeOffset());

        var answer = await RateAsync(person, id, new
        {
            stars = 4,
            criteria = new object[] { new { criterion = "Punctuality", isGood = false }, new { criterion = "CleanVehicle", isGood = true } },
            comment = "  سيارة\nنظيفة <b>جداً</b> ",
        });

        Assert.Equal("200", AppUser.Short(answer));
        Assert.Equal(
            """{"stars":4,"criteria":[{"criterion":"CleanVehicle","isGood":true},{"criterion":"Punctuality","isGood":false}],"comment":"سيارة نظيفة <b>جداً</b>"}""",
            Regex.Unescape(answer.Member("rating")!));
        Assert.Equal("", answer.Member("ratingOpenUntil"));
        Assert.Equal(answer.Text, (await person.AskAsync($"{Address}/{id}")).Text);
        Assert.Equal(
            [$"Rider {await _host.AccountOfAsync(person)} {driver} 4"],
            await _host.QueryAsync<string>($"SELECT concat_ws(' ', rater_kind, rater_id, driver_id, stars) FROM trips.ratings WHERE trip_id = '{id}'"));

        // The four criteria can all be left out, and so can the comment.
        var (other, next, _) = await CompletedAsync();
        Assert.Equal("""{"stars":1,"criteria":[],"comment":null}""", (await RateAsync(other, next, new { stars = 1, criteria = Array.Empty<object>(), comment = "   " })).Member("rating"));
    }

    [Fact]
    public async Task What_can_be_no_rating_is_refused_at_its_field()
    {
        var (person, id, _) = await CompletedAsync();
        object good = new { criterion = "SafeDriving", isGood = true };
        foreach (var (body, expected) in ((object, string)[])
            [
                (new { stars = 0 }, "stars: out_of_range"),
                (new { stars = 6 }, "stars: out_of_range"),
                (new { stars = 5, comment = new string('ن', 501) }, "comment: out_of_range"),
                (new { stars = 5, criteria = new[] { good, good } }, "criteria: malformed"),
                (new { stars = 0, comment = new string('ن', 501) }, "comment: out_of_range, stars: out_of_range"),
            ])
        {
            var answer = await RateAsync(person, id, body);
            Assert.Equal((Refused, expected), (AppUser.Short(answer), string.Join(", ", answer.FieldErrors().Order(StringComparer.Ordinal))));
        }

        // Neither can a body that is none: no stars, or a criterion that nobody knows.
        Assert.Equal(Refused, AppUser.Short(await RateAsync(person, id, new { })));
        Assert.Equal(Refused, AppUser.Short(await RateAsync(person, id, new { stars = 5, criteria = new[] { new { criterion = "Music", isGood = true } } })));
        Assert.Equal("200", AppUser.Short(await RateAsync(person, id, new { stars = 5, comment = new string('ن', 500) })));
    }

    /// <summary>F-11/AC-4 to F-11/AC-6, in the order of PLAN-20 section 3.10.</summary>
    [Fact]
    public async Task The_first_check_that_fails_answers()
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var driver = await _host.AccountOfAsync(chauffeur);
        var id = await _host.SearchAsync(person);
        var (right, wrong) = (new { stars = 5 }, new { stars = 9 });

        // The path does not exist for a driver, whatever he sends and whoever he is.
        Assert.Equal(NotFound, AppUser.Short(await RateAsync(chauffeur, id, wrong)));
        Assert.Equal(Refused, AppUser.Short(await RateAsync(await _host.RiderAsync(), id, wrong)));
        Assert.Equal(NotFound, AppUser.Short(await RateAsync(await _host.RiderAsync(), id, right)));
        Assert.Equal(NotFound, AppUser.Short(await RateAsync(person, Guid.NewGuid(), right)));
        foreach (var state in (TripState[])[TripState.Searching, TripState.Accepted, TripState.Arrived, TripState.InProgress, TripState.AwaitingPayment])
        {
            await _host.MoveAsync(id, state, driver);
            Assert.Equal((state, Refused), (state, AppUser.Short(await RateAsync(person, id, wrong))));
            Assert.Equal((state, WrongState), (state, AppUser.Short(await RateAsync(person, id, right))));
        }

        foreach (var state in (TripState[])[TripState.Cancelled, TripState.NoDriverFound])
        {
            var ended = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow(), rider: await _host.AccountOfAsync(person));
            await _host.MoveAsync(ended, state, driver);
            Assert.Equal((state, WrongState), (state, AppUser.Short(await RateAsync(person, ended, right))));
        }

        await _host.MoveAsync(id, TripState.Completed, driver);
        Assert.Equal("200", AppUser.Short(await RateAsync(person, id, right)));
        // The first one stays, also when the window has ended.
        Assert.Equal(Rated, AppUser.Short(await RateAsync(person, id, new { stars = 1 })));
        await _host.AdvanceAsync(TimeSpan.FromHours(100), person);
        Assert.Equal(Rated, AppUser.Short(await RateAsync(person, id, new { stars = 1 })));
        Assert.Equal([5], await _host.QueryAsync<int>($"SELECT stars FROM trips.ratings WHERE trip_id = '{id}'"));
    }

    /// <summary>F-11/AC-3, at its edge.</summary>
    [Fact]
    public async Task The_window_is_open_until_its_last_moment()
    {
        var ((person, first, _), (other, second, _)) = (await CompletedAsync(), await CompletedAsync());
        // A change of staff counts for the next request.
        await _host.SetAsync("cfg.trip.rating_window_h", "1");
        var ends = (await TripRows.ReadAsync(_host.Host, first)).RatingEndsAt!.Value;
        await _host.AdvanceAsync(ends - _host.Clock.GetUtcNow(), person, other);

        Assert.Equal("200", AppUser.Short(await RateAsync(person, first, new { stars = 5 })));
        _host.Clock.Advance(TimeSpan.FromMicroseconds(2));
        Assert.Equal(Closed, AppUser.Short(await RateAsync(other, second, new { stars = 5 })));
        Assert.Equal("", (await other.AskAsync($"{Address}/{second}")).Member("ratingOpenUntil"));

        // The trip of a request after the change has one hour.
        var (last, third, _) = await CompletedAsync();
        await _host.AdvanceAsync(TimeSpan.FromMinutes(61), last);
        Assert.Equal(Closed, AppUser.Short(await RateAsync(last, third, new { stars = 5 })));
    }

    /// <summary>F-11/AC-2, F-11/BR-7 and F-11/BR-8.</summary>
    [Fact]
    public async Task The_next_rider_reads_the_average_from_the_fifth_rating_on_and_the_driver_never()
    {
        var chauffeur = await _host.DriverAsync();
        var driver = await _host.AccountOfAsync(chauffeur);
        var texts = new List<string>();
        for (var number = 1; number <= 5; number++)
        {
            Assert.Equal((number, ""), (number, await NextReadsAsync()));
            var (rider, id, _) = await CompletedAsync(driver);
            Assert.Equal("200", AppUser.Short(await RateAsync(rider, id, new { stars = number < 5 ? 5 : 3, comment = "تعليق زقزوق" })));
            // A completed trip says nothing of what others think, also after the fifth rating.
            Assert.Equal("", (await rider.AskAsync($"{Address}/{id}")).Json.GetProperty("driver").GetProperty("averageRating").ToString());
            texts.Add((await chauffeur.AskAsync($"{Address}/{id}")).Text);
        }

        Assert.Equal("4.6", await NextReadsAsync());
        // What a driver thinks of a rider, from F-28 on, says nothing of the driver.
        await _host.QueryAsync<int>(
            $"""
            INSERT INTO trips.ratings (id, trip_id, rater_kind, rater_id, driver_id, stars, created_at)
            SELECT gen_random_uuid(), (SELECT trip_id FROM trips.ratings WHERE driver_id = '{driver}' LIMIT 1), 'Driver', gen_random_uuid(), '{driver}', 1, now() RETURNING 1
            """);
        Assert.Equal("4.6", await NextReadsAsync());

        texts.Add((await chauffeur.AskAsync(Address)).Text);
        texts.Add((await chauffeur.AskAsync("/driver/notifications")).Text);
        texts.Add((await chauffeur.AskAsync("/driver/profile")).Text);
        Assert.All((string[])["stars", "زقزوق", "averageRating", "4.6"], part => Assert.DoesNotContain(texts, text => Regex.Unescape(text).Contains(part, StringComparison.Ordinal)));
        Assert.All(texts.Take(5), text => Assert.Contains("\"rating\":null", text, StringComparison.Ordinal));
        Assert.Equal([0L], await _host.QueryAsync<long>("SELECT count(*) FROM trips.outbox_events WHERE body::text LIKE '%زقزوق%' OR type LIKE '%rat%'"));

        // Another rider with an open trip of this driver.
        async Task<string> NextReadsAsync()
        {
            var next = await _host.RiderAsync();
            var id = await _host.SearchAsync(next);
            await _host.MoveAsync(id, TripState.Accepted, driver);
            var answer = await next.AskAsync($"{Address}/{id}");
            await _host.MoveAsync(id, TripState.Cancelled, Guid.Empty);
            return answer.Json.GetProperty("driver").GetProperty("averageRating").ToString();
        }
    }

    private static Task<Answer> RateAsync(AppUser rider, Guid trip, object body) => StepAsync(rider, trip, "rating", body);

    private async Task<(AppUser Rider, Guid Trip, Guid Driver)> CompletedAsync(Guid? driver = null)
    {
        var (person, chauffeur) = (await _host.RiderAsync(), driver ?? Guid.NewGuid());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, TripState.Completed, chauffeur);
        return (person, id, chauffeur);
    }
}
