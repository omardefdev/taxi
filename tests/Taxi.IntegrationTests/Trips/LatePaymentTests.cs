using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Infrastructure;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-16-p: the round that notes a payment that nobody confirms (F-09/AC-5 at the event, PLAN-16 section 3.14).</summary>
public sealed class LatePaymentTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await TripHost.StartAsync(server);

    public async ValueTask DisposeAsync()
    {
        // The tests of this class share the database, and no trip of one is late for the next.
        await _host.QueryAsync<int>("UPDATE trips.trips SET payment_attention_at = now() WHERE state = 'AwaitingPayment' RETURNING 1");
        await _host.DisposeAsync();
    }

    [Fact]
    public async Task A_payment_is_late_after_the_minutes_of_the_trip_and_is_told_once()
    {
        var (id, driver) = await EndedAsync();
        // The trip keeps the minutes of its request.
        await _host.SetAsync("cfg.trip.attention_payment_min", "1");
        _host.Clock.Advance(TimeSpan.FromMinutes(14));
        Assert.Equal((0, 0), (await RunAsync(), await CountAsync(id)));

        // F-09/AC-5 at the event.
        _host.Clock.Advance(TimeSpan.FromMinutes(2));
        var noted = _host.Clock.GetUtcNow();
        Assert.Equal((1, 1), (await RunAsync(), await CountAsync(id)));

        var told = Assert.Single(await _host.EventsAsync(id, "attention_needed"));
        Assert.Equal("PaymentNotConfirmed", told.GetProperty("reason").GetString());
        var trip = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal((TripState.AwaitingPayment, noted, 7), (trip.State, trip.PaymentAttentionAt, trip.RowVersion));
        // No later round, and no round after a restart, tells it again.
        _host.Clock.Advance(TimeSpan.FromMinutes(30));
        Assert.Equal(0, await RunAsync());
        await using var other = server.Start();
        Assert.Equal((0, 1), (await RunAsync(other), await CountAsync(id)));
        // The driver confirms it all the same.
        await _host.MoveAsync(id, TripState.Completed, driver);
    }

    [Fact]
    public async Task A_new_server_finds_what_the_old_one_left()
    {
        var (id, _) = await EndedAsync();
        _host.Clock.Advance(TimeSpan.FromMinutes(16));

        await using var other = server.Start();

        Assert.Equal((1, 1), (await RunAsync(other), await CountAsync(id)));
    }

    [Fact]
    public async Task A_trip_that_was_completed_in_time_is_not_late()
    {
        var (id, driver) = await EndedAsync();
        _host.Clock.Advance(TimeSpan.FromMinutes(14));
        await _host.MoveAsync(id, TripState.Completed, driver);
        _host.Clock.Advance(TimeSpan.FromMinutes(60));

        Assert.Equal((0, 0), (await RunAsync(), await CountAsync(id)));
    }

    [Fact]
    public async Task Two_servers_at_the_same_moment_tell_each_trip_once()
    {
        List<Guid> trips = [];
        for (var number = 0; number < 20; number++)
        {
            trips.Add((await EndedAsync()).Trip);
        }

        _host.Clock.Advance(TimeSpan.FromMinutes(16));
        await using var other = server.Start();
        Assert.NotNull(other.Services);

        var noted = await Task.WhenAll(RunAsync(), RunAsync(other), RunAsync(), RunAsync(other));

        Assert.Equal(20, noted.Sum());
        Assert.Equal(20, Assert.Single(await _host.QueryAsync<long>(
            $"""
            SELECT count(*) FROM trips.outbox_events
            WHERE type = 'trips.trip.attention_needed.v1' AND ordering_key IN ({string.Join(", ", trips.Select(trip => $"'{trip}'"))})
            """)));
    }

    [Fact]
    public async Task A_server_looks_for_them_by_itself()
    {
        var (id, _) = await EndedAsync();
        _host.Clock.Advance(TimeSpan.FromMinutes(16));

        await using var other = server.Start(builder => builder.ConfigureServices(services =>
            services.Configure<LatePaymentOptions>(late => late.Interval = TimeSpan.FromMilliseconds(20))));
        Assert.NotNull(other.Services);

        for (var tries = 0; tries < 500 && await CountAsync(id) == 0; tries++)
        {
            await Task.Delay(20, Cancellation);
        }

        Assert.Equal(1, await CountAsync(id));
        // The servers of the tests do not look by themselves, and the real ones do every minute.
        Assert.Equal(TimeSpan.FromMinutes(1), new LatePaymentOptions().Interval);
    }

    /// <summary>A trip that waits for its payment from now on.</summary>
    private async Task<(Guid Trip, Guid Driver)> EndedAsync()
    {
        var (id, driver) = (await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow()), Guid.NewGuid());
        await _host.MoveAsync(id, TripState.AwaitingPayment, driver);
        return (id, driver);
    }

    private async Task<int> RunAsync(TaxiHost? host = null)
    {
        await using var scope = (host ?? _host.Host).Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<LatePayments>().RunAsync(Cancellation);
    }

    private async Task<int> CountAsync(Guid trip) => (await _host.EventsAsync(trip, "attention_needed")).Count;
}
