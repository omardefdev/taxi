using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Admin.Infrastructure;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.IntegrationTests.Settings;

/// <summary>C-12 on the side of the server: change, use and refuse.</summary>
public sealed class SettingTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private const string Refresh = "cfg.app.config_refresh_min";
    private const string Phone = "cfg.app.support_phone";
    private const string Minimum = "cfg.app.min_version_rider";
    private const string OfferTime = "cfg.dispatch.offer_timeout_s";
    private const string SignalLost = "cfg.tracking.signal_lost_s";
    private const string Latest = "cfg.app.latest_version_rider";
    private const string Android = "platform:android";

    private TaxiHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await database.MigrateOnceAsync();
        await database.ExecuteAsync("TRUNCATE admin.settings, admin.outbox_events, admin.inbox_events");
        _host = Start();
    }

    public async ValueTask DisposeAsync() => await _host.DisposeAsync();

    // The change of a setting

    [Fact]
    public async Task The_default_is_used_until_a_value_is_stored_and_the_change_is_used_at_once()
    {
        Assert.Equal(60, await ReadAsync(AppSettings.ConfigRefreshMinutes));

        await ChangeAsync(new(Refresh, "global", "30", RowVersion: 0));
        Assert.Equal(30, await ReadAsync(AppSettings.ConfigRefreshMinutes));

        await ChangeAsync(new(Refresh, "global", "45", RowVersion: 1));
        Assert.Equal(45, await ReadAsync(AppSettings.ConfigRefreshMinutes));
        Assert.Equal(["45 2"], await database.QueryAsync<string>("SELECT concat_ws(' ', value, row_version) FROM admin.settings"));
    }

    [Fact]
    public async Task A_change_is_an_event_with_the_value_before_and_after_and_its_handler_runs()
    {
        await ChangeAsync(new(Phone, "global", "+963111234567", RowVersion: 0));
        await ChangeAsync(new(Phone, "global", "", RowVersion: 1));

        await EventHost.WaitUntilAsync(async () =>
            await database.QueryAsync<long>(Events("count(*)") + " AND handled_at IS NOT NULL") is [2L]);
        Assert.Equal(
            [
                """admin.setting.changed.v1 1 {"key": "cfg.app.support_phone", "after": "+963111234567", "scope": "global", "before": ""}""",
                """admin.setting.changed.v1 2 {"key": "cfg.app.support_phone", "after": "", "scope": "global", "before": "+963111234567"}""",
            ],
            await database.QueryAsync<string>(Events("concat_ws(' ', type, sequence, body)") + " ORDER BY sequence"));
        Assert.All(
            await database.QueryAsync<string[]>(Events("completed_handlers")),
            handlers => Assert.Equal([typeof(SettingChangedHandler).FullName], handlers));
    }

    [Theory]
    [InlineData("cfg.dispatch.offer_timeout_s", "global", "0", "value: out_of_range")]
    [InlineData("cfg.dispatch.offer_timeout_s", "global", "61", "value: out_of_range")]
    [InlineData("cfg.dispatch.offer_timeout_s", "global", "015", "value: malformed")]
    [InlineData("cfg.dispatch.offer_timeout_s", "global", "١٥", "value: malformed")]
    [InlineData("cfg.dispatch.offer_timeout_s", "global", "", "value: malformed")]
    [InlineData("cfg.feature.sos", "global", "true", "value: unknown_value")]
    [InlineData(Phone, "global", "0944123412", "value: malformed")]
    [InlineData(Minimum, Android, "1.2", "value: malformed")]
    [InlineData(Minimum, "global", "1.0.0", "scope: unknown_value")]
    [InlineData(Refresh, Android, "30", "scope: unknown_value")]
    [InlineData("cfg.app.download_url_rider", Android, "http://example.test/app", "value: malformed")]
    [InlineData("cfg.app.download_url_rider", "platform:windows", "javascript:x", "scope: unknown_value, value: malformed")]
    [InlineData("cfg.app.nothing", "global", "1", "key: unknown_value")]
    [InlineData("cfg.trip.max_stops", "global", "3", "key: unknown_value")]
    [InlineData("cfg.trip.code_length", "global", "3", "value: out_of_range")]
    [InlineData("cfg.trip.code_length", "global", "7", "value: out_of_range")]
    [InlineData("cfg.trip.code_max_attempts", "global", "2", "value: out_of_range")]
    [InlineData("cfg.trip.code_max_attempts", "global", "11", "value: out_of_range")]
    [InlineData("cfg.trip.rating_window_h", "global", "0", "value: out_of_range")]
    [InlineData("cfg.trip.rating_window_h", "global", "721", "value: out_of_range")]
    [InlineData("cfg.fare.match_confidence_min_pct", "global", "-1", "value: out_of_range")]
    [InlineData("cfg.fare.match_confidence_min_pct", "global", "101", "value: out_of_range")]
    [InlineData("cfg.fare.difference_alert_pct", "global", "4", "value: out_of_range")]
    [InlineData("cfg.fare.difference_alert_pct", "global", "201", "value: out_of_range")]
    [InlineData("cfg.retention.ping_compaction_days", "global", "6", "value: out_of_range")]
    [InlineData("cfg.retention.ping_compaction_days", "global", "91", "value: out_of_range")]
    [InlineData(SignalLost, "global", "9", "value: out_of_range")]
    [InlineData(SignalLost, "global", "301", "value: out_of_range")]
    public async Task A_wrong_change_is_refused_and_nothing_is_stored(string key, string scope, string value, string expected)
    {
        var failure = await Assert.ThrowsAsync<AppException>(() => ChangeAsync(new(key, scope, value, RowVersion: 0)));

        Assert.Equal(CommonErrors.ValidationFailed, failure.Error);
        Assert.Equal(expected, string.Join(", ", failure.Fields!.Select(field => $"{field.Key}: {field.Value.Single().Code}")));
        await AssertStoredAsync(settings: 0, events: 0);
    }

    [Fact]
    public async Task The_refusal_shows_the_limits()
    {
        var failure = await Assert.ThrowsAsync<AppException>(
            () => ChangeAsync(new(OfferTime, "global", "0", RowVersion: 0)));

        Assert.Contains("5 to 60", failure.Fields!["value"][0].Message.English, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task A_change_of_a_value_that_somebody_else_changed_is_refused(long rowVersion)
    {
        await ChangeAsync(new(Refresh, "global", "30", RowVersion: 0));

        var failure = await Assert.ThrowsAsync<AppException>(() => ChangeAsync(new(Refresh, "global", "40", rowVersion)));

        Assert.Equal(CommonErrors.VersionConflict, failure.Error);
        Assert.Equal(30, await ReadAsync(AppSettings.ConfigRefreshMinutes));
        await AssertStoredAsync(settings: 1, events: 1);
    }

    [Fact]
    public async Task Of_changes_at_the_same_time_one_wins()
    {
        var results = await Task.WhenAll(((string[])["10", "11", "12", "13", "14", "15", "16", "17"])
            .Select(async minutes => await Record.ExceptionAsync(() => ChangeAsync(new(Refresh, "global", minutes, RowVersion: 0)))));

        Assert.Single(results, result => result is null);
        Assert.All(results.OfType<Exception>(), result => Assert.Equal(CommonErrors.VersionConflict, Assert.IsType<AppException>(result).Error));
        await AssertStoredAsync(settings: 1, events: 1);
    }

    [Fact]
    public async Task The_minimum_version_is_never_above_the_newest_released_one()
    {
        var tooNew = await Assert.ThrowsAsync<AppException>(() => ChangeAsync(new(Minimum, Android, "1.0.1", RowVersion: 0)));
        Assert.Contains("0.0.0 to 1.0.0", tooNew.Fields!["value"][0].Message.English, StringComparison.Ordinal);

        await ChangeAsync(new(Latest, Android, "1.3.0", RowVersion: 0));
        await ChangeAsync(new(Minimum, Android, "1.2.0", RowVersion: 0));

        var tooOld = await Assert.ThrowsAsync<AppException>(() => ChangeAsync(new(Latest, Android, "1.1.0", RowVersion: 1)));
        Assert.Contains("1.2.0 to", tooOld.Fields!["value"][0].Message.English, StringComparison.Ordinal);

        // Another platform and the other app have versions of their own.
        await Assert.ThrowsAsync<AppException>(() => ChangeAsync(new(Minimum, "platform:ios", "1.2.0", RowVersion: 0)));
        await Assert.ThrowsAsync<AppException>(() => ChangeAsync(new("cfg.app.min_version_driver", Android, "1.2.0", RowVersion: 0)));
    }

    [Fact]
    public async Task The_longest_idle_interval_is_never_below_the_shortest_one()
    {
        const string Shortest = "cfg.tracking.interval_idle_min_s";
        const string Longest = "cfg.tracking.interval_idle_max_s";

        var tooShort = await Assert.ThrowsAsync<AppException>(() => ChangeAsync(new(Longest, "global", "14", RowVersion: 0)));
        Assert.Contains("15 to 120", tooShort.Fields!["value"][0].Message.English, StringComparison.Ordinal);
        var tooLong = await Assert.ThrowsAsync<AppException>(() => ChangeAsync(new(Shortest, "global", "31", RowVersion: 0)));
        Assert.Contains("5 to 30", tooLong.Fields!["value"][0].Message.English, StringComparison.Ordinal);
        await AssertStoredAsync(settings: 0, events: 0);

        // Both may be the same, and each compares itself with the stored value of the other one.
        await ChangeAsync(new(Longest, "global", "15", RowVersion: 0));
        await Assert.ThrowsAsync<AppException>(() => ChangeAsync(new(Shortest, "global", "16", RowVersion: 0)));
        await ChangeAsync(new(Shortest, "global", "10", RowVersion: 0));
        await ChangeAsync(new(Longest, "global", "10", RowVersion: 1));
    }

    // The use of a setting

    [Fact]
    public async Task Another_server_uses_a_change_after_its_next_look()
    {
        // The other server hears nothing, because it delivers no events. It has to look by itself.
        await using var other = Start(services => services
            .Configure<Persistence.Events.EventOptions>(EventHost.NoDelivery)
            .Configure<SettingCacheOptions>(options => options.RefreshInterval = TimeSpan.FromMilliseconds(50)));
        Assert.Equal(60, await ReadAsync(AppSettings.ConfigRefreshMinutes, other));

        await ChangeAsync(new(Refresh, "global", "30", RowVersion: 0));

        await EventHost.WaitUntilAsync(async () => await ReadAsync(AppSettings.ConfigRefreshMinutes, other) == 30);
    }

    [Fact]
    public void The_other_servers_look_at_least_once_a_minute()
    {
        Assert.InRange(new SettingCacheOptions().RefreshInterval, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(55));
    }

    [Fact]
    public async Task While_the_values_cannot_be_read_the_last_ones_stay_in_use()
    {
        await ChangeAsync(new(Refresh, "global", "30", RowVersion: 0));
        await database.ExecuteAsync("ALTER TABLE admin.settings RENAME TO settings_away");
        try
        {
            var cache = _host.Services.GetRequiredService<ISettingCache>();
            await Assert.ThrowsAsync<Npgsql.PostgresException>(() => cache.RefreshAsync(Cancellation));

            Assert.Equal(30, await ReadAsync(AppSettings.ConfigRefreshMinutes));
        }
        finally
        {
            await database.ExecuteAsync("ALTER TABLE admin.settings_away RENAME TO settings");
        }
    }

    [Fact]
    public async Task A_stored_value_outside_the_limits_of_a_newer_server_is_not_used()
    {
        await ChangeAsync(new(Refresh, "global", "30", RowVersion: 0));
        await database.ExecuteAsync("UPDATE admin.settings SET value = '100000'");
        await _host.Services.GetRequiredService<ISettingCache>().RefreshAsync(Cancellation);

        Assert.Equal(60, await ReadAsync(AppSettings.ConfigRefreshMinutes));
    }

    // The settings of an app

    [Fact]
    public async Task An_app_receives_its_own_settings_and_flags_and_nothing_else()
    {
        using var client = _host.CreateClient();

        var rider = await client.AskAsync("/api/v1/public/app-config", Http.RiderApp);
        var driver = await client.AskAsync(
            "/api/v1/public/app-config", ("X-App", "driver"), ("X-App-Version", "1.0.0"), ("X-App-Platform", "ios"));

        Assert.Equal(
            """
            {"minimumVersion":"1.0.0","updateRequired":false,"settings":{"cfg.app.config_refresh_min":"60","cfg.app.poll_interval_s":"5","cfg.app.support_phone":"","cfg.auth.otp_length":"6","cfg.auth.phone_prefix":"+9639","cfg.maps.search_min_chars":"2","cfg.tracking.signal_lost_s":"30"},"flags":{"cfg.feature.announcements":false,"cfg.feature.chat":false,"cfg.feature.coupons":false,"cfg.feature.electronic_payment":false,"cfg.feature.favorite_driver":false,"cfg.feature.gift_cards":false,"cfg.feature.multi_stop":false,"cfg.feature.paid_waiting":false,"cfg.feature.push":true,"cfg.feature.ride_preferences":false,"cfg.feature.rider_web":false,"cfg.feature.round_trip":false,"cfg.feature.scheduled_booking":false,"cfg.feature.sos":false,"cfg.feature.tipping":false,"cfg.feature.trip_sharing":false},"map":{"address":"https://map.example.test/taxi","firstPlace":{"lat":33.5138,"lng":36.2765},"firstZoom":11.5}}
            """,
            rider.Text);
        Assert.Equal(
            """
            {"minimumVersion":"1.0.0","updateRequired":false,"settings":{"cfg.app.config_refresh_min":"60","cfg.app.poll_interval_s":"5","cfg.app.support_phone":"","cfg.auth.otp_length":"6","cfg.auth.phone_prefix":"+9639","cfg.tracking.batch_max_points":"100","cfg.tracking.interval_idle_max_s":"30","cfg.tracking.interval_idle_min_s":"15","cfg.tracking.interval_in_trip_s":"5","cfg.tracking.queue_max_h":"24"},"flags":{"cfg.feature.announcements":false,"cfg.feature.chat":false,"cfg.feature.distance_filter":false,"cfg.feature.driver_earnings":false,"cfg.feature.multi_stop":false,"cfg.feature.paid_waiting":false,"cfg.feature.push":true,"cfg.feature.rider_rating":false,"cfg.feature.round_trip":false},"map":{"address":"https://map.example.test/taxi","firstPlace":{"lat":33.5138,"lng":36.2765},"firstZoom":11.5}}
            """,
            driver.Text);
    }

    /// <summary>AC-25-e: each limit is a value, and only the rider app gets it (PLAN-25 section 3.2).</summary>
    [Theory]
    [InlineData("10")]
    [InlineData("300")]
    public async Task The_rider_app_gets_a_changed_time_of_a_lost_signal_with_its_next_question(string seconds)
    {
        using var client = _host.CreateClient();
        await ChangeAsync(new(SignalLost, "global", seconds, RowVersion: 0));

        var rider = await client.AskAsync("/api/v1/public/app-config", Http.RiderApp);
        var driver = await client.AskAsync(
            "/api/v1/public/app-config", ("X-App", "driver"), ("X-App-Version", "1.0.0"), ("X-App-Platform", "ios"));

        Assert.Equal(seconds, rider.Json.GetProperty("settings").GetProperty(SignalLost).GetString());
        Assert.DoesNotContain(SignalLost, driver.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_old_app_reads_its_settings_with_the_newest_values_and_learns_that_it_is_too_old()
    {
        await RequireVersionAsync("1.2.0");
        await ChangeAsync(new(Phone, "global", "+963111234567", RowVersion: 0));
        await ChangeAsync(new("cfg.feature.sos", "global", "on", RowVersion: 0));
        using var client = _host.CreateClient();

        var answer = await client.AskAsync("/api/v1/public/app-config", RiderWith("1.1.9"));

        Assert.Equal(StatusCodes.Status200OK, (int)answer.Status);
        Assert.Equal("True", answer.Member("updateRequired"));
        Assert.Equal("1.2.0", answer.Member("minimumVersion"));
        Assert.Equal("https://example.test/rider", answer.Member("downloadUrl"));
        Assert.Equal("+963111234567", answer.Json.GetProperty("settings").GetProperty(Phone).GetString());
        Assert.True(answer.Json.GetProperty("flags").GetProperty("cfg.feature.sos").GetBoolean());
    }

    [Fact]
    public async Task The_settings_of_an_app_need_its_headers()
    {
        using var client = _host.CreateClient();

        var answer = await client.AskAsync("/api/v1/public/app-config");

        Assert.Equal("common.validation_failed", answer.Member("code"));
        Assert.Equal(["X-App: required", "X-App-Platform: required", "X-App-Version: required"], answer.FieldErrors());
    }

    // The two refusals

    [Theory]
    [InlineData("/api/v1/auth/probe", "1.1.9", "android", 403)]
    [InlineData("/api/v1/auth/probe", "1.2.0", "android", 200)]
    [InlineData("/api/v1/auth/probe", "1.10.0", "android", 200)]
    [InlineData("/api/v1/auth/probe", "1.1.9", "ios", 200)]
    [InlineData("/api/v1/public/probe", "1.1.9", "android", 200)]
    [InlineData("/api/v1/webhooks/probe", "1.1.9", "android", 200)]
    [InlineData("/api/v1/rider/nothing", "1.1.9", "android", 404)]
    public async Task An_app_below_the_minimum_is_refused_on_the_paths_of_the_apps(
        string path, string version, string platform, int status)
    {
        await RequireVersionAsync("1.2.0");
        using var client = _host.CreateClient();

        var answer = await client.AskAsync(path, RiderWith(version, platform));

        Assert.Equal(status, (int)answer.Status);
        if (status == StatusCodes.Status403Forbidden)
        {
            Assert.Equal("common.app_update_required", answer.Member("code"));
            Assert.Equal("1.2.0", answer.Member("minimumVersion"));
            Assert.Equal("https://example.test/rider", answer.Member("downloadUrl"));
        }
    }

    [Fact]
    public async Task A_request_of_a_feature_is_refused_while_its_flag_is_off()
    {
        using var client = _host.CreateClient();

        var off = await client.AskAsync("/api/v1/public/sos");
        await ChangeAsync(new("cfg.feature.sos", "global", "on", RowVersion: 0));
        var on = await client.AskAsync("/api/v1/public/sos");
        await ChangeAsync(new("cfg.feature.sos", "global", "off", RowVersion: 1));
        var again = await client.AskAsync("/api/v1/public/sos");

        Assert.Equal(["403 common.feature_disabled", "200 ", "403 common.feature_disabled"],
            new[] { off, on, again }.Select(answer => $"{(int)answer.Status} {answer.Member("code")}"));
    }

    private static (string Name, string Value)[] RiderWith(string version, string platform = "android") =>
        [("X-App", "rider"), ("X-App-Version", version), ("X-App-Platform", platform)];

    private static void Map(IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapApi();
        api.MapGet("/auth/probe", () => TypedResults.Ok());
        api.MapGet("/public/probe", () => TypedResults.Ok());
        api.MapGet("/webhooks/probe", () => TypedResults.Ok());
        api.MapGroup("/public").RequireFeature(FeatureFlags.Sos).MapGet("/sos", () => TypedResults.Ok());
    }

    private async Task RequireVersionAsync(string version)
    {
        await ChangeAsync(new(Latest, Android, version, RowVersion: 0));
        await ChangeAsync(new(Minimum, Android, version, RowVersion: 0));
        await ChangeAsync(new("cfg.app.download_url_rider", Android, "https://example.test/rider", RowVersion: 0));
    }

    private TaxiHost Start(Action<IServiceCollection>? configure = null) => new(database.Connection, builder =>
    {
        ProbeModule.AddTo(builder, Map);
        builder.ConfigureServices(services => configure?.Invoke(services));
    });

    private async Task ChangeAsync(SettingChange change)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SettingService>().ChangeAsync(change, Cancellation);
    }

    /// <summary>Of the events of settings. The audit records are in the same table.</summary>
    private static string Events(string what) => $"SELECT {what} FROM admin.outbox_events WHERE type = 'admin.setting.changed.v1'";

    private ValueTask<T> ReadAsync<T>(Setting<T> setting, TaxiHost? host = null) =>
        (host ?? _host).Services.GetRequiredService<ISettings>().GetAsync(setting, Cancellation);

    private async Task AssertStoredAsync(long settings, long events)
    {
        Assert.Equal([settings], await database.QueryAsync<long>("SELECT count(*) FROM admin.settings"));
        Assert.Equal([events], await database.QueryAsync<long>(Events("count(*)")));
    }
}
