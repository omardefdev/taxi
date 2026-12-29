using Npgsql;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-20-n: the invoices are counted from 1 on, one by one, whatever happens to a completion (F-10/BR-6). The class has a
/// database of its own, and one test, because a number never goes away.
/// </summary>
public sealed class InvoiceNumberTests(IdentityServer server) : IClassFixture<IdentityServer>, IAsyncLifetime
{
    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _host = await StartAsync(server);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task The_numbers_have_no_gap()
    {
        var driver = await _host.DriverAsync();
        var first = await UnpaidAsync(driver);

        // A refused amount takes none.
        Assert.Equal("400 common.validation_failed", AppUser.Short(await PayAsync(driver, first, "9000")));
        Assert.Equal("400 common.validation_failed", AppUser.Short(await PayAsync(driver, first, "1")));

        // A completion that fails after its number was given takes it back.
        await _host.QueryAsync<int>("ALTER TABLE trips.outbox_events ADD CONSTRAINT no_news CHECK (type <> 'trips.trip.completed.v1') NOT VALID; SELECT 1");
        Assert.Equal("500 common.unexpected_error", AppUser.Short(await PayAsync(driver, first)));
        await _host.QueryAsync<int>("ALTER TABLE trips.outbox_events DROP CONSTRAINT no_news; SELECT 1");
        Assert.Equal(TripState.AwaitingPayment, (await TripRows.ReadAsync(_host.Host, first)).State);

        // One request that comes three times, and twice of them at one moment, has one number and one answer.
        var key = Guid.NewGuid();
        var answers = await Task.WhenAll(PayAsync(driver, first, key: key), PayAsync(driver, first, key: key));
        Assert.Equal(answers[0].Text, answers[1].Text);
        Assert.Equal(answers[0].Text, (await PayAsync(driver, first, key: key)).Text);
        Assert.Equal("1", answers[0].Member("invoiceNumber"));

        // A note of the server comes between the reading and the change, so the step is tried again.
        var second = await UnpaidAsync(driver);
        await MeetNoteAsync(second, () => PayAsync(driver, second));
        Assert.Equal(2, (await TripRows.ReadAsync(_host.Host, second)).InvoiceNumber);

        // F-10/AC-7: 100 trips at one moment, each through the path of its driver.
        var waiting = new List<(AppUser Driver, Guid Trip)>();
        for (var count = 0; count < 100; count++)
        {
            var next = await _host.DriverAsync();
            waiting.Add((next, await UnpaidAsync(next)));
        }

        var paid = await Task.WhenAll(waiting.Select(one => PayAsync(one.Driver, one.Trip)));

        Assert.All(paid, answer => Assert.Equal("200", AppUser.Short(answer)));
        Assert.Equal(
            Enumerable.Range(1, 102).Select(number => (long)number),
            await _host.QueryAsync<long>("SELECT invoice_number FROM trips.trips WHERE invoice_number IS NOT NULL ORDER BY 1"));
        Assert.Equal(
            Enumerable.Range(3, 100).Select(number => (long)number),
            paid.Select(answer => answer.Json.GetProperty("invoiceNumber").GetInt64()).Order());
    }

    private async Task<Guid> UnpaidAsync(AppUser driver)
    {
        var id = await TripRows.SearchAsync(_host.Host, _host.Clock.GetUtcNow());
        await _host.MoveAsync(id, TripState.AwaitingPayment, await _host.AccountOfAsync(driver));
        return id;
    }

    private static Task<Answer> PayAsync(AppUser driver, Guid trip, string amount = "380", Guid? key = null) => driver.PostOnceAsync(
        $"{Address}/{trip}/cash-payment", key ?? Guid.NewGuid(), new { received = new { amount, currency = "SYP" } });

    /// <summary>Holds the trip until the payment waits for it, and lets the note of a late payment go first.</summary>
    private async Task MeetNoteAsync(Guid trip, Func<Task<Answer>> pay)
    {
        await using var connection = await DatabasePools.Of(server.Connection).OpenConnectionAsync(Cancellation);
        await using var holder = await connection.BeginTransactionAsync(Cancellation);
        await RunAsync($"UPDATE trips.trips SET payment_attention_at = now(), row_version = row_version + 1 WHERE id = '{trip}'");
        var paid = pay();
        await RunAsync(Races.Until(1));
        await holder.CommitAsync(Cancellation);
        Assert.Equal("200", AppUser.Short(await paid));

        async Task RunAsync(string sql)
        {
            await using var command = new NpgsqlCommand(sql, connection, holder);
            await command.ExecuteNonQueryAsync(Cancellation);
        }
    }
}
