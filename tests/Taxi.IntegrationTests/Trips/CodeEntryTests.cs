using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-20-e and AC-20-f: the driver types the code, has so many attempts, and then the code is locked (PLAN-20 section 3.2).</summary>
public sealed class CodeEntryTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string Wrong = "422 trips.code_wrong";
    private const string Locked = "409 trips.code_locked";

    private TripHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData("0482")]
    [InlineData("  0482\t")]
    [InlineData("٠٤٨٢")]
    [InlineData("۰۴۸۲")]
    [InlineData("\u00A0٠4٨2 ")]
    public async Task The_right_code_starts_the_ride_in_both_forms_of_the_digits(string typed)
    {
        // It is random again for the next trip, because the other cases of this test have the same one.
        _host.Digits.Next("0482");
        var (driver, id) = await ArrivedAsync();
        Assert.Equal("0482", await _host.CodeOfAsync(id));

        var answer = await TypeAsync(driver, id, typed);

        Assert.Equal(("200", "InProgress"), (AppUser.Short(answer), answer.Member("state")));
        // C-05/AC-1. The next trip may have the code again.
        await _host.MoveAsync(id, TripState.Completed, await _host.AccountOfAsync(driver));
    }

    /// <summary>C-05/AC-3: the state is asked before the code, and nothing is counted.</summary>
    [Fact]
    public async Task A_driver_who_is_on_his_way_types_nothing()
    {
        var driver = await _host.DriverAsync();
        var id = await _host.SearchAsync(await _host.RiderAsync());
        await _host.MoveAsync(id, TripState.Accepted, await _host.AccountOfAsync(driver));
        var code = await _host.CodeOfAsync(id);

        foreach (var typed in (string[])[code, ChosenDigits.OtherThan(code), "x"])
        {
            Assert.Equal("409 trips.invalid_transition", AppUser.Short(await TypeAsync(driver, id, typed)));
        }

        Assert.Equal(5, await AttemptsAsync(id));
    }

    [Fact]
    public async Task A_text_that_can_be_no_code_takes_no_attempt()
    {
        var (driver, id) = await ArrivedAsync();
        var code = await _host.CodeOfAsync(id);

        foreach (var typed in (string[])[code[..3], code + "0", "12a4", code[..2] + " " + code[2..], "-" + code[1..], "१२३४"])
        {
            var answer = await TypeAsync(driver, id, typed);
            Assert.Equal((typed, "400 common.validation_failed", "code: malformed"), (typed, AppUser.Short(answer), string.Join(", ", answer.FieldErrors())));
            Assert.Contains("4", answer.Json.GetProperty("errors").GetProperty("code")[0].GetProperty("message").GetString(), StringComparison.Ordinal);
        }

        Assert.Equal("code: required", string.Join(", ", (await TypeAsync(driver, id, "  ")).FieldErrors()));
        Assert.Equal(5, await AttemptsAsync(id));
    }

    [Fact]
    public async Task Four_wrong_codes_and_the_right_one_start_the_ride()
    {
        var (driver, id) = await ArrivedAsync();
        var code = await _host.CodeOfAsync(id);

        // C-05/AC-2.
        Assert.Equal([$"{Wrong} 4", $"{Wrong} 3", $"{Wrong} 2", $"{Wrong} 1"], await TypeWrongAsync(driver, id, 4));
        Assert.Equal("""{"length":4,"attemptsLeft":1}""", (await driver.AskAsync($"{Address}/{id}")).Member("codeEntry"));

        Assert.Equal("200", AppUser.Short(await TypeAsync(driver, id, code)));
        Assert.Empty(await _host.EventsAsync(id, "attention_needed"));
        // The attempts that were left stay with the row.
        Assert.Equal(1, await AttemptsAsync(id));
    }

    [Fact]
    public async Task After_the_last_attempt_the_right_code_opens_nothing_and_staff_hear_of_it_once()
    {
        var (driver, id) = await ArrivedAsync();
        var code = await _host.CodeOfAsync(id);

        Assert.Equal([$"{Wrong} 4", $"{Wrong} 3", $"{Wrong} 2", $"{Wrong} 1", $"{Wrong} 0"], await TypeWrongAsync(driver, id, 5));
        Assert.Equal(["CodeLocked"], await AlertsAsync(id));

        // C-05/AC-4.
        var refusal = await TypeAsync(driver, id, code);
        Assert.Equal((Locked, null), (AppUser.Short(refusal), refusal.Member("attemptsLeft")));
        Assert.Equal([Locked, Locked], await TypeWrongAsync(driver, id, 2));
        Assert.Equal(["CodeLocked"], await AlertsAsync(id));
        Assert.Equal("""{"length":4,"attemptsLeft":0}""", (await driver.AskAsync($"{Address}/{id}")).Member("codeEntry"));

        // The driver is not caught: he reports that nobody came, and he gives the trip back.
        await _host.AdvanceAsync(TimeSpan.FromMinutes(10), driver);
        Assert.Equal("200", AppUser.Short(await StepAsync(driver, id, "no-show")));
        Assert.Equal("204", AppUser.Short(await StepAsync(driver, id, "cancel", new { reason = "driver_cannot_reach" })));

        // With its next driver the trip has a new code, and that one can be locked too.
        var next = await _host.DriverAsync();
        await _host.MoveAsync(id, TripState.Arrived, await _host.AccountOfAsync(next));
        Assert.Null((await TripRows.ReadAsync(_host.Host, id)).CodeLockedAt);
        Assert.Equal(5, (await TypeWrongAsync(next, id, 5)).Count(answer => answer.StartsWith(Wrong, StringComparison.Ordinal)));
        Assert.Equal(["CodeLocked", "RiderNoShow", "CodeLocked"], await AlertsAsync(id));
    }

    /// <summary>A hundred requests at one moment are compared one after the other.</summary>
    [Fact]
    public async Task A_hundred_codes_at_one_moment_are_no_more_than_the_attempts()
    {
        var (driver, id) = await ArrivedAsync();
        var wrong = ChosenDigits.OtherThan(await _host.CodeOfAsync(id));

        var answers = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => TypeAsync(driver, id, wrong)));

        Assert.Equal(
            [$"{Locked} ", $"{Wrong} 0", $"{Wrong} 1", $"{Wrong} 2", $"{Wrong} 3", $"{Wrong} 4"],
            answers.Select(answer => $"{AppUser.Short(answer)} {answer.Member("attemptsLeft")}").Distinct().Order(StringComparer.Ordinal));
        Assert.Equal(5, answers.Count(answer => AppUser.Short(answer) == Wrong));
        Assert.Equal(["CodeLocked"], await AlertsAsync(id));
        Assert.Equal(TripState.Arrived, (await TripRows.ReadAsync(_host.Host, id)).State);
    }

    [Fact]
    public async Task A_trip_keeps_the_length_and_the_attempts_of_its_request()
    {
        await _host.SetAsync("cfg.trip.code_length", "6");
        await _host.SetAsync("cfg.trip.code_max_attempts", "3");
        var (driver, id) = await ArrivedAsync();
        await _host.SetAsync("cfg.trip.code_length", "4");
        await _host.SetAsync("cfg.trip.code_max_attempts", "10");
        var code = await _host.CodeOfAsync(id);

        Assert.Matches("^[0-9]{6}$", code);
        Assert.Equal("""{"length":6,"attemptsLeft":3}""", (await driver.AskAsync($"{Address}/{id}")).Member("codeEntry"));
        Assert.Equal("code: malformed", string.Join(", ", (await TypeAsync(driver, id, code[..4])).FieldErrors()));
        Assert.Equal([$"{Wrong} 2", $"{Wrong} 1", $"{Wrong} 0"], await TypeWrongAsync(driver, id, 3));
        Assert.Equal(Locked, AppUser.Short(await TypeAsync(driver, id, code)));
    }

    /// <summary>It counts as locked. The first try tells the staff, and the next one does not.</summary>
    [Theory]
    [InlineData("DELETE FROM trips.trip_codes")]
    [InlineData("UPDATE trips.trip_codes SET sealed = 'Q2ZESjg'")]
    public async Task A_trip_without_a_code_that_can_be_read_is_locked_from_the_first_try_on(string fault)
    {
        var (driver, id) = await ArrivedAsync();
        await _host.QueryAsync<int>($"{fault} WHERE trip_id = '{id}' RETURNING 1");
        Assert.Empty(await AlertsAsync(id));

        Assert.Equal(Locked, AppUser.Short(await TypeAsync(driver, id, "1234")));
        Assert.Equal(["CodeLocked"], await AlertsAsync(id));
        Assert.Equal(Locked, AppUser.Short(await TypeAsync(driver, id, "1234")));
        Assert.Equal(["CodeLocked"], await AlertsAsync(id));
    }

    [Fact]
    public async Task A_refusal_says_in_both_languages_who_helps()
    {
        var (driver, id) = await ArrivedAsync();
        await TypeWrongAsync(driver, id, 5);

        var arabic = await TypeAsync(driver, id, "0000");
        driver.Language = "en";
        var english = await TypeAsync(driver, id, "0000");

        Assert.Contains("رمز", arabic.Member("detail"), StringComparison.Ordinal);
        Assert.Contains("code", english.Member("detail"), StringComparison.Ordinal);
    }

    private static Task<Answer> TypeAsync(AppUser driver, Guid trip, string code) => StepAsync(driver, trip, "start", new { code });

    /// <summary>Types a wrong code so many times, and says each answer with the attempts that are left.</summary>
    private async Task<IReadOnlyList<string>> TypeWrongAsync(AppUser driver, Guid trip, int times)
    {
        var wrong = ChosenDigits.OtherThan(await _host.CodeOfAsync(trip));
        var answers = new List<string>();
        for (var count = 0; count < times; count++)
        {
            var answer = await TypeAsync(driver, trip, wrong);
            answers.Add($"{AppUser.Short(answer)} {answer.Member("attemptsLeft")}".Trim());
        }

        return answers;
    }

    private async Task<(AppUser Driver, Guid Trip)> ArrivedAsync()
    {
        var driver = await _host.DriverAsync();
        var id = await _host.SearchAsync(await _host.RiderAsync());
        await _host.MoveAsync(id, TripState.Arrived, await _host.AccountOfAsync(driver));
        return (driver, id);
    }

    private async Task<int> AttemptsAsync(Guid trip) =>
        Assert.Single(await _host.QueryAsync<int>($"SELECT attempts_left FROM trips.trip_codes WHERE trip_id = '{trip}'"));

    /// <summary>The reasons for which staff heard of a trip, in their order.</summary>
    private async Task<IEnumerable<string>> AlertsAsync(Guid trip) =>
        (await _host.EventsAsync(trip, "attention_needed")).Select(told => told.GetProperty("reason").GetString()!);
}
