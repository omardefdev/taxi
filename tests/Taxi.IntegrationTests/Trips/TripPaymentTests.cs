using System.Net;
using Npgsql;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>AC-16-l and the payment of AC-16-s: the driver confirms the cash, and the module Payments keeps one payment (F-09).</summary>
public sealed class TripPaymentTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private const string WrongForm = "400 common.validation_failed";

    private TripHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task The_full_amount_completes_the_trip_and_makes_one_payment()
    {
        var (driver, id) = await EndedAsync();
        var now = _host.Clock.GetUtcNow();

        // F-09/AC-1. A reason that nobody needs is not kept.
        var answer = await ConfirmAsync(driver, id, "380", reason: "لا يلزم");

        Assert.Equal((HttpStatusCode.OK, "Completed", "7"), (answer.Status, answer.Member("state"), answer.Member("sequence")));
        Assert.Equal(now, answer.Json.GetProperty("moments").GetProperty("completedAt").GetDateTimeOffset());
        var (trip, account) = (await TripRows.ReadAsync(_host.Host, id), await _host.AccountOfAsync(driver));
        Assert.Equal((380m, 0m, TripActorKind.Driver, account), (trip.ReceivedAmount, trip.UncollectedAmount, trip.ConfirmedByKind, trip.ConfirmedById));
        Assert.Equal(["-"], await LowerAmountReasonsAsync(id));
        Assert.Equal(
            $"{id} {trip.RiderId} {account} Cash Confirmed 380.00 380.00 0.00 SYP Driver {account} t",
            Assert.Single(await PaymentsAsync(id, now)));
    }

    [Fact]
    public async Task A_lower_amount_with_its_reason_leaves_a_part_uncollected()
    {
        var (driver, id) = await EndedAsync();

        // F-09/AC-2. The reason stands in the trip event alone.
        var answer = await ConfirmAsync(driver, id, "300", reason: "  لم يكن   معه ما يكفي ");

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        var cash = answer.Json.GetProperty("collectedCash");
        Assert.Equal(("300.00", "80.00"), (cash.GetProperty("received").GetProperty("amount").GetString(), cash.GetProperty("uncollected").GetProperty("amount").GetString()));
        Assert.Equal(["لم يكن معه ما يكفي"], await LowerAmountReasonsAsync(id));
        Assert.DoesNotContain("يكفي", answer.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("يكفي", Assert.Single(await _host.EventsAsync(id, "completed")).GetRawText(), StringComparison.Ordinal);
        Assert.Contains(" 380.00 300.00 80.00 SYP ", Assert.Single(await PaymentsAsync(id, _host.Clock.GetUtcNow())), StringComparison.Ordinal);
        // F-09 BR-4: it blocks nobody.
        await _host.MoveAsync(await _host.SearchAsync(await _host.RiderAsync()), TripState.Accepted, await _host.AccountOfAsync(driver));
    }

    [Theory]
    [InlineData("300", "SYP", null, "lowerAmountReason: required")]
    [InlineData("300", "SYP", "   ", "lowerAmountReason: required")]
    [InlineData("0", "SYP", null, "lowerAmountReason: required")]
    [InlineData("381", "SYP", null, "received: out_of_range")]
    [InlineData("-1", "SYP", "سبب", "received: out_of_range")]
    [InlineData("380", "USD", null, "received: unknown_value")]
    [InlineData("379.999", "SYP", "سبب", "received: malformed")]
    [InlineData("380.000", "SYP", null, "received: malformed")]
    public async Task An_amount_that_the_rules_do_not_allow_is_refused_at_its_field(string amount, string currency, string? reason, string expected)
    {
        var (driver, id) = await EndedAsync();

        var answer = await ConfirmAsync(driver, id, amount, reason, currency);

        // F-09/AC-3 is the first one.
        Assert.Equal((WrongForm, expected), (AppUser.Short(answer), Assert.Single(answer.FieldErrors())));
        Assert.Equal(TripState.AwaitingPayment, (await TripRows.ReadAsync(_host.Host, id)).State);
        if (expected.EndsWith("out_of_range", StringComparison.Ordinal))
        {
            // It names both limits.
            Assert.Matches("0.*380", answer.Json.GetProperty("errors").GetProperty("received")[0].GetProperty("message").GetString());
        }
    }

    [Fact]
    public async Task A_reason_has_at_most_200_characters_and_an_amount_of_zero_is_possible()
    {
        var (driver, id) = await EndedAsync();

        Assert.Equal(["lowerAmountReason: out_of_range"], (await ConfirmAsync(driver, id, "0", new string('س', 201))).FieldErrors());
        Assert.Equal("200", AppUser.Short(await ConfirmAsync(driver, id, "0", new string('س', 200))));
        Assert.Contains(" 380.00 0.00 380.00 SYP ", Assert.Single(await PaymentsAsync(id, _host.Clock.GetUtcNow())), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_same_confirmation_twice_is_one_with_one_answer()
    {
        var (driver, id) = await EndedAsync();
        var key = Guid.NewGuid();

        // F-09/AC-4.
        var (first, second) = (await ConfirmAsync(driver, id, "380", key: key), await ConfirmAsync(driver, id, "380", key: key));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, first.Text), (first.Status, second.Status, second.Text));
        Assert.Single(await PaymentsAsync(id, _host.Clock.GetUtcNow()));
        Assert.Equal("422 common.idempotency_key_reused", AppUser.Short(await ConfirmAsync(driver, id, "379", "سبب", key: key)));
        Assert.Equal("409 trips.invalid_transition", AppUser.Short(await ConfirmAsync(driver, id, "380")));
        Assert.Equal("400 common.idempotency_key_required", AppUser.Short(await StepAsync(driver, id, "cash-payment")));
    }

    [Fact]
    public async Task Only_the_driver_of_the_trip_confirms()
    {
        var rider = await _host.RiderAsync();
        var (driver, id) = await EndedAsync(rider);

        // F-09/AC-6. The path belongs to drivers.
        Assert.Equal("404 common.not_found", AppUser.Short(await ConfirmAsync(rider, id, "380")));
        Assert.Equal("404 common.not_found", AppUser.Short(await ConfirmAsync(await _host.DriverAsync(), id, "380")));
        Assert.Equal("200", AppUser.Short(await ConfirmAsync(driver, id, "380")));
    }

    [Fact]
    public async Task Cash_is_confirmed_only_after_the_ride()
    {
        var driver = await _host.DriverAsync();
        var (account, id) = (await _host.AccountOfAsync(driver), await _host.SearchAsync(await _host.RiderAsync()));

        foreach (var state in (TripState[])[TripState.Accepted, TripState.Arrived, TripState.InProgress])
        {
            await _host.MoveAsync(id, state, account);
            Assert.Equal((state, "409 trips.invalid_transition"), (state, AppUser.Short(await ConfirmAsync(driver, id, "380"))));
        }
    }

    [Fact]
    public async Task An_event_that_comes_twice_makes_one_payment()
    {
        var (driver, id) = await EndedAsync();
        Assert.Equal("200", AppUser.Short(await ConfirmAsync(driver, id, "380")));
        var before = Assert.Single(await PaymentsAsync(id, _host.Clock.GetUtcNow()));

        // The dispatcher forgets that it delivered the event, as when it stops before it notes that.
        var sent = await _host.QueryAsync<Guid>(
            $"""
            UPDATE trips.outbox_events SET handled_at = NULL, completed_handlers = ARRAY[]::text[], next_attempt_at = occurred_at
            WHERE ordering_key = '{id}' AND type = 'trips.trip.completed.v1' RETURNING id
            """);
        await EventHost.WaitUntilAsync(async () => Assert.Single(await _host.QueryAsync<bool>(
            $"SELECT handled_at IS NOT NULL FROM trips.outbox_events WHERE id = '{Assert.Single(sent)}'")));

        Assert.Equal([before], await PaymentsAsync(id, _host.Clock.GetUtcNow()));
    }

    [Fact]
    public async Task The_database_refuses_every_change_of_a_payment()
    {
        var (driver, id) = await EndedAsync();
        Assert.Equal("200", AppUser.Short(await ConfirmAsync(driver, id, "380")));
        Assert.Single(await PaymentsAsync(id, _host.Clock.GetUtcNow()));

        await AssertRefusedAsync();
        // The application owns the table, so it could take the rights back. The trigger still refuses.
        await _host.QueryAsync<int>("GRANT UPDATE, DELETE, TRUNCATE ON payments.payments TO CURRENT_USER; SELECT 1");
        await AssertRefusedAsync();

        async Task AssertRefusedAsync()
        {
            foreach (var sql in (string[])["UPDATE payments.payments SET received_amount = 1", "DELETE FROM payments.payments", "TRUNCATE payments.payments"])
            {
                var refusal = await Assert.ThrowsAsync<PostgresException>(() => _host.QueryAsync<int>(sql));
                Assert.Equal((sql, PostgresErrorCodes.InsufficientPrivilege), (sql, refusal.SqlState));
            }
        }
    }

    private static Task<Answer> ConfirmAsync(AppUser user, Guid trip, string amount, string? reason = null, string currency = "SYP", Guid? key = null) =>
        user.PostOnceAsync(
            $"{Address}/{trip}/cash-payment", key ?? Guid.NewGuid(), new { received = new { amount, currency }, lowerAmountReason = reason });

    /// <summary>A trip whose ride is over, with its driver. The fare is 380.</summary>
    private async Task<(AppUser Driver, Guid Trip)> EndedAsync(AppUser? rider = null)
    {
        var driver = await _host.DriverAsync();
        var id = await _host.SearchAsync(rider ?? await _host.RiderAsync());
        await _host.MoveAsync(id, TripState.AwaitingPayment, await _host.AccountOfAsync(driver));
        return (driver, id);
    }

    /// <summary>The payments of a trip, with whether the moment is the given one. The event makes them, so it waits for the first.</summary>
    private async Task<List<string>> PaymentsAsync(Guid trip, DateTimeOffset confirmed)
    {
        List<string> payments = [];
        await EventHost.WaitUntilAsync(async () =>
        {
            payments = await _host.QueryAsync<string>(
                $"""
                SELECT concat_ws(' ', trip_id, rider_id, driver_id, method, status, due_amount, received_amount, uncollected_amount, currency,
                    confirmed_by_kind, confirmed_by_id, confirmed_at = '{confirmed:O}')
                FROM payments.payments WHERE trip_id = '{trip}'
                """);
            return payments.Count > 0;
        });
        return payments;
    }

    private Task<List<string>> LowerAmountReasonsAsync(Guid trip) => _host.QueryAsync<string>(
        $"SELECT coalesce(lower_amount_reason, '-') FROM trips.trip_events WHERE trip_id = '{trip}' AND step = 'Complete'");
}
