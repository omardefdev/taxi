using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-20-m: the invoice of a completed trip (F-10.2, PLAN-20 section 3.8). Nobody hands an event over here, and so neither
/// does the server that the tests of the class share.
/// </summary>
public sealed class InvoiceTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private static readonly string[] Parts = ["flagFall", "distance", "time", "minimum", "rounding"];

    private TripHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() =>
        _host = await StartAsync(fixture.Apps, builder => builder.ConfigureServices(services => services.Configure(EventHost.NoDelivery)));

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>F-10/AC-5.</summary>
    [Fact]
    public async Task The_invoice_says_what_the_trip_was_and_its_parts_add_up()
    {
        var (person, chauffeur, id) = await PaidAsync(TripRows.Fare, "380");

        var invoice = await person.AskAsync($"{Address}/{id}/invoice");

        var trip = await TripRows.ReadAsync(_host.Host, id);
        Assert.Equal("200", AppUser.Short(invoice));
        Assert.Equal(
            [
                "distance", "distanceMetres", "driverFirstName", "dropoff", "durationSeconds", "flagFall", "issuedAt", "minimum", "number", "paymentMethod",
                "pickup", "plate", "received", "rounding", "time", "total", "tripNumber",
            ],
            invoice.Json.EnumerateObject().Select(member => member.Name).Order(StringComparer.Ordinal));
        Assert.Equal(
            (trip.InvoiceNumber!.Value.ToString(CultureInfo.InvariantCulture), trip.Number.ToString(CultureInfo.InvariantCulture), "أحمد", "123456"),
            (invoice.Member("number"), invoice.Member("tripNumber"), invoice.Member("driverFirstName"), invoice.Member("plate")));
        Assert.Equal(trip.CompletedAt, invoice.Json.GetProperty("issuedAt").GetDateTimeOffset());
        Assert.Equal(
            ("""{"lat":33.05,"lng":36.05}""", """{"lat":33.25,"lng":36.05}""", "10000", "0", "Cash"),
            (invoice.Member("pickup"), invoice.Member("dropoff"), invoice.Member("distanceMetres"), invoice.Member("durationSeconds"), invoice.Member("paymentMethod")));
        Assert.Equal([100m, 200m, 80m, 0m, 0m], Parts.Select(part => Amount(invoice, part)));
        Assert.Equal((380m, 380m, 380m), (Parts.Sum(part => Amount(invoice, part)), Amount(invoice, "total"), Amount(invoice, "received")));
        // The module Payments has not heard of it yet, and the invoice waits for nobody.
        Assert.Equal([0L], await _host.QueryAsync<long>($"SELECT count(*) FROM payments.payments WHERE trip_id = '{id}'"));

        // Both parties get the same one, in both languages.
        (person.Language, chauffeur.Language) = ("en", "en");
        Assert.Equal(invoice.Text, (await person.AskAsync($"{Address}/{id}/invoice")).Text);
        Assert.Equal(invoice.Text, (await chauffeur.AskAsync($"{Address}/{id}/invoice")).Text);
    }

    [Fact]
    public async Task A_rounding_below_zero_and_a_lower_amount_stand_in_it()
    {
        var fare = new Fare
        {
            Total = new(380, "SYP"),
            FlagFall = new(100, "SYP"),
            Distance = new(203.4m, "SYP"),
            Time = new(20, "SYP"),
            Minimum = new(60, "SYP"),
            Rounding = new(-3.4m, "SYP"),
        };
        var (person, _, id) = await PaidAsync(fare, "350", "كان معه أقل");

        var invoice = await person.AskAsync($"{Address}/{id}/invoice");

        Assert.Equal((-3.4m, 380m, 380m, 350m), (Amount(invoice, "rounding"), Parts.Sum(part => Amount(invoice, part)), Amount(invoice, "total"), Amount(invoice, "received")));
        Assert.DoesNotContain("كان", invoice.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_trip_that_staff_completed_has_one_too()
    {
        var staff = CatalogCalls.StaffWith([.. RoleTable.Of("OperationsSupervisor")]);
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, TripState.AwaitingPayment, await _host.AccountOfAsync(chauffeur));

        await _host.CallAsync<IStaffTrips>(trips => trips.ConfirmCashAsync(staff, id, new(new(380, "SYP")), "هاتف السائق معطل", Cancellation));

        var invoice = await person.AskAsync($"{Address}/{id}/invoice");
        Assert.Equal((await TripRows.ReadAsync(_host.Host, id)).InvoiceNumber, invoice.Json.GetProperty("number").GetInt64());
        Assert.DoesNotContain(staff.AccountId!.Value.ToString(), invoice.Text, StringComparison.Ordinal);
        Assert.Equal(invoice.Text, (await chauffeur.AskAsync($"{Address}/{id}/invoice")).Text);
    }

    /// <summary>F-10/AC-6, for every state that is not completed.</summary>
    [Theory]
    [InlineData(TripState.Searching)]
    [InlineData(TripState.Accepted)]
    [InlineData(TripState.Arrived)]
    [InlineData(TripState.InProgress)]
    [InlineData(TripState.AwaitingPayment)]
    [InlineData(TripState.NoDriverFound)]
    [InlineData(TripState.Cancelled)]
    public async Task A_trip_in_another_state_has_none(TripState state)
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var id = await _host.SearchAsync(person);
        await _host.MoveAsync(id, state, await _host.AccountOfAsync(chauffeur));

        Assert.Equal("404 common.not_found", await person.TryAsync($"{Address}/{id}/invoice"));
        Assert.Equal("404 common.not_found", await chauffeur.TryAsync($"{Address}/{id}/invoice"));
    }

    [Fact]
    public async Task Nobody_else_finds_an_invoice()
    {
        var (person, _, id) = await PaidAsync(TripRows.Fare, "380");
        foreach (var stranger in new[] { await _host.RiderAsync(), await _host.DriverAsync() })
        {
            Assert.Equal("404 common.not_found", await stranger.TryAsync($"{Address}/{id}/invoice"));
        }

        Assert.Equal("404 common.not_found", await person.TryAsync($"{Address}/{Guid.NewGuid()}/invoice"));
        Assert.Equal("401 identity.session_expired", await _host.Catalog.Stranger().TryAsync($"{Address}/{id}/invoice"));
    }

    private static decimal Amount(Answer invoice, string part) =>
        decimal.Parse(invoice.Json.GetProperty(part).GetProperty("amount").GetString()!, CultureInfo.InvariantCulture);

    /// <summary>A trip with this fare, whose driver confirms the cash through the path.</summary>
    private async Task<(AppUser Rider, AppUser Driver, Guid Trip)> PaidAsync(Fare fare, string received, string? reason = null)
    {
        var (person, chauffeur) = (await _host.RiderAsync(), await _host.DriverAsync());
        var (id, driver) = (await _host.SearchAsync(person), await _host.AccountOfAsync(chauffeur));
        await _host.MoveAsync(id, TripState.InProgress, driver);
        await TripRows.TakeAsync(_host.Host, id, TripRows.End(TripActor.Driver(driver), _host.Clock.GetUtcNow(), fare));
        var paid = await chauffeur.PostOnceAsync(
            $"{Address}/{id}/cash-payment", Guid.NewGuid(), new { received = new { amount = received, currency = "SYP" }, lowerAmountReason = reason });
        Assert.True(paid.Status == System.Net.HttpStatusCode.OK, paid.Text);
        return (person, chauffeur, id);
    }
}
