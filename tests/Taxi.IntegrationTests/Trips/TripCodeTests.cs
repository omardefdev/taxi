using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-20-d and AC-20-h: when a trip gets a code, which one, when it ends, and what the table holds (PLAN-20 section 3.1).</summary>
public sealed class TripCodeTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private TripHost _host = null!;
    private Guid _vehicle;

    public async ValueTask InitializeAsync()
    {
        // The tests of a class share the database, and a trip of one must hold no code of another.
        await server.QueryAsync<int>("DELETE FROM trips.trip_codes RETURNING 1");
        _host = await StartAsync(server);
        _vehicle = await _host.AddVehicleAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // Which code

    [Fact]
    public async Task An_acceptance_makes_one_code_with_random_digits_that_can_begin_with_a_zero()
    {
        var id = await _host.SearchAsync(await _host.RiderAsync());
        Assert.Null(await _host.FindCodeAsync(id));
        _host.Digits.Next("0007");

        await AcceptAsync(id);

        Assert.Equal("0007", await _host.CodeOfAsync(id));
        var made = _host.Clock.GetUtcNow().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        Assert.Equal([$"5 {made} - - Waiting"], await RowsAsync(id));

        // As on a server: other digits each time.
        var codes = new HashSet<string>(StringComparer.Ordinal);
        for (var count = 0; count < 20; count++)
        {
            codes.Add(await _host.CodeOfAsync(await AcceptedAsync()));
        }

        Assert.Equal(20, codes.Count);
        Assert.All(codes, code => Assert.Matches("^[0-9]{4}$", code));
    }

    [Fact]
    public async Task A_code_of_another_open_trip_and_an_earlier_one_of_the_same_trip_are_passed_over()
    {
        _host.Digits.Next("1111", "1111", "2222");
        var (first, second) = (await AcceptedAsync(), await AcceptedAsync());
        Assert.Equal(("1111", "2222", 3), (await _host.CodeOfAsync(first), await _host.CodeOfAsync(second), _host.Digits.Draws));

        // The trip goes back, and its next driver gets another code. So does the driver of another trip, as long as the first
        // one goes on.
        await GiveBackAsync(first);
        _host.Digits.Next("1111", "2222", "3333", "1111", "3333", "4444");
        await AcceptAsync(first);
        Assert.Equal(("3333", "4444"), (await _host.CodeOfAsync(first), await _host.CodeOfAsync(await AcceptedAsync())));

        // A trip that has ended keeps no code from anybody.
        await _host.MoveAsync(first, TripState.Cancelled, Guid.Empty);
        _host.Digits.Next("1111");
        Assert.Equal("1111", await _host.CodeOfAsync(await AcceptedAsync()));
    }

    /// <summary>Among a thousand codes that are kept, fifty drivers accept at one moment, and each draws taken ones first.</summary>
    [Fact]
    public async Task Fifty_acceptances_at_one_moment_get_fifty_codes_that_nobody_has()
    {
        var held = await AcceptedAsync();
        var kept = Enumerable.Range(0, 1000).Select(number => number.ToString("0000", CultureInfo.InvariantCulture)).ToList();
        await KeepAsync(held, kept);
        var trips = new List<Guid>();
        for (var count = 0; count < 50; count++)
        {
            trips.Add(await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow()));
        }

        // Fifty codes that are taken already, and then the same free one for everybody.
        _host.Digits.Next([.. kept.Take(50), .. Enumerable.Repeat("5555", 50)]);
        var outcomes = await Task.WhenAll(trips.Select(trip => _host.AcceptAsync(trip, Guid.NewGuid(), _vehicle)));

        Assert.All(outcomes, outcome => Assert.Equal(AcceptOutcome.Done, outcome));
        var codes = new List<string>();
        foreach (var trip in trips)
        {
            codes.Add(await _host.CodeOfAsync(trip));
        }

        Assert.Equal(50, codes.Distinct().Count());
        Assert.Contains("5555", codes);
        Assert.Empty(codes.Intersect([.. kept, await _host.CodeOfAsync(held)]));
    }

    /// <summary>It ends, and a trip never waits for a free code.</summary>
    [Fact]
    public async Task With_every_code_taken_a_trip_gets_one_that_it_never_had()
    {
        var other = await AcceptedAsync();
        await KeepAsync(other, Enumerable.Range(0, 10_000).Select(number => number.ToString("0000", CultureInfo.InvariantCulture)).Where(code => code != "0007"));

        // One is free, wherever the draw stands, and it keeps its zeros.
        var first = await AcceptedAsync();
        Assert.Equal("0007", await _host.CodeOfAsync(first));

        // None is free. Two trips share one now, and still no trip gets its own old one.
        await GiveBackAsync(first);
        await AcceptAsync(first);
        Assert.NotEqual("0007", await _host.CodeOfAsync(first));
    }

    // When it ends

    [Theory]
    [InlineData("start", false)]
    [InlineData("rider", true)]
    [InlineData("staff", true)]
    [InlineData("driver", false)]
    public async Task Each_step_out_of_the_two_states_ends_the_code(string way, bool endsTrip)
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var (id, driver) = (await _host.SearchAsync(person), await _host.AccountOfAsync(chauffeur));
        await AcceptAsync(id, driver);
        await _host.MoveAsync(id, TripState.Arrived, driver);
        var code = await _host.CodeOfAsync(id);
        _host.Clock.Advance(TimeSpan.FromMinutes(1));

        switch (way)
        {
            case "start":
                Assert.Equal("200", AppUser.Short(await StepAsync(chauffeur, id, "start", new { code })));
                break;
            case "rider":
                Assert.Equal("204", AppUser.Short(await StepAsync(person, id, "cancel", new { reason = "rider_changed_mind" })));
                break;
            case "driver":
                Assert.Equal("204", AppUser.Short(await StepAsync(chauffeur, id, "cancel", new { reason = "driver_emergency" })));
                break;
            default:
                await _host.MoveAsync(id, TripState.Cancelled, Guid.Empty);
                break;
        }

        Assert.Null(await _host.FindCodeAsync(id));
        // The digits stay encrypted as long as the trip goes on, so that no other trip gets them. An SMS that waited does not go out.
        Assert.Equal([$"ended {(endsTrip ? "gone" : "sealed")} Impossible"], await EndsAsync(id));
        // It opens nothing any more. Who gave the trip back does not find it.
        Assert.Equal(
            way == "driver" ? "404 common.not_found" : "409 trips.invalid_transition",
            AppUser.Short(await StepAsync(chauffeur, id, "start", new { code })));

        if (way == "start")
        {
            await _host.MoveAsync(id, TripState.Completed, driver);
            Assert.Equal(["ended gone Impossible"], await EndsAsync(id));
        }
    }

    [Fact]
    public async Task A_trip_that_came_back_loses_the_digits_of_all_its_codes_when_it_ends()
    {
        var id = await AcceptedAsync();
        for (var count = 0; count < 2; count++)
        {
            await GiveBackAsync(id);
            _host.Clock.Advance(TimeSpan.FromMinutes(1));
            await AcceptAsync(id);
        }

        Assert.Equal(["ended sealed Impossible", "ended sealed Impossible", "counts sealed Waiting"], await EndsAsync(id));
        await _host.MoveAsync(id, TripState.Cancelled, Guid.Empty);
        Assert.Equal(["ended gone Impossible", "ended gone Impossible", "ended gone Impossible"], await EndsAsync(id));
        // What stays: when each was made, and how many attempts were left.
        Assert.Equal(3, (await RowsAsync(id)).Count(row => row.StartsWith("5 ", StringComparison.Ordinal)));
    }

    // What the table holds

    [Fact]
    public async Task No_table_shows_a_code_and_a_copy_of_the_database_opens_none()
    {
        await _host.SetAsync("cfg.trip.code_length", "6");
        _host.Digits.Next("730582");
        var id = await AcceptedAsync();

        var tables = await _host.QueryAsync<string>("SELECT format('%I.%I', schemaname, tablename) FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema')");
        Assert.Contains("trips.trip_codes", tables);
        foreach (var table in tables)
        {
            Assert.DoesNotContain(await _host.QueryAsync<string>($"SELECT row::text FROM {table} AS row"), row => ChosenDigits.Says(row, "730582"));
        }

        Assert.Equal([134], await _host.QueryAsync<int>($"SELECT length(sealed) FROM trips.trip_codes WHERE trip_id = '{id}'"));

        // Whoever has the tables and not the key of the server opens nothing.
        await using (var thief = server.Start(builder => builder.UseSetting("Identity:PanelKeys:Current", TaxiHost.NewKey())))
        {
            Assert.Equal((true, null), await OpenInAsync(thief, id));
        }

        // Another server with the key opens it.
        await using var other = server.Start();
        Assert.Equal((true, "730582"), await OpenInAsync(other, id));
    }

    [Fact]
    public async Task A_code_that_somebody_copies_to_another_trip_does_not_open_there()
    {
        var (first, second) = (await AcceptedAsync(), await AcceptedAsync());

        await _host.QueryAsync<int>(
            $"UPDATE trips.trip_codes SET sealed = (SELECT sealed FROM trips.trip_codes WHERE trip_id = '{first}') WHERE trip_id = '{second}' RETURNING 1");

        Assert.NotNull(await _host.FindCodeAsync(first));
        Assert.Null(await _host.FindCodeAsync(second));
    }

    /// <summary>Its trip counts as one with a locked code: the rider reads none, and the driver has no attempt.</summary>
    [Theory]
    [InlineData("DELETE FROM trips.trip_codes WHERE trip_id = '{0}' RETURNING 1")]
    [InlineData("UPDATE trips.trip_codes SET sealed = 'Q2ZESjg' WHERE trip_id = '{0}' RETURNING 1")]
    // The version before PLAN-20 ends no code, so one can be older than its driver.
    [InlineData("UPDATE trips.trip_codes SET made_at = made_at - interval '1 minute' WHERE trip_id = '{0}' RETURNING 1")]
    public async Task A_trip_whose_code_cannot_be_read_shows_none(string fault)
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, TripState.Arrived, await _host.AccountOfAsync(chauffeur));
        await _host.QueryAsync<int>(string.Format(CultureInfo.InvariantCulture, fault, id));

        var (rider, driver) = (await person.AskAsync($"{Address}/{id}"), await chauffeur.AskAsync($"{Address}/{id}"));

        Assert.Equal(("200", ""), (AppUser.Short(rider), rider.Member("code")));
        Assert.Equal("""{"length":4,"attemptsLeft":0}""", driver.Member("codeEntry"));
        // An acceptance of another trip does not mind it.
        await AcceptedAsync();
    }

    private async Task<Guid> AcceptedAsync()
    {
        var id = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow());
        await AcceptAsync(id);
        return id;
    }

    private async Task AcceptAsync(Guid trip, Guid? driver = null) =>
        Assert.Equal(AcceptOutcome.Done, await _host.AcceptAsync(trip, driver ?? Guid.NewGuid(), _vehicle));

    private async Task GiveBackAsync(Guid trip) => await _host.GiveBackAsync(trip, (await TripRows.ReadAsync(_host.Host, trip)).DriverId!.Value);

    /// <summary>Codes that an open trip had before, so that no other trip gets them.</summary>
    private async Task KeepAsync(Guid trip, IEnumerable<string> codes)
    {
        var seal = _host.Host.Services.GetRequiredService<ICodeSeal>();
        var rows = codes.Select(code => $"(gen_random_uuid(), '{trip}', '{seal.Seal(trip, code)}', 5, now(), now(), 'Taken')");
        await _host.QueryAsync<int>(
            $"INSERT INTO trips.trip_codes (id, trip_id, sealed, attempts_left, made_at, ended_at, sms) VALUES {string.Join(", ", rows)} RETURNING 1");
    }

    /// <summary>Whether a server finds the code of a trip, and what it reads.</summary>
    private static async Task<(bool IsThere, string? Digits)> OpenInAsync(TaxiHost host, Guid trip)
    {
        var held = await TripRows.ReadAsync(host, trip);
        await using var scope = host.Services.CreateAsyncScope();
        var code = await scope.ServiceProvider.GetRequiredService<ITripCodes>().FindAsync(held, TestContext.Current.CancellationToken);
        return (code is not null, code?.Digits);
    }

    /// <summary>Each code of a trip: its attempts, its moment, who issued it, its end, and its SMS.</summary>
    private Task<List<string>> RowsAsync(Guid trip) => _host.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ', attempts_left, to_char(made_at AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI:SS'), coalesce(issued_by::text, '-'), coalesce(ended_at::text, '-'), sms)
        FROM trips.trip_codes WHERE trip_id = '{trip}' ORDER BY number
        """);

    private Task<List<string>> EndsAsync(Guid trip) => _host.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ', CASE WHEN ended_at IS NULL THEN 'counts' ELSE 'ended' END, CASE WHEN sealed IS NULL THEN 'gone' ELSE 'sealed' END, sms)
        FROM trips.trip_codes WHERE trip_id = '{trip}' ORDER BY number
        """);
}
