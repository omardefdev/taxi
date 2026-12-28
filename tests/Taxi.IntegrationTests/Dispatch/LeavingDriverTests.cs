using Taxi.IntegrationTests.Identity;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>AC-18-r: a driver who leaves while an offer is open, or while a round is at work (PLAN-18 section 3.13).</summary>
public sealed class LeavingDriverTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private SearchHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await SearchHost.StartAsync(fixture, DispatchMode.Sequential);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData("tap")]
    [InlineData("sign-out")]
    [InlineData("second device")]
    [InlineData("block")]
    public async Task Whoever_goes_offline_loses_his_offer_and_the_next_one_gets_the_slot(string how)
    {
        var (driver, next) = (await _host.DriverAsync(100, signsIn: true), await _host.DriverAsync(200));
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();
        Assert.Equal([driver.Account], await _host.AskedAsync(trip));
        await _host.AdvanceAsync(2);

        await (how switch
        {
            "tap" => driver.User.PostAsync("/driver/offline", new { }),
            "sign-out" => driver.User.SignOutAsync(),
            "second device" => driver.User.OnAnotherDevice().EnterAsync(),
            _ => fixture.Apps.BlockAsync(driver.User),
        });
        await _host.DeliverAsync();

        Assert.Equal("1 Withdrawn", await _host.TellAsync(trip, driver, next));
        Assert.Equal(["OfferCreated", "OfferWithdrawn Withdrawn"], await _host.MessagesAsync(driver));
        Assert.Equal(_host.Now, (await _host.SearchOfAsync(trip)).DueAt);
        await _host.RoundAsync();
        Assert.Equal("1 Withdrawn, 2 Open", await _host.TellAsync(trip, driver, next));
    }

    [Fact]
    public async Task Whoever_goes_offline_while_the_round_asks_the_other_modules_gets_no_offer()
    {
        var (driver, next) = (await _host.DriverAsync(100, signsIn: true), await _host.DriverAsync(200));
        var trip = await _host.SearchAsync();
        _host.WhileAsking = () => driver.User.PostAsync("/driver/offline", new { });

        await _host.RoundAsync();

        Assert.Equal("2 Open", await _host.TellAsync(trip, driver, next));
        Assert.Empty(await _host.MessagesAsync(driver));
    }

    /// <summary>F-06/AC-6 at the search.</summary>
    [Fact]
    public async Task A_silent_driver_keeps_his_offer_until_its_end_and_gets_no_new_one()
    {
        var driver = await _host.DriverAsync(100, signsIn: true);
        _host.FallSilent(driver);
        await _host.AdvanceAsync(50);
        var trip = await _host.SearchAsync();
        await _host.RoundAsync();

        await _host.GoOnAsync(14);
        Assert.Equal("1 Open", await _host.TellAsync(trip, driver));
        Assert.Equal("False", (await driver.User.AskAsync("/driver/state")).Member("isPresent"));
        await _host.GoOnAsync(1);
        Assert.Equal("1 Expired", await _host.TellAsync(trip, driver));

        var another = await _host.SearchAsync();
        await _host.RoundAsync();
        Assert.Empty(await _host.OffersAsync(another));
        await _host.SendAsync(driver);
        await _host.GoOnAsync(5);
        Assert.Equal([driver.Account], await _host.AskedAsync(another));
    }
}
