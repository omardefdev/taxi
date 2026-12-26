using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Panel;

namespace Taxi.IntegrationTests.Panel;

/// <summary>
/// AC-14-u and AC-15-t: after every form of a record, sent once with success and once with each kind of
/// refusal, no name, no plate, no mark, no corner, no place, no amount, no reference and no text of a filter is
/// in a line of the log, at its finest level. The database has them, so the search knows what to look for.
/// </summary>
public sealed class RecordLeakTests(PanelServer server) : IClassFixture<PanelServer>
{
    /// <summary>
    /// Parts that nothing else has. A log could round a number or cut a text, so the first signs are enough. A
    /// number without a point has nine digits: a short one stands in one of the hundreds of trace identifiers by chance.
    /// </summary>
    private static readonly string[] Planted =
    [
        "زنوبيا", "Zenobia", "تدمرية", "Palmyrene", "قلعة", "Citadel", "ميزوبو", "Mesopot", "بئرية", "Wellside",
        "ZQX", "904172653", "Brandmark", "34.8712", "36.9184", "35.4719", "38.6627", "91.8712", "184.33", "زبرجد", "Peridot",
        "73519.25", "٧٣٥١٩٫٢٥", "81463.75", "2031-08-17", "Malachite", "ملكيت", "Turquoise",
    ];

    private static readonly string Corners = Lines("34.871211, 36.918411", "34.871211, 36.958411", "34.901211, 36.958411");

    private Browser _browser = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task After_every_form_with_success_and_with_a_refusal_nothing_of_what_was_typed_is_in_the_log()
    {
        var log = new CapturedLog();
        await using var host = server.Staff.Start(log.AddTo);
        using var browser = _browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"), host);

        var service = await FormAsync(
            PanelRoutes.ServiceTypes,
            wrong: [("nameArabic", "زنوبيا"), ("nameEnglish", "Zenobia"), ("capacity", "904172653")],
            right: [("capacity", "4"), ("order", "1")]);
        var type = await FormAsync(
            PanelRoutes.VehicleTypes,
            wrong: [("nameArabic", "تدمرية"), ("nameEnglish", "Palmyrene"), ("seats", "Brandmark")],
            right: [("seats", "4")]);
        await FormAsync(
            PanelRoutes.Vehicles,
            wrong: [("plate", "ZQX 904172653"), ("mark", "Brandmark 904172653"), ("vehicleType", "Brandmark")],
            right: [("vehicleType", type), ("serviceType", service), ("colour", "White")]);
        await FormAsync(
            PanelRoutes.Zones,
            wrong: [("nameArabic", "قلعة"), ("nameEnglish", "Citadel"), ("corners", Lines(Corners, "91.871211, 36.918411"))],
            right: [("corners", Corners)]);
        await FormAsync(
            PanelRoutes.Places,
            wrong: [("nameArabic", "ميزوبو"), ("nameEnglish", "Mesopot"), ("lat", "35.471911"), ("lng", "184.331")],
            right: [("lng", "38.662711")]);
        await FareRulesAsync(service);

        // The refusals that a service gives after the form is read.
        await RefusedAsync(PanelRoutes.ServiceTypes, 409, ("nameArabic", "زنوبيا"), ("nameEnglish", "Wellside"), ("capacity", "4"), ("order", "1"));
        await RefusedAsync(PanelRoutes.Vehicles, 409, ("plate", "zqx-904172653"), ("vehicleType", type), ("serviceType", service), ("colour", "White"));
        await RefusedAsync(
            PanelRoutes.Zones, 400, ("nameArabic", "بئرية"), ("corners", Lines("34.871211, 36.918411", "34.901211, 36.958411", "34.871211, 36.958411", "34.901211, 36.918411")));
        await browser.OpenAsync($"{PanelRoutes.VehicleTypes}/{type}/delete");
        Assert.Equal(409, (await browser.SendAsync($"{PanelRoutes.VehicleTypes}/{type}/delete")).Status);

        // The filter of every list, its pages, and the switch of the language, which comes back to it.
        foreach (var list in (string[])[PanelRoutes.ServiceTypes, PanelRoutes.VehicleTypes, PanelRoutes.Vehicles, PanelRoutes.Zones, PanelRoutes.Places])
        {
            Assert.Equal(200, (await browser.OpenAsync($"{list}?text={Uri.EscapeDataString("زبرجد Peridot")}&page=904172653")).Status);
            Assert.Contains("Peridot", (await browser.SendAsync("/admin/language", ("language", "en"))).Html, StringComparison.Ordinal);
            await browser.SendAsync("/admin/language", ("language", "ar"));
        }

        // The log has the requests and the work of the database.
        foreach (var line in (string[])["POST admin/zones/new 303", "POST admin/zones/new 400", "POST admin/places/{id:guid} 409", "GET admin/vehicles 200", "INSERT INTO catalog.zones", "INSERT INTO catalog.places", "INSERT INTO catalog.fare_rule_versions", "POST admin/fare-rules/{id:guid}/publish 400", "POST admin/fare-rules/{id:guid}/withdraw 303"])
        {
            Assert.True(log.Lines.Any(entry => entry.Contains(line, StringComparison.Ordinal)), line);
        }

        // The output of a test is a log too, so it names the planted part and not the line.
        Assert.All(Planted.SelectMany(FormsOf), part => Assert.False(log.Lines.Any(line => line.Contains(part, StringComparison.OrdinalIgnoreCase)), part));
        // The search sees what is there.
        var stored = string.Join(' ', await server.Staff.QueryAsync<string>(
            """
            SELECT row_to_json(row)::text FROM catalog.service_types row
            UNION ALL SELECT row_to_json(row)::text FROM catalog.vehicles row
            UNION ALL SELECT ST_AsText(border) || name_english FROM catalog.zones
            UNION ALL SELECT ST_AsText(point) || name_arabic FROM catalog.places
            UNION ALL SELECT row_to_json(row)::text FROM catalog.fare_rule_versions row
            """));
        Assert.All((string[])["زنوبيا", "ZQX 904172653", "Brandmark", "34.8712", "36.9184", "Citadel", "35.4719", "38.6627", "73519.25", "81463.75", "2031-08-16T21:00:00", "Malachite", "Turquoise"], part => Assert.Contains(part, stored, StringComparison.Ordinal));
    }

