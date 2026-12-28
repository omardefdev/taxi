using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Domain;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-j: the radius, and a search that finds nobody (PLAN-18 section 3.6). The test moves the clock.</summary>
public sealed class RadiusTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private SearchHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>C-02/AC-4.</summary>
    [Fact]
    public async Task The_radius_grows_at_once_when_nobody_is_left_inside_it()
    {
        var driver = await _host.DriverAsync(3_500);
        var trip = await _host.SearchAsync();

        await _host.RoundAsync();

        var offer = Assert.Single(await _host.OffersAsync(trip));
        Assert.Equal((driver.Account, 4_000, _host.Now), (offer.DriverId, offer.RadiusMetres, offer.SentAt));
        Assert.Equal((1, 4_000), await RadiusAsync(trip));
    }

    [Fact]
    public async Task The_radius_stays_while_an_offer_is_open()
    {
        var (near, far) = (await _host.DriverAsync(500), await _host.DriverAsync(3_500));
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();

        // Four slots are free, and nobody but the far one is there.
        for (var second = 0; second < 14; second++)
        {
            await _host.GoOnAsync(1);
            Assert.Equal((0, 2_000), await RadiusAsync(trip));
        }

        await _host.GoOnAsync(1);
        Assert.Equal("1 Expired, 2 Open", await _host.TellAsync(trip, near, far));
        Assert.Equal((1, 4_000), await RadiusAsync(trip));
    }

    [Fact]
    public async Task Who_comes_online_at_the_largest_radius_is_found_at_the_next_look()
    {
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        Assert.Equal((2, 8_000), await RadiusAsync(trip));
        await _host.GoOnAsync(7);
        var driver = await _host.DriverAsync(7_500);

        await _host.GoOnAsync(2);
        Assert.Empty(await _host.OffersAsync(trip));
        await _host.GoOnAsync(1);
        Assert.Equal([driver.Account], await _host.AskedAsync(trip));
    }

    /// <summary>C-02/AC-5 and F-05/AC-4.</summary>
    [Fact]
    public async Task With_nobody_near_the_trip_ends_after_its_time_without_a_driver()
    {
        await _host.DriverAsync(8_100);
        var rider = await _host.Trips.RiderAsync();
        var trip = await _host.SearchAsync(await _host.Trips.AccountOfAsync(rider));
        await _host.GoOnAsync(179);
        Assert.Equal("Searching", await StateAsync());

        await _host.GoOnAsync(1);

        Assert.Equal("NoDriverFound", await StateAsync());
        var search = await _host.SearchOfAsync(trip);
        Assert.Equal((SearchEnd.NoDriverFound, _host.Now), (search.Outcome, search.EndedAt));
        Assert.Empty(await _host.OffersAsync(trip));

        async Task<string?> StateAsync() => (await rider.AskAsync($"{TripHost.Address}/{trip}")).Json.GetProperty("state").GetString();
    }

    private async Task<(int, int)> RadiusAsync(Guid trip) => await _host.SearchOfAsync(trip) is var search ? (search.Widenings, search.RadiusMetres) : default;
}
