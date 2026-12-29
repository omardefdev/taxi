using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Trips;
using Taxi.Shared.Catalog;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>
/// The two lists of S-A-09 with their forms: AC-14-m, AC-14-n and AC-14-s. Who may open them is in
/// <see cref="RecordPageTests"/>. The names and the plates are invented.
/// </summary>
public sealed class VehiclePageTests(PanelServer server) : IClassFixture<PanelServer>
{
    private const string Types = "/admin/vehicle-types";
    private const string Vehicles = "/admin/vehicles";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    // The vehicle types

    [Fact]
    public async Task A_vehicle_type_is_added_changed_and_deleted()
    {
        var number = CatalogCalls.NewNumber();
        // The list says at the end that nothing matches the filter, which it says only while it holds another record.
        await server.Staff.AddAsync(CatalogCalls.SeatsForm());
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync(Types)).LinkOf("نوع مركبة جديد")!);
            Assert.Equal((200, "نوع مركبة جديد", ""), (page.Status, page.Title, page.Value("seats")));
            page = await browser.SaveAsync(("nameArabic", ""), ("nameEnglish", $"Sedan {number}"), ("seats", "٠"));
            Assert.Equal(
                (400, "هذا الحقل مطلوب.", "القيمة المسموحة من 1 إلى 60.", $"Sedan {number}", "٠"),
                (page.Status, page.ErrorOf("nameArabic"), page.ErrorOf("seats"), page.Value("nameEnglish"), page.Value("seats")));
            var answer = await browser.SaveAsync(("nameArabic", $"سيدان {number}"), ("seats", "٤"));
            Assert.Equal((303, Types + "?done=added"), (answer.Status, answer.Location));

            page = await browser.OpenAsync($"{Types}?text={number}");
            Assert.Equal([[$"سيدان {number}", $"Sedan {number}", "4", "0"]], page.Rows);
            page = await browser.OpenAsync(page.LinkOf($"سيدان {number}")!);
            var stale = page;
            Assert.Equal((303, Types + "?done=changed"), (await browser.SaveAsync(("seats", "۶")) is var saved ? saved.Status : 0, saved.Location));

            browser.Return(stale);
            page = await browser.SaveAsync(("seats", "7"));
            Assert.Equal((409, "6"), (page.Status, page.Value("seats")));
            Assert.StartsWith("تغيّر السجل", page.Refusal, StringComparison.Ordinal);
            Assert.Equal(303, (await browser.SaveAsync(("seats", "7"))).Status);

            var id = stale.Address.Split('/')[^1];
            await browser.OpenAsync($"{Types}/{id}/delete");
            answer = await browser.SendAndStayAsync($"{Types}/{id}/delete");
            Assert.Equal((303, Types + "?done=removed"), (answer.Status, answer.Location));
            Assert.Equal("لا يوجد سجل يطابق التصفية.", (await browser.OpenAsync($"{Types}?text={number}")).Notice is var none ? none : "");
        }
    }

    [Fact]
    public async Task A_vehicle_type_with_vehicles_stays_and_takes_no_fewer_seats_than_they_need()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.SeatsForm(seats: 6, arabic: $"فان {number}"));
        var service = await server.Staff.AddAsync(CatalogCalls.TypeForm(capacity: 6));
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(type, service));
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(type, service, isActive: false));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            Assert.Equal("2", (await browser.OpenAsync($"{Types}?text={number}")).Rows.Single()[3]);

            await browser.OpenAsync($"{Types}/{type}");
            var page = await browser.SaveAsync(("seats", "5"));
            Assert.Equal((409, "5"), (page.Status, page.Value("seats")));
            Assert.Equal(
                "السعة أكبر من عدد المقاعد لا يمكن أن تكون سعة نوع الخدمة أكبر من عدد مقاعد المركبة. عدد المركبات التي تمنع ذلك: 2", page.Refusal);

            await browser.OpenAsync($"{Types}/{type}/delete");
            page = await browser.SendAsync($"{Types}/{type}/delete");
            Assert.Equal((409, "السجل مستخدم لا يمكن حذف سجل يستخدمه النظام. عدد المركبات التي تمنع ذلك: 2"), (page.Status, page.Refusal));
            // A vehicle type has no flag, so there is nothing to offer.
            Assert.DoesNotContain("/active", page.Html, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task A_vehicle_and_a_service_type_of_a_trip_are_not_deleted_and_the_page_says_why()
    {
        var service = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var vehicle = await server.Staff.AddAsync(
            CatalogCalls.VehicleForm(await server.Staff.AddAsync(CatalogCalls.SeatsForm()), await server.Staff.AddAsync(CatalogCalls.TypeForm())));
        var (now, driver) = (server.Staff.Clock.GetUtcNow(), Guid.NewGuid());
        var trip = await TripRows.SearchAsync(server.Staff.Host, now, serviceType: service);
        await TripRows.TakeAsync(server.Staff.Host, trip, TripRows.Accept(driver, now, TripRows.Vehicle with { Id = vehicle }));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            // F-15/AC-3.
            foreach (var address in (string[])[$"/admin/service-types/{service}/delete", $"{Vehicles}/{vehicle}/delete"])
            {
                await browser.OpenAsync(address);
                var page = await browser.SendAsync(address);
                Assert.Equal(
                    (address, 409, "السجل مستخدم لا يمكن حذف سجل يستخدمه النظام. تستخدمه رحلة."), (address, page.Status, page.Refusal));
            }
        }
    }

    [Fact]
    public async Task A_service_type_takes_no_more_passengers_than_its_vehicles_have_seats()
    {
        var type = await server.Staff.AddAsync(CatalogCalls.SeatsForm(seats: 4));
        var service = await server.Staff.AddAsync(CatalogCalls.TypeForm(capacity: 4));
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(type, service));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync($"/admin/service-types/{service}");
            var page = await browser.SaveAsync(("capacity", "5"));

            Assert.Equal((409, "5"), (page.Status, page.Value("capacity")));
            Assert.EndsWith("عدد المركبات التي تمنع ذلك: 1", page.Refusal, StringComparison.Ordinal);
        }
    }

    // The vehicles

    [Fact]
    public async Task A_vehicle_is_added_with_a_type_and_a_colour_from_a_list()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.SeatsForm(seats: 4, $"هاتشباك {number}", $"Hatch {number}"));
        var service = await server.Staff.AddAsync(CatalogCalls.TypeForm($"اقتصادي {number}", $"Economy {number}", capacity: 4));
        var old = await server.Staff.AddAsync(CatalogCalls.TypeForm($"قديم {number}", $"Old {number}", capacity: 5, isActive: false));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync(Vehicles)).LinkOf("مركبة جديدة")!);
            Assert.Equal((200, "مركبة جديدة"), (page.Status, page.Title));
            Assert.Equal(("", "", "", "", "", "on"), FormOf(page));
            Assert.Contains($"\u2068هاتشباك {number}\u2069 (المقاعد: 4)", page.Text, StringComparison.Ordinal);
            Assert.Contains($"\u2068اقتصادي {number}\u2069 (السعة: 4)", page.Text, StringComparison.Ordinal);
            Assert.Contains($"\u2068قديم {number}\u2069 (السعة: 5)، موقوف", page.Text, StringComparison.Ordinal);

            page = await browser.SaveAsync(("plate", "---"), ("mark", new string('ع', 51)), ("colour", "Pink"), ("vehicleType", "x"));
            Assert.Equal(
                (400, "القيمة ليست بالصيغة الصحيحة.", "القيمة غير معروفة.", "القيمة غير معروفة.", "هذا الحقل مطلوب.", "القيمة المسموحة من 0 إلى 50."),
                (page.Status, page.ErrorOf("plate"), page.ErrorOf("vehicleType"), page.ErrorOf("colour"), page.ErrorOf("serviceType"), page.ErrorOf("mark")));
            Assert.Equal(("---", new string('ع', 51)), (page.Value("plate"), page.Value("mark")));

            // A type that somebody deleted meanwhile.
            page = await browser.SaveAsync(
                ("plate", $"تجربة ٧{number}"), ("mark", ""), ("colour", "White"), ("vehicleType", type.ToString()), ("serviceType", Guid.NewGuid().ToString()));
            Assert.Equal((400, "القيمة غير معروفة.", type.ToString(), "White"), (page.Status, page.ErrorOf("serviceType"), page.Value("vehicleType"), page.Value("colour")));

            // F-15/AC-10: the capacity is above the seats.
            page = await browser.SaveAsync(("serviceType", old.ToString()));
            Assert.Equal((409, $"تجربة ٧{number}", old.ToString()), (page.Status, page.Value("plate"), page.Value("serviceType")));
            Assert.StartsWith("السعة أكبر من عدد المقاعد", page.Refusal, StringComparison.Ordinal);

            var answer = await browser.SaveAsync(("serviceType", service.ToString()));
            Assert.Equal((303, Vehicles + "?done=added"), (answer.Status, answer.Location));
            page = await browser.OpenAsync($"{Vehicles}?text={number}");
            Assert.Equal([[$"تجربة 7{number}", $"هاتشباك {number}", "4", "أبيض", $"اقتصادي {number}", "بلا علامة مميزة", "مفعّل إيقاف"]], page.Rows);

            await browser.OpenAsync(page.LinkOf($"تجربة 7{number}")!);
            Assert.Equal(($"تجربة 7{number}", type.ToString(), "White", service.ToString(), "", "on"), FormOf(browser.Page));
            Assert.Equal(303, (await browser.SaveAsync(("mark", "خط أزرق"), ("colour", "Gold"))).Status);
            page = await browser.OpenAsync($"{Vehicles}?text={number}");
            await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.Equal([[$"تجربة 7{number}", $"Hatch {number}", "4", "Gold", $"Economy {number}", "خط أزرق", "Active Switch off"]], browser.Page.Rows);
        }
    }

    [Fact]
    public async Task A_plate_of_an_active_vehicle_is_refused_on_every_way()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.SeatsForm());
        var service = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(type, service, plate: $"TT {number}"));
        var second = await server.Staff.AddAsync(CatalogCalls.VehicleForm(type, service, plate: $"TT-{number}", isActive: false));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            await browser.OpenAsync(Vehicles + "/new");
            var page = await browser.SaveAsync(
                ("plate", $"tt{number}"), ("colour", "Red"), ("vehicleType", type.ToString()), ("serviceType", service.ToString()));
            Assert.Equal((409, $"tt{number}", "Red"), (page.Status, page.Value("plate"), page.Value("colour")));
            Assert.StartsWith("رقم اللوحة مستخدم", page.Refusal, StringComparison.Ordinal);

            // The button of the list, for the one that is switched off: the page shows the vehicle as it is stored.
            await browser.OpenAsync($"{Vehicles}?text={number}&active=no");
            page = await browser.SendAsync($"{Vehicles}/{second}/active", ("active", "on"));
            Assert.Equal((409, "المركبة", $"TT-{number}", null), (page.Status, page.Title, page.Value("plate"), page.Value("active")));
            Assert.StartsWith("رقم اللوحة مستخدم", page.Refusal, StringComparison.Ordinal);
            Assert.False((await server.Staff.VehicleAsync(second)).IsActive);
        }
    }

    [Fact]
    public async Task A_stale_save_of_a_vehicle_shows_the_newer_values_and_the_next_one_works()
    {
        var type = await server.Staff.AddAsync(CatalogCalls.SeatsForm());
        var service = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var id = await server.Staff.AddAsync(CatalogCalls.VehicleForm(type, service));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            await browser.OpenAsync($"{Vehicles}/{id}");
            await server.Staff.CallAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, id, isActive: false, 1, Cancellation));

            var page = await browser.SaveAsync(("colour", "Green"));
            Assert.Equal((409, "White", null), (page.Status, page.Value("colour"), page.Value("active")));
            Assert.Equal(303, (await browser.SaveAsync(("colour", "Green"))).Status);
            Assert.Equal((VehicleColour.Green, false), (await server.Staff.VehicleAsync(id) is var saved ? saved.Colour : 0, saved.IsActive));

            await browser.OpenAsync($"{Vehicles}/{id}/delete");
            Assert.Equal(303, (await browser.SendAndStayAsync($"{Vehicles}/{id}/delete")).Status);
            Assert.Equal(404, (await browser.OpenAsync($"{Vehicles}/{id}")).Status);
        }
    }

    [Fact]
    public async Task The_list_of_the_vehicles_has_four_filters_together()
    {
        var number = CatalogCalls.NewNumber();
        Guid small = await server.Staff.AddAsync(CatalogCalls.SeatsForm(4)), large = await server.Staff.AddAsync(CatalogCalls.SeatsForm(8));
        Guid city = await server.Staff.AddAsync(CatalogCalls.TypeForm()), airport = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(small, city, $"A {number}", mark: $"نجمة_{number}"));
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(large, city, $"B {number}"));
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(large, airport, $"C {number}", isActive: false));
        var (_, browser) = await server.SignInAsync("Auditor");
        using (browser)
        {
            Assert.Equal(["A", "B", "C"], await PlatesAsync(number));
            Assert.Equal(["B"], await PlatesAsync($"b{number}"));
            Assert.Equal(["A"], await PlatesAsync($"نجمة_{number}"));
            Assert.Equal([], await PlatesAsync($"نجمة%{number}"));
            Assert.Equal(["A", "B"], await PlatesAsync(number, $"&serviceType={city}"));
            Assert.Equal(["B", "C"], await PlatesAsync(number, $"&vehicleType={large}"));
            Assert.Equal(["B"], await PlatesAsync(number, $"&vehicleType={large}&serviceType={city}&active=yes"));
            Assert.Equal((city.ToString(), large.ToString(), "yes"), (browser.Page.Value("serviceType"), browser.Page.Value("vehicleType"), browser.Page.Value("active")));
            // What the lists do not offer is no filter.
            Assert.Equal(["A", "B", "C"], await PlatesAsync(number, $"&vehicleType={Guid.NewGuid()}&serviceType=x"));
            // The two lists of S-A-09 lead to each other.
            Assert.Equal(Vehicles, (await browser.OpenAsync(browser.Page.LinkOf("أنواع المركبات")!)).LinkOf("المركبات"));
        }

        async Task<List<string>> PlatesAsync(string text, string rest = "") =>
            [.. (await browser.OpenAsync($"{Vehicles}?text={Uri.EscapeDataString(text)}{rest}")).Rows.Select(row => row[0].Split(' ')[0]).Order(StringComparer.Ordinal)];
    }

    [Fact]
    public async Task An_auditor_reads_a_vehicle_as_a_text()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.SeatsForm(4, $"سيدان {number}", $"Sedan {number}"));
        var service = await server.Staff.AddAsync(CatalogCalls.TypeForm($"سريع {number}", $"Fast {number}"));
        var id = await server.Staff.AddAsync(CatalogCalls.VehicleForm(type, service, $"D {number}", VehicleColour.Black));
        var (_, browser) = await server.SignInAsync("Auditor");
        using (browser)
        {
            await browser.OpenAsync($"{Vehicles}/{id}");
            Assert.Equal(
                [$"D {number}", $"\u2068سيدان {number}\u2069 (المقاعد: 4)", "أسود", $"\u2068سريع {number}\u2069 (السعة: 4)", "لا يوجد", "مفعّل"],
                browser.Page.Values);
            await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.Equal(
                [$"D {number}", $"\u2068Sedan {number}\u2069 (seats: 4)", "Black", $"\u2068Fast {number}\u2069 (capacity: 4)", "None", "Active"],
                browser.Page.Values);
        }
    }

    private static (string?, string?, string?, string?, string?, string?) FormOf(Page page) =>
        (page.Value("plate"), page.Value("vehicleType"), page.Value("colour"), page.Value("serviceType"), page.Value("mark"), page.Value("active"));
}
