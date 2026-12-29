using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Infrastructure;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-16-u and AC-20-u: after a whole trip with its rating, a locked code, cancellations, acts of staff and every kind of
/// refusal, no place, no part of a line, no code, no name, no plate and no comment of a trip is in the log at its finest
/// level, in an event, in a message of the channel, in the audit log or in the answer of an error. The text of a rider and
/// of a driver is in none of them either, and the reason of staff is in the audit log alone. AC-20-l: nothing that the
/// driver gets has a code.
/// </summary>
public sealed class TripLeakTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string RightCode = "730582";
    private const string WrongCode = "730591";
    private const string LockedCode = "730564";
    private const string NewCode = "730577";
    private const string RiderName = "Zqlayla راكبة";
    private const string DriverName = "Zqsamer سائق";
    private const string Comment = "zqcomment سيارة زقزوق";
    private const string RiderText = "zqrider نص الراكب";
    private const string DriverText = "zqdriver نص السائق";
    private const string StaffText = "zqstaff سبب الإدارة";

    private static readonly GeoPoint Pickup = new(33.057483, 36.061357);
    private static readonly GeoPoint Dropoff = new(33.217483, 36.081357);
    private static readonly GeoPoint Far = new(33.063947, 36.067913);
    private static readonly GeoPoint Near = new(33.057561, 36.061729);

    /// <summary>
    /// A log could round a number, so the last digit is left out. A shorter part would also be in the number of
    /// milliseconds that a request took.
    /// </summary>
    private static readonly string[] Places =
        ["33.05748", "36.06135", "33.21748", "36.08135", "33.06394", "36.06791", "33.05756", "36.06172", "uxi|", "qaqedA"];

    private static readonly string[] Codes = [RightCode, WrongCode, LockedCode, NewCode];
    private static readonly string[] Parties =
        ["zqrider", "zqdriver", "نص الراكب", "نص السائق", "zqlayla", "راكبة", "zqsamer", "سائق ", "zqcomment", "زقزوق"];

    private static readonly string[] Staff = ["zqstaff", "سبب الإدارة"];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task No_place_no_code_and_no_text_of_a_trip_is_where_it_does_not_belong()
    {
        // The SMS of a code goes out too, as on a server.
        await using var host = await StartAsync(
            server,
            builder => builder.ConfigureServices(services => services.Configure<CodeMessageOptions>(messages => messages.IsOn = true)),
            listening => listening.UseKestrel(0));
        await host.SetAsync("cfg.trip.code_length", "6");
        host.Digits.Next(RightCode);
        var (rider, driver, stranger) = (await host.RiderAsync(), await host.DriverAsync(), await host.RiderAsync());
        var (account, vehicle) = (await host.AccountOfAsync(driver), await host.AddVehicleAsync());
        var staff = CatalogCalls.StaffWith([.. RoleTable.Of("OperationsSupervisor")]);
        var (refusals, driverReads) = (new List<string>(), new List<string>());
        Assert.Equal(HttpStatusCode.OK, (await rider.PatchAsync("/rider/profile", new { name = RiderName })).Status);
        await host.QueryAsync<int>($"UPDATE identity.drivers SET name = '{DriverName}' WHERE id = '{account}' RETURNING 1");
        var plate = Assert.Single(await host.QueryAsync<string>($"SELECT plate FROM catalog.vehicles WHERE id = '{vehicle}'"));

        var whole = await WholeTripAsync();
        await LockedTripAsync();
        await CancelledTripsAsync();
        await HelpedTripAsync();
        await LateRatingAsync(whole);
        await EventHost.WaitUntilAsync(async () =>
            Assert.Single(await host.QueryAsync<long>(
                """
                SELECT (SELECT count(*) FROM trips.outbox_events WHERE handled_at IS NULL) + (SELECT count(*) FROM messaging.outbox_events WHERE handled_at IS NULL)
                    + (SELECT count(*) FROM trips.trip_codes WHERE sms IN ('Waiting', 'Sending'))
                """)) == 0);
        driverReads.Add((await driver.AskAsync("/driver/notifications")).Text);
        driverReads.Add((await driver.AskAsync(Address)).Text);

        var lines = host.Catalog.Maps.Log.Lines;
        var events = await host.QueryAsync<string>("SELECT body::text FROM trips.outbox_events WHERE type <> 'trips.audit.recorded.v1'");
        var entries = await host.QueryAsync<string>("SELECT entry::text FROM support.audit_entries AS entry WHERE action LIKE 'trips.%'");
        var messages = await host.QueryAsync<string>("SELECT body::text FROM messaging.outbox_events");
        var kept = await host.QueryAsync<string>("SELECT body FROM trips.kept_answers");
        Assert.Equal((42, 6), (refusals.Count, entries.Count));
        Assert.True(events.Count > 30, "There are not enough events to read.");
        Assert.Contains(lines, line => line.Contains("INSERT INTO trips.trips", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("INSERT INTO payments.payments", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("INSERT INTO trips.ratings", StringComparison.Ordinal));
        Assert.Contains(events, message => message.Contains("TripCodeRenewed", StringComparison.Ordinal));
        foreach (var (name, texts) in ((string, IReadOnlyList<string>)[])[("log", lines), ("events", events), ("messages", messages), ("errors", refusals)])
        {
            AssertNone(name, texts, [.. Places, .. Parties, .. Staff, plate]);
        }

        AssertNone("audit log", entries, [.. Places, .. Parties, plate]);
        AssertNone("kept answers", kept, ["zqcomment", "زقزوق", .. Staff]);
        AssertNone("what the driver reads", driverReads, ["zqcomment", "زقزوق", "zqsamer", "stars"]);
        foreach (var (name, texts) in ((string, IReadOnlyList<string>)[])
            [
                ("log", lines), ("events", events), ("messages", messages), ("errors", refusals), ("audit log", entries), ("kept answers", kept),
                ("what the driver reads", driverReads),
            ])
        {
            Assert.All(Codes, code => Assert.False(texts.Any(text => ChosenDigits.Says(text, code)), $"{name}: {code}"));
        }

        // No column of the whole database has a code, and only its own row has the comment.
        foreach (var code in Codes)
        {
            Assert.Empty(await ColumnsAsync(ChosenDigits.PatternOf(code)));
        }

        Assert.Equal(["trips.ratings.comment"], await ColumnsAsync("zqcomment"));
        Assert.Equal(["identity.riders.name", "trips.kept_answers.body"], await ColumnsAsync("Zqlayla"));

        // The search sees what is there: the rider got the codes, and the tables have what the others must not have.
        Assert.All(
            (string[])[RightCode, LockedCode, NewCode],
            code => Assert.Single(rider.Messages(), text => ChosenDigits.Says(text, code) && text.Contains(plate, StringComparison.Ordinal)));
        Assert.Equal(4, entries.Count(entry => entry.Contains(StaffText, StringComparison.Ordinal)));
        Assert.Contains(FormattableString.Invariant($"POINT({Pickup.Lng} {Pickup.Lat})"), await host.QueryAsync<string>("SELECT ST_AsText(pickup) FROM trips.trips"));
        var reasons = await host.QueryAsync<string>("SELECT concat_ws(' ', reason_text, lower_amount_reason) FROM trips.trip_events");
        Assert.All((string[])[RiderText, DriverText, StaffText], text => Assert.Contains(reasons, row => row.Contains(text, StringComparison.Ordinal)));

        async Task<Guid> WholeTripAsync()
        {
            var estimate = await EstimateAsync();
            await RefusedAsync("400 common.validation_failed", rider.PostOnceAsync(
                Address, Guid.NewGuid(), new { estimateId = "33.057483,36.061357", paymentMethod = RiderText }));
            await RefusedAsync("400 common.idempotency_key_required", rider.PostAsync(Address, new { estimateId = estimate, paymentMethod = "Cash", RiderText }));
            var key = Guid.NewGuid();
            var requested = await RequestAsync(rider, estimate, key);
            var id = requested.Json.GetProperty("id").GetGuid();
            await RefusedAsync("422 common.idempotency_key_reused", RequestAsync(rider, Guid.NewGuid(), key));
            await RefusedAsync("409 trips.active_trip_exists", RequestAsync(rider, await EstimateAsync()));
            await RefusedAsync("404 common.not_found", stranger.AskAsync($"{Address}/{id}"));
            Assert.Equal(AcceptOutcome.Done, await host.AcceptAsync(id, account, vehicle));
            Assert.Equal(RightCode, (await rider.AskAsync($"{Address}/{id}")).Member("code"));
            await DriverReadsAsync(id);
            await RefusedByStaffAsync("common.permission_denied", trips => trips.OpenCodeAsync(CatalogCalls.Without(Permissions.Trips.TripCodeView), id, Cancellation));

            await RefusedAsync("409 trips.not_at_pickup", StepAsync(driver, id, "arrive"));
            await host.SendPlaceAsync(driver, Far);
            await RefusedAsync("409 trips.not_at_pickup", StepAsync(driver, id, "arrive"));
            host.Clock.Advance(TimeSpan.FromSeconds(1));
            await host.SendPlaceAsync(driver, Near);
            await DoneAsync(StepAsync(driver, id, "arrive"));
            await DriverReadsAsync(id);

            await RefusedAsync("422 trips.code_wrong", StepAsync(driver, id, "start", new { code = WrongCode }));
            await RefusedAsync("404 common.not_found", StepAsync(stranger, id, "start", new { code = RightCode }));
            await RefusedAsync("400 common.validation_failed", StepAsync(driver, id, "start", new { code = new[] { RightCode } }));
            await DoneAsync(StepAsync(driver, id, "start", new { code = RightCode }));
            await RefusedAsync("409 trips.invalid_transition", StepAsync(driver, id, "start", new { code = RightCode }));
            await RefusedByStaffAsync("trips.invalid_transition", trips => trips.RenewCodeAsync(staff, id, Cancellation));
            await DoneAsync(StepAsync(driver, id, "end"));
            await RefusedAsync("409 trips.invalid_transition", StepAsync(rider, id, "rating", new { stars = 5, comment = Comment }));
            await RefusedAsync("404 common.not_found", rider.AskAsync($"{Address}/{id}/invoice"));

            await RefusedAsync("400 common.validation_failed", ConfirmAsync(id, "1", null));
            await RefusedAsync("400 common.validation_failed", ConfirmAsync(id, "1", TooLong(DriverText)));
            await RefusedAsync("400 common.validation_failed", ConfirmAsync(id, "33.057483", DriverText));
            await DoneAsync(ConfirmAsync(id, "1", DriverText));
            await RefusedAsync("409 trips.invalid_transition", ConfirmAsync(id, "1", DriverText));

            var good = new { criterion = "SafeDriving", isGood = true };
            await RefusedAsync("404 common.not_found", StepAsync(driver, id, "rating", new { stars = 5, comment = Comment }));
            await RefusedAsync("404 common.not_found", StepAsync(stranger, id, "rating", new { stars = 5, comment = Comment }));
            await RefusedAsync("400 common.validation_failed", StepAsync(rider, id, "rating", new { stars = Comment, comment = Comment }));
            await RefusedAsync("400 common.validation_failed", StepAsync(rider, id, "rating", new { stars = 5, comment = Comment.PadRight(501, 'x') }));
            await RefusedAsync("400 common.validation_failed", StepAsync(rider, id, "rating", new { stars = 5, comment = Comment, criteria = new[] { good, good } }));
            await DoneAsync(StepAsync(rider, id, "rating", new { stars = 4, comment = Comment, criteria = new[] { good } }));
            await RefusedAsync("409 trips.already_rated", StepAsync(rider, id, "rating", new { stars = 4, comment = Comment }));
            await RefusedAsync("404 common.not_found", stranger.AskAsync($"{Address}/{id}/invoice"));
            await RefusedAsync("400 common.validation_failed", rider.AskAsync($"{Address}?cursor=33.057483"));
            await DoneAsync(rider.AskAsync($"{Address}/{id}/invoice"));
            await DoneAsync(rider.AskAsync(Address));
            driverReads.Add((await driver.AskAsync($"{Address}/{id}/invoice")).Text.Replace("Zqsamer", "", StringComparison.Ordinal));
            await DriverReadsAsync(id);
            return id;
        }

        async Task LockedTripAsync()
        {
            // Every attempt goes, staff open the code and issue a new one, and the ride begins.
            host.Digits.Next(LockedCode, NewCode);
            var id = (await RequestAsync(rider, await EstimateAsync())).Json.GetProperty("id").GetGuid();
            await host.AcceptAsync(id, account, vehicle);
            host.Clock.Advance(TimeSpan.FromSeconds(1));
            await host.SendPlaceAsync(driver, Near);
            await DoneAsync(StepAsync(driver, id, "arrive"));
            for (var attempt = 0; attempt < 5; attempt++)
            {
                await RefusedAsync("422 trips.code_wrong", StepAsync(driver, id, "start", new { code = WrongCode }));
            }

            await RefusedAsync("409 trips.code_locked", StepAsync(driver, id, "start", new { code = LockedCode }));
            await DriverReadsAsync(id);
            await RefusedByStaffAsync("", trips => trips.OpenCodeAsync(staff, id, Cancellation));
            await EventHost.WaitUntilAsync(async () =>
                Assert.Single(await host.QueryAsync<long>($"SELECT count(*) FROM trips.trip_codes WHERE trip_id = '{id}' AND sms = 'Taken'")) == 1);
            await RefusedByStaffAsync("", trips => trips.RenewCodeAsync(staff, id, Cancellation));
            await RefusedAsync("422 trips.code_wrong", StepAsync(driver, id, "start", new { code = LockedCode }));
            await EventHost.WaitUntilAsync(async () =>
                Assert.Single(await host.QueryAsync<long>($"SELECT count(*) FROM trips.trip_codes WHERE trip_id = '{id}' AND sms = 'Taken'")) == 2);
            await DoneAsync(StepAsync(driver, id, "start", new { code = NewCode }));
            await host.MoveAsync(id, TripState.Completed, account);
        }

        async Task LateRatingAsync(Guid rated)
        {
            var id = (await host.QueryAsync<Guid>($"SELECT id FROM trips.trips WHERE state = 'Completed' AND id <> '{rated}'"))[0];
            await host.AdvanceAsync(TimeSpan.FromHours(73), rider, driver);
            await RefusedAsync("409 trips.rating_closed", StepAsync(rider, id, "rating", new { stars = 4, comment = Comment }));
        }

        async Task DriverReadsAsync(Guid id)
        {
            foreach (var path in (string[])[$"{Address}/{id}", $"{Address}/current"])
            {
                driverReads.Add((await driver.AskAsync(path)).Text);
            }
        }

        async Task<List<string>> ColumnsAsync(string pattern)
        {
            var found = new List<string>();
            foreach (var table in await host.QueryAsync<string>(
                "SELECT concat(schemaname, '.', tablename) FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema', 'public')"))
            {
                found.AddRange(await host.QueryAsync<string>(
                    $"SELECT DISTINCT concat('{table}.', field.key) FROM {table} AS row, jsonb_each_text(to_jsonb(row)) AS field WHERE field.value ~ '{pattern}'"));
            }

            return [.. found.Order(StringComparer.Ordinal)];
        }

        async Task CancelledTripsAsync()
        {
            var id = (await RequestAsync(rider, await EstimateAsync())).Json.GetProperty("id").GetGuid();
            await host.AcceptAsync(id, account, vehicle);
            await RefusedAsync("400 common.validation_failed", StepAsync(driver, id, "cancel", new { reason = "driver_other", text = TooLong(DriverText) }));
            Assert.Equal("204", AppUser.Short(await StepAsync(driver, id, "cancel", new { reason = "driver_other", text = DriverText })));
            await RefusedAsync("400 common.validation_failed", StepAsync(rider, id, "cancel", new { reason = RiderText, text = RiderText }));
            await RefusedAsync("400 common.validation_failed", StepAsync(rider, id, "cancel", new { reason = "rider_other", text = TooLong(RiderText) }));
            Assert.Equal("204", AppUser.Short(await StepAsync(rider, id, "cancel", new { reason = "rider_other", text = RiderText })));
            await RefusedAsync("409 trips.invalid_transition", StepAsync(rider, id, "cancel", new { reason = "rider_other", text = RiderText }));

            id = (await RequestAsync(rider, await EstimateAsync())).Json.GetProperty("id").GetGuid();
            await RefusedByStaffAsync("text: out_of_range", trips => trips.CancelAsync(staff, id, CancellationReason.AdminOther, TooLong(StaffText), Cancellation));
            await RefusedByStaffAsync("", trips => trips.CancelAsync(staff, id, CancellationReason.AdminOther, StaffText, Cancellation));
            await RefusedByStaffAsync(
                "trips.invalid_transition", trips => trips.CancelAsync(staff, id, CancellationReason.AdminOther, StaffText, Cancellation));
        }

        async Task HelpedTripAsync()
        {
            // The way of the help: staff end the ride and confirm a lower amount, each with a reason.
            var id = (await RequestAsync(rider, await EstimateAsync())).Json.GetProperty("id").GetGuid();
            await host.MoveAsync(id, TripState.InProgress, account);
            await RefusedByStaffAsync("reason: out_of_range", trips => trips.EndAsync(staff, id, TooLong(StaffText), Cancellation));
            await RefusedByStaffAsync("", trips => trips.EndAsync(staff, id, StaffText, Cancellation));
            await RefusedByStaffAsync("", trips => trips.ConfirmCashAsync(staff, id, new(new(1, "SYP"), StaffText), StaffText, Cancellation));
            id = (await RequestAsync(rider, await EstimateAsync())).Json.GetProperty("id").GetGuid();
            await RefusedByStaffAsync("", trips => trips.CancelAsync(staff, id, CancellationReason.AdminOther, StaffText, Cancellation));
        }

        async Task<Guid> EstimateAsync() => Assert.Single(await EstimateHost.EstimateAsync(rider, Pickup, Dropoff)).Id;

        async Task DoneAsync(Task<Answer> step)
        {
            var answer = await step;
            Assert.True(answer.Status == HttpStatusCode.OK, answer.Text);
        }

        async Task RefusedAsync(string expected, Task<Answer> step)
        {
            var answer = await step;
            Assert.Equal(expected, AppUser.Short(answer));
            refusals.Add(answer.Text);
        }

        async Task RefusedByStaffAsync(string expected, Func<IStaffTrips, Task> act)
        {
            var failure = await Record.ExceptionAsync(() => host.CallAsync(act));
            Assert.Equal(expected, await CatalogCalls.RefusalAsync(() => failure is null ? Task.CompletedTask : Task.FromException(failure)));
            if (failure is not null)
            {
                refusals.Add(failure.ToString());
            }
        }

        Task<Answer> ConfirmAsync(Guid id, string amount, string? reason) => driver.PostOnceAsync(
            $"{Address}/{id}/cash-payment", Guid.NewGuid(), new { received = new { amount, currency = "SYP" }, lowerAmountReason = reason });
    }

    /// <summary>A text that no field takes.</summary>
    private static string TooLong(string text) => text.PadRight(201, 'x');

    /// <summary>The output of a test is a log too, so it names the planted part and not the text around it.</summary>
    private static void AssertNone(string name, IReadOnlyList<string> texts, IReadOnlyList<string> parts) =>
        Assert.All(parts, part => Assert.False(
            texts.Any(text => text.Contains(part, StringComparison.OrdinalIgnoreCase)), $"{name}: {part}"));
}
