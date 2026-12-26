using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Identity;
using Taxi.Modules.Catalog.Application.Estimates;
using Taxi.Modules.Catalog.Infrastructure.Estimates;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using static Taxi.IntegrationTests.Catalog.CatalogCalls;
using static Taxi.IntegrationTests.Catalog.EstimateHost;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-15-k and AC-15-l: how long an estimate lives, how often a rider may ask, and what a trip gets.</summary>
public sealed class EstimateLifeTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private EstimateHost _host = null!;
    private Guid _type;
    private Guid _rule;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>Each test begins with one service type that has a rule.</summary>
    public async ValueTask InitializeAsync()
    {
        _host = await StartAsync(server);
        _type = await _host.AddTypeAsync();
        await _host.AddRuleAsync(_type, flagFall: 90);
        _rule = await _host.AddRuleAsync(_type);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task A_trip_gets_every_value_of_the_estimate_of_its_rider()
    {
        var rider = await _host.RiderAsync();
        var id = Assert.Single(await EstimateAsync(rider)).Id;

        var (estimate, _) = await _host.ReadAsync(rider, id);

        Assert.Equal(
            (id, Pickup, Dropoff, 10_000, 960, _type, new Money(380, "SYP"), _rule, 2, _host.Clock.GetUtcNow().AddMinutes(10)),
            (estimate!.Id, estimate.Pickup, estimate.Dropoff, estimate.DistanceMetres, estimate.DurationSeconds, estimate.ServiceTypeId, estimate.Fare,
                estimate.FareRuleId, estimate.FareRuleNumber, estimate.EndsAt));
        Assert.StartsWith("uxi|~@", estimate.Line, StringComparison.Ordinal);
        // Reading does not use it up, and a rule that came since does not change it.
        await _host.AddRuleAsync(_type, flagFall: 500);
        Assert.Equal((380m, _rule), ((await _host.ReadAsync(rider, id)).Estimate!.Fare.Amount, (await _host.ReadAsync(rider, id)).Estimate!.FareRuleId));
    }

    [Fact]
    public async Task Another_rider_and_an_unknown_estimate_get_nothing()
    {
        var (rider, other) = (await _host.RiderAsync(), await _host.RiderAsync());
        var id = Assert.Single(await EstimateAsync(rider)).Id;

        // F-04/AC-8.
        Assert.Equal((null, "common.not_found"), await _host.ReadAsync(other, id));
        Assert.Equal((null, "common.not_found"), await _host.ReadAsync(rider, Guid.NewGuid()));
        _host.Clock.Advance(TimeSpan.FromMinutes(11));
        // Nor does somebody else learn that there was one.
        Assert.Equal((null, "common.not_found"), await _host.ReadAsync(other, id));
    }

    [Fact]
    public async Task An_estimate_ends_after_its_minutes_and_is_forgotten_an_hour_later()
    {
        var rider = await _host.RiderAsync();
        var id = Assert.Single(await EstimateAsync(rider)).Id;

        _host.Clock.Advance(TimeSpan.FromMinutes(10) - Second);
        Assert.Equal("", (await _host.ReadAsync(rider, id)).Refusal);
        _host.Clock.Advance(Second);
        Assert.Equal("catalog.estimate_expired", (await _host.ReadAsync(rider, id)).Refusal);
        // F-04/AC-5: 11 minutes after it was made.
        _host.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal("catalog.estimate_expired", (await _host.ReadAsync(rider, id)).Refusal);

        _host.Clock.Advance(TimeSpan.FromMinutes(59) - Second);
        await RemoveAsync();
        Assert.Equal(("catalog.estimate_expired", 1), ((await _host.ReadAsync(rider, id)).Refusal, await _host.CountAsync("estimated_routes")));
        _host.Clock.Advance(Second);
        // It is unknown from this moment on, also while its row still waits for the next round.
        Assert.Equal(("common.not_found", 1), ((await _host.ReadAsync(rider, id)).Refusal, await _host.CountAsync("estimated_routes")));
        await RemoveAsync();
        Assert.Equal((0, 0), (await _host.CountAsync("estimated_routes"), await _host.CountAsync("estimated_fares")));
        Assert.Equal("common.not_found", (await _host.ReadAsync(rider, id)).Refusal);
    }

    [Fact]
    public async Task The_setting_gives_the_minutes_of_the_next_estimate()
    {
        var rider = await _host.RiderAsync();
        var before = Assert.Single(await EstimateAsync(rider)).Id;
        await _host.ChangeSettingAsync("cfg.fare.estimate_ttl_min", "1");
        var after = Assert.Single(await EstimateAsync(rider)).Id;

        _host.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(("", "catalog.estimate_expired"), ((await _host.ReadAsync(rider, before)).Refusal, (await _host.ReadAsync(rider, after)).Refusal));
    }

    [Fact]
    public async Task An_estimate_of_a_type_that_was_switched_off_is_no_longer_available()
    {
        var rider = await _host.RiderAsync();
        var id = Assert.Single(await EstimateAsync(rider)).Id;

        await SwitchAsync(false, 1);
        // F-02/AC-5.
        Assert.Equal("catalog.service_type_unavailable", (await _host.ReadAsync(rider, id)).Refusal);
        await SwitchAsync(true, 2);
        Assert.Equal("", (await _host.ReadAsync(rider, id)).Refusal);

        Task<bool> SwitchAsync(bool isActive, long version) => _host.CallAsync<IServiceTypes, bool>(async types =>
        {
            await types.SwitchAsync(Actor.System, _type, isActive, version, Cancellation);
            return true;
        });
    }

    [Fact]
    public async Task A_rider_asks_30_times_in_5_minutes_and_then_knows_how_long_to_wait()
    {
        var (rider, other) = (await _host.RiderAsync(), await _host.RiderAsync());
        await EstimateAsync(rider);
        _host.Clock.Advance(TimeSpan.FromSeconds(100));

        // The others at one moment, and more of them than fit. One that has a mistake does not count.
        Assert.Equal(HttpStatusCode.BadRequest, (await AskAsync(rider, Pickup, Pickup)).Status);
        var answers = await Task.WhenAll(Enumerable.Range(0, 35).Select(_ => AskAsync(rider)));

        Assert.Equal((29, 6), (answers.Count(answer => answer.Status == HttpStatusCode.OK), answers.Count(answer => AppUser.Short(answer) == "429 common.rate_limited")));
        Assert.All(answers.Where(answer => answer.Status != HttpStatusCode.OK), answer => Assert.Equal("200", answer.Headers.GetValues("Retry-After").Single()));
        Assert.Equal(30, _host.Maps.Routes.Questions.Count);
        // The limit is of one rider.
        await EstimateAsync(other);

        _host.Clock.Advance(TimeSpan.FromSeconds(199));
        Assert.Equal("429 common.rate_limited", AppUser.Short(await AskAsync(rider)));
        _host.Clock.Advance(Second);
        await EstimateAsync(rider);
        var last = await AskAsync(rider);
        Assert.Equal(("429 common.rate_limited", "100"), (AppUser.Short(last), last.Headers.GetValues("Retry-After").Single()));

        // A round deletes what counts no more.
        await RemoveAsync();
        Assert.Equal(31, await _host.CountAsync("estimate_requests"));
        _host.Clock.Advance(TimeSpan.FromMinutes(5));
        await RemoveAsync();
        Assert.Equal(0, await _host.CountAsync("estimate_requests"));
    }

    [Fact]
    public async Task A_server_deletes_old_estimates_by_itself()
    {
        await EstimateAsync(await _host.RiderAsync());
        _host.Clock.Advance(TimeSpan.FromMinutes(70));

        await using var other = server.Start(builder => builder.ConfigureServices(services =>
            services.Configure<EstimateRemovalOptions>(removal => removal.Interval = TimeSpan.FromMilliseconds(20))));
        Assert.NotNull(other.Services);

        for (var tries = 0; tries < 500 && await _host.CountAsync("estimated_routes") > 0; tries++)
        {
            await Task.Delay(20, Cancellation);
        }

        Assert.Equal(0, await _host.CountAsync("estimated_routes"));
        // A server of the tests has no other interval than this one, and the real one has a minute.
        Assert.Equal(TimeSpan.FromMinutes(1), new EstimateRemovalOptions().Interval);
    }

    private Task<bool> RemoveAsync() => _host.CallAsync<EstimateRemoval, bool>(async removal =>
    {
        await removal.RunAsync(Cancellation);
        return true;
    });
}
