using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Dispatch.Application;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>The seven settings of the search (AC-18-c at their limits).</summary>
public sealed class DispatchSettingTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private TaxiHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await database.MigrateOnceAsync();
        await database.ExecuteAsync("TRUNCATE admin.settings");
        _host = new(database.Connection);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task A_search_reads_the_values_of_the_specification_until_staff_change_one()
    {
        Assert.Equal(SearchRows.Terms, await ReadAsync());

        await ChangeAsync(DispatchSettings.OfferSeconds, 20);

        Assert.Equal(SearchRows.Terms with { OfferSeconds = 20 }, await ReadAsync());
    }

    [Theory]
    [InlineData("cfg.dispatch.initial_radius_km", 1, 20)]
    [InlineData("cfg.dispatch.offer_timeout_s", 5, 60)]
    [InlineData("cfg.dispatch.broadcast_size", 1, 20)]
    [InlineData("cfg.dispatch.search_timeout_s", 30, 900)]
    [InlineData("cfg.dispatch.radius_widenings", 0, 5)]
    [InlineData("cfg.dispatch.radius_factor", 1, 4)]
    [InlineData("cfg.dispatch.manual_search_timeout_s", 60, 3600)]
    public async Task Each_limit_is_allowed_and_one_beyond_it_is_not(string key, int from, int to)
    {
        var setting = DispatchSettings.All.Single(setting => setting.Key == key);

        await AssertRefusedAsync(setting, from - 1, "out_of_range");
        await AssertRefusedAsync(setting, to + 1, "out_of_range");
        await ChangeAsync(setting, from);
        await ChangeAsync(setting, to, rowVersion: 1);
    }

    /// <summary>An offer may take as long as its search, and no second more, from whichever side the change comes.</summary>
    [Fact]
    public async Task The_time_of_an_offer_is_never_above_the_time_of_a_search()
    {
        await ChangeAsync(DispatchSettings.SearchSeconds, 40);

        await AssertRefusedAsync(DispatchSettings.OfferSeconds, 41, "out_of_range");
        await ChangeAsync(DispatchSettings.OfferSeconds, 40);
        await AssertRefusedAsync(DispatchSettings.SearchSeconds, 39, "out_of_range", rowVersion: 1);
    }

    [Fact]
    public void No_app_receives_one() => Assert.All(DispatchSettings.All, setting => Assert.Equal(SettingReceivers.None, setting.SentTo));

    private async Task<Modules.Dispatch.Domain.SearchTerms> ReadAsync()
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await DispatchSettings.ReadAsync(scope.ServiceProvider.GetRequiredService<ISettings>(), Cancellation);
    }

    private async Task ChangeAsync(Setting setting, int value, long rowVersion = 0)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SettingService>().ChangeAsync(
            new(setting.Key, "global", value.ToString(System.Globalization.CultureInfo.InvariantCulture), rowVersion), Cancellation);
    }

    private async Task AssertRefusedAsync(Setting setting, int value, string code, long rowVersion = 0)
    {
        var refusal = await Assert.ThrowsAsync<AppException>(() => ChangeAsync(setting, value, rowVersion));
        Assert.Equal((CommonErrors.ValidationFailed, code), (refusal.Error, refusal.Fields!["value"].Single().Code));
    }
}
