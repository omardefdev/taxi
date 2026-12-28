using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Infrastructure;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-17-r: the round that notes a driver who is silent in a trip (F-07 section 4, PLAN-17 section 3.13).</summary>
public sealed class LostSignalTests(IdentityServer server, PostgresServer postgres) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await TripHost.StartAsync(server);

    public async ValueTask DisposeAsync()
    {
        // The tests of this class share the database, and no round of one finds the trips of another.
        await _host.QueryAsync<int>("UPDATE trips.trips SET state = 'Completed' WHERE state IN ('Accepted', 'Arrived', 'InProgress') RETURNING 1");
        await _host.DisposeAsync();
    }

    [Theory]
    [InlineData(nameof(TripState.Accepted))]
    [InlineData(nameof(TripState.Arrived))]
    [InlineData(nameof(TripState.InProgress))]
    public async Task A_silence_is_told_once_in_each_of_the_three_states(string name)
    {
        var state = Enum.Parse<TripState>(name);
        var (trip, driver, account) = await TripAsync(state);
        // The trip keeps the minutes of its request.
        await _host.SetAsync("cfg.trip.attention_no_signal_min", "1");
        await _host.SendPlaceAsync(driver, TripHost.FromPickup(0));

        _host.Clock.Advance(TimeSpan.FromMinutes(4));
        Assert.Equal((0, 0), (await RunAsync(), await CountAsync(trip)));
        _host.Clock.Advance(TimeSpan.FromMinutes(2));
        var version = (await TripRows.ReadAsync(_host.Host, trip)).RowVersion;
        Assert.Equal((1, 1), (await RunAsync(), await CountAsync(trip)));
        var noted = await TripRows.ReadAsync(_host.Host, trip);
        Assert.Equal((state, _host.Clock.GetUtcNow(), version + 1), (noted.State, noted.SignalLostAt, noted.RowVersion));
        Assert.Equal(
            ["reason SignalLost", $"tripId {trip}"],
            Assert.Single(await _host.EventsAsync(trip, "attention_needed")).EnumerateObject()
                .Select(part => $"{part.Name} {part.Value.GetString()}").Order(StringComparer.Ordinal));
        for (var round = 0; round < 10; round++)
        {
            _host.Clock.Advance(TimeSpan.FromMinutes(1));
            Assert.Equal(0, await RunAsync());
        }

        // A place that does not count ends no silence, and one that counts does.
        await _host.AdvanceAsync(TimeSpan.Zero, driver);
        await _host.SendPlaceAsync(driver, TripHost.FromPickup(0), isMock: true);
        Assert.Equal((0, 1), (await RunAsync(), await CountAsync(trip)));
        _host.Clock.Advance(TimeSpan.FromSeconds(1));
        await _host.SendPlaceAsync(driver, TripHost.FromPickup(0));
        Assert.Equal((0, 1), (await RunAsync(), await CountAsync(trip)));
        Assert.Null((await TripRows.ReadAsync(_host.Host, trip)).SignalLostAt);
        _host.Clock.Advance(TimeSpan.FromMinutes(6));
        Assert.Equal((1, 2), (await RunAsync(), await CountAsync(trip)));

        // The note is in the way of no step.
        await _host.MoveAsync(trip, TripState.AwaitingPayment, account);
        await _host.SetAsync("cfg.trip.attention_no_signal_min", "5");
    }

    [Fact]
    public async Task The_time_counts_from_the_acceptance_when_that_is_later()
    {
        var (driver, person) = (await _host.DriverAsync(), await _host.RiderAsync());
        await _host.SendPlaceAsync(driver, TripHost.FromPickup(0));
        await _host.AdvanceAsync(TimeSpan.FromMinutes(8), driver, person);
        var trip = await _host.SearchAsync(person);
        await _host.AcceptAsync(trip, await _host.AccountOfAsync(driver), await _host.AddVehicleAsync());

        // He took it two minutes ago, and his last place is ten minutes old.
        _host.Clock.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal((0, 0), (await RunAsync(), await CountAsync(trip)));
        _host.Clock.Advance(TimeSpan.FromMinutes(3) + TimeSpan.FromSeconds(1));
        Assert.Equal((1, 1), (await RunAsync(), await CountAsync(trip)));
    }

    [Fact]
    public async Task A_trip_that_waits_for_its_payment_or_has_no_driver_is_not_looked_at()
    {
        var (paying, _, _) = await TripAsync(TripState.AwaitingPayment);
        var (searching, _, giver) = await TripAsync(TripState.Accepted);
        await _host.GiveBackAsync(searching, giver);
        _host.Clock.Advance(TimeSpan.FromMinutes(30));

        Assert.Equal((0, 0, 0), (await RunAsync(), await CountAsync(paying), await CountAsync(searching)));
    }

    [Fact]
    public async Task Another_driver_begins_without_the_note_of_the_first()
    {
        var (trip, _, first) = await TripAsync(TripState.Accepted);
        _host.Clock.Advance(TimeSpan.FromMinutes(6));
        Assert.Equal(1, await RunAsync());
        await _host.GiveBackAsync(trip, first);
        Assert.Null((await TripRows.ReadAsync(_host.Host, trip)).SignalLostAt);

        await _host.AcceptAsync(trip, await _host.AccountOfAsync(await _host.DriverAsync()), await _host.AddVehicleAsync());
        Assert.Equal((0, 1), (await RunAsync(), await CountAsync(trip)));
        _host.Clock.Advance(TimeSpan.FromMinutes(6));
        Assert.Equal((1, 2), (await RunAsync(), await CountAsync(trip)));
    }

    [Fact]
    public async Task Rounds_at_the_same_moment_tell_it_once()
    {
        var trips = new List<Guid>();
        for (var number = 0; number < 3; number++)
        {
            trips.Add((await TripAsync(TripState.Accepted)).Trip);
        }

        _host.Clock.Advance(TimeSpan.FromMinutes(6));

        Assert.Equal(3, (await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => RunAsync()))).Sum());

        foreach (var trip in trips)
        {
            Assert.Equal(1, await CountAsync(trip));
        }
    }

    [Fact]
    public async Task A_server_looks_for_them_by_itself()
    {
        var (trip, _, _) = await TripAsync(TripState.Accepted);
        _host.Clock.Advance(TimeSpan.FromMinutes(6));

        await using var other = server.Start(builder => builder.ConfigureServices(services =>
            services.Configure<LostSignalOptions>(lost => lost.Interval = TimeSpan.FromMilliseconds(20))));
        Assert.NotNull(other.Services);
        await EventHost.WaitUntilAsync(async () => await CountAsync(trip) == 1);

        // The servers of the tests do not look by themselves, and the real ones do twice a minute.
        Assert.Equal(TimeSpan.FromSeconds(30), new LostSignalOptions().Interval);
    }

    [Fact]
    public async Task A_trip_from_before_gets_the_default_minutes()
    {
        var connection = await postgres.CreateDatabaseAsync();
        await using var host = new TaxiHost(connection);
        await host.MigrateAsync();
        var trip = await TripRows.SearchAsync(host, DateTimeOffset.UtcNow);
        await MigrateAsync("TripsAndTheirEventsStay");
        await MigrateAsync(null);

        Assert.Equal((5, null), ((await TripRows.ReadAsync(host, trip)).SignalAttentionMinutes, (await TripRows.ReadAsync(host, trip)).SignalLostAt));
        // A new trip says its minutes itself, so the column has no default that could hide a mistake.
        Assert.Equal([0L], await TestDatabase.QueryAsync<long>(
            connection, "SELECT count(*) FROM information_schema.columns WHERE column_name = 'signal_attention_minutes' AND column_default IS NOT NULL"));

        async Task MigrateAsync(string? target)
        {
            await using var scope = host.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<TripsDbContext>().GetService<IMigrator>().MigrateAsync(target, Cancellation);
        }
    }

    /// <summary>A trip that a driver holds, or held until its end.</summary>
    private async Task<(Guid Trip, AppUser Driver, Guid Account)> TripAsync(TripState state)
    {
        var driver = await _host.DriverAsync();
        var account = await _host.AccountOfAsync(driver);
        var trip = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow());
        await _host.MoveAsync(trip, state, account);
        return (trip, driver, account);
    }

    private async Task<int> RunAsync()
    {
        await using var scope = _host.Host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<LostSignals>().RunAsync(Cancellation);
    }

    /// <summary>How often staff were told of this trip.</summary>
    private async Task<int> CountAsync(Guid trip) => (await _host.EventsAsync(trip, "attention_needed")).Count;
}