    /// <summary>A draft with its refusals, its publication and its withdrawal.</summary>
    private async Task FareRulesAsync(string service)
    {
        var id = await FormAsync(
            PanelRoutes.FareRules,
            wrong: [("flagFall", "٧٣٥١٩٫٢٥"), ("pricePerKm", "81463.75"), ("pricePerMinute", "Malachite"), ("effectiveFrom", "2031-08-17"), ("approvalReference", "ملكيت Malachite")],
            right: [("serviceType", service), ("zone", "all"), ("pricePerMinute", "0"), ("minimumFare", "0")]);
        foreach (var (step, field, value) in ((string, string, string)[])[("publish", "approvalReference", "ملكيت Malachite"), ("withdraw", "reason", "Turquoise")])
        {
            var address = $"{PanelRoutes.FareRules}/{id}/{step}";
            await _browser.OpenAsync(address);
            Assert.Equal((step, 400), (step, (await _browser.SaveAsync((field, new string('x', 501) + value))).Status));
            Assert.Equal((step, 303), (step, (await _browser.SaveAsync((field, value))).Status));
        }
    }

    /// <summary>
    /// The way of one record: a wrong form, a right one, a change, and a save that is too old. It returns the
    /// identifier. A new record takes what the wrong form had right.
    /// </summary>
    private async Task<string> FormAsync(string list, (string Name, string? Value)[] wrong, (string Name, string? Value)[] right)
    {
        await RefusedAsync(list, 400, wrong);
        Assert.Equal((list, 303), (list, (await _browser.SaveAsync(right)).Status));
        var page = await _browser.OpenAsync(list);
        var address = Regex.Match(page.Html, $"href=\"({list}/[0-9a-f-]{{36}})\"").Groups[1].Value;

        var stale = await _browser.OpenAsync(address);
        // Another English name, another mark or another approval, so that something changes.
        (string, string?)[] change =
        [
            (list switch { PanelRoutes.Vehicles => "mark", PanelRoutes.FareRules => "approvalReference", _ => "nameEnglish" }, "Citadel Brandmark"),
        ];
        Assert.Equal((list, 303), (list, (await _browser.SaveAsync(change)).Status));
        _browser.Return(stale);
        Assert.Equal((list, 409), (list, (await _browser.SaveAsync(change)).Status));
        return address.Split('/')[^1];
    }

    private async Task RefusedAsync(string list, int status, params (string Name, string? Value)[] fields)
    {
        await _browser.OpenAsync(list + "/new");
        Assert.Equal((list, status), (list, (await _browser.SaveAsync(fields)).Status));
    }

    /// <summary>The same words as a line of the log, an address or a page could write them.</summary>
    private static IEnumerable<string> FormsOf(string part) => new[]
    {
        part, JsonEncodedText.Encode(part).ToString(), Uri.EscapeDataString(part), WebUtility.HtmlEncode(part),
    }.Distinct();

    private static string Lines(params string[] corners) => string.Join('\n', corners);
}
