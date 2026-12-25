using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Staff;
using Taxi.Modules.Admin.Application;
using Taxi.Shared.Catalog;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>
/// The pages of the service types, and with them the pattern of every list and form: AC-14-m, AC-14-n,
/// AC-14-o and AC-14-s. The names are invented.
/// </summary>
public sealed class ServiceTypePageTests(PanelServer server) : IClassFixture<PanelServer>
{
    private const string List = "/admin/service-types";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    // The list

    [Fact]
    public async Task The_list_has_pages_of_the_length_of_the_setting_and_keeps_its_filter()
    {
        var name = "صفحة " + CatalogCalls.NewNumber();
        for (var order = 1; order <= 23; order++)
        {
            await server.Staff.AddAsync(CatalogCalls.TypeForm(arabic: $"{name} {order:D2}", order: order));
        }

        var filter = $"?text={Uri.EscapeDataString(name)}&active=yes";
        var (_, browser) = await server.SignInAsync("Auditor");
        await server.Staff.ChangeSettingAsync(PanelSettings.PageSize, "10");
        try
        {
            using (browser)
            {
                var page = await browser.OpenAsync(List + filter);
                Assert.Equal(200, page.Status);
                Assert.Contains("عدد السجلات: 23. الصفحة 1 من 3.", page.Text, StringComparison.Ordinal);
                Assert.Equal(Orders(1, 10), page.Rows.Select(row => row[0]));
                Assert.Equal((null, null), (page.LinkOf("الأولى"), page.LinkOf("السابقة")));

                page = await browser.OpenAsync(page.LinkOf("التالية")!);
                Assert.Equal(Orders(11, 20), page.Rows.Select(row => row[0]));
                Assert.Equal((name, "yes"), (page.Value("text"), page.Value("active")));

                page = await browser.OpenAsync(page.LinkOf("الأخيرة")!);
                Assert.Equal(Orders(21, 23), page.Rows.Select(row => row[0]));
                Assert.Equal((null, null), (page.LinkOf("التالية"), page.LinkOf("الأخيرة")));
                page = await browser.OpenAsync(page.LinkOf("السابقة")!);
                Assert.Equal(Orders(11, 20), page.Rows.Select(row => row[0]));
                page = await browser.OpenAsync(page.LinkOf("الأولى")!);
                Assert.Equal(Orders(1, 10), page.Rows.Select(row => row[0]));

                // Any number is an address: the last page for one above it, the first for one that is none.
                foreach (var (typed, first) in ((string, string)[])[("4", "21"), ("99999999999999999999", "21"), ("٢", "11"), ("0", "1"), ("-1", "1"), ("two", "1"), ("", "1")])
                {
                    page = await browser.OpenAsync($"{List}{filter}&page={Uri.EscapeDataString(typed)}");
                    Assert.Equal((typed, first), (typed, page.Rows[0][0]));
                }

                await server.Staff.ChangeSettingAsync(PanelSettings.PageSize, "25");
                page = await browser.OpenAsync(List + filter);
                Assert.Equal(23, page.Rows.Count);
                Assert.Null(page.LinkOf("التالية"));
            }
        }
        finally
        {
            await server.Staff.ChangeSettingAsync(PanelSettings.PageSize, "25");
        }

        static IEnumerable<string> Orders(int first, int last) =>
            Enumerable.Range(first, last - first + 1).Select(order => order.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task The_filter_takes_every_sign_as_itself_and_stays_when_nothing_matches()
    {
        var number = CatalogCalls.NewNumber();
        await server.Staff.AddAsync(CatalogCalls.TypeForm(arabic: $"أجرة {number}", english: $"Fare_{number}%", order: 1));
        await server.Staff.AddAsync(CatalogCalls.TypeForm(arabic: $"عائلة {number}", english: $"FareX{number}", order: 2, isActive: false));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            Assert.Equal([$"أجرة {number}", $"عائلة {number}"], await NamesAsync(number));
            Assert.Equal([$"أجرة {number}"], await NamesAsync($"fare_{number}"));
            Assert.Equal([$"أجرة {number}"], await NamesAsync($"{number}%"));
            Assert.Equal([$"عائلة {number}"], await NamesAsync(number, "no"));
            Assert.Equal([$"أجرة {number}"], await NamesAsync(number, "yes"));
            // A value that the list does not offer filters nothing.
            Assert.Equal(2, (await NamesAsync(number, "perhaps")).Count);

            foreach (var nothing in (string[])[$"{number}_", $"%{number}", "\\", "'", $"{number}\0", "<b>"])
            {
                var page = await browser.OpenAsync($"{List}?text={Uri.EscapeDataString(nothing)}&active=no");
                Assert.Equal((200, "لا يوجد سجل يطابق التصفية."), (page.Status, page.Notice));
                Assert.Equal("no", page.Value("active"));
                Assert.Empty(page.Rows);
            }

            Assert.Equal("<b>", browser.Page.Value("text"));
            Assert.Equal(List, browser.Page.LinkOf("إلغاء التصفية"));
        }

        async Task<List<string>> NamesAsync(string text, string active = "") =>
            [.. (await browser.OpenAsync($"{List}?text={Uri.EscapeDataString(text)}&active={active}")).Rows.Select(row => row[1])];
    }

    [Fact]
    public async Task A_row_says_everything_about_a_type_in_the_language_of_the_page()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm($"عائلي {number}", $"Family {number}", capacity: 6, order: 40, DispatchMode.Sequential));
        await server.Staff.AddAsync(CatalogCalls.TypeForm($"ملغى {number}", $"Old {number}", capacity: 3, order: 41, DispatchMode.Manual, isActive: false));
        var seats = await server.Staff.AddAsync(CatalogCalls.SeatsForm(seats: 7));
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(seats, type));
        var (_, browser) = await server.SignInAsync("Auditor");
        using (browser)
        {
            var address = $"{List}?text={number}&active=";
            var page = await browser.OpenAsync(address);
            Assert.Equal(
                [
                    ["40", $"عائلي {number}", $"Family {number}", "6", "الإسناد الآلي المتتابع", "1", "مفعّل لا يراه الركاب بعد، لأنه بلا قاعدة أجرة سارية."],
                    ["41", $"ملغى {number}", $"Old {number}", "3", "الإسناد اليدوي", "0", "موقوف"],
                ],
                page.Rows);

            // The switch of the language brings the list back to itself.
            page = await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.Equal("Service types", page.Title);
            Assert.Equal(number, page.Value("text"));
            Assert.Equal(
                [
                    ["40", $"عائلي {number}", $"Family {number}", "6", "Automatic sequential dispatch", "1", "Active Riders do not see it yet, because it has no fare rule in force."],
                    ["41", $"ملغى {number}", $"Old {number}", "3", "Manual assignment", "0", "Switched off"],
                ],
                page.Rows);
        }
    }

    // The forms

    [Fact]
    public async Task A_new_type_is_saved_and_the_browser_goes_to_the_list()
    {
        var number = CatalogCalls.NewNumber();
        var (person, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync(List)).LinkOf("نوع خدمة جديد")!);
            Assert.Equal((200, "نوع خدمة جديد"), (page.Status, page.Title));
            Assert.Equal(("", "", "", "1", "Broadcast", "on"), FormOf(page));

            var answer = await browser.SaveAsync(
                ("nameArabic", $"  نقل   {number}"), ("nameEnglish", $"Van {number}"), ("capacity", "٠٨"), ("order", "۱۲"), ("mode", "Manual"));
            Assert.Equal((303, List + "?done=added"), (answer.Status, answer.Location));

            page = await browser.OpenAsync(answer.Location!);
            Assert.Equal("أُضيف السجل.", page.Notice);
            // The words are said once: the address that the language switch comes back to has them no more.
            page = await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.Null(page.Notice);

            page = await browser.OpenAsync((await browser.OpenAsync($"{List}?text={number}")).LinkOf($"نقل {number}")!);
            Assert.Equal((200, "Service type"), (page.Status, page.Title));
            Assert.Equal(($"نقل {number}", $"Van {number}", "8", "12", "Manual", "on"), FormOf(page));
            var id = Guid.Parse(page.Address.Split('/')[^1]);
            Assert.Equal(
                [(person.Id.ToString(), "catalog.service_type.added")],
                (await server.Staff.QueryAsync<string>(
                    $"SELECT concat(body ->> 'actorId', '|', body ->> 'action') FROM catalog.outbox_events WHERE body ->> 'subjectId' = '{id}'"))
                    .Select(entry => (entry.Split('|')[0], entry.Split('|')[1])));
        }
    }

    [Fact]
    public async Task Every_wrong_field_is_marked_and_what_was_typed_stays()
    {
        var number = CatalogCalls.NewNumber();
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            await browser.OpenAsync(List + "/new");
            var page = await browser.SaveAsync(
                ("nameArabic", " "), ("nameEnglish", $"<Van> {number}"), ("capacity", "٦١"), ("order", "1.5"), ("mode", "Lottery"), ("active", null));

            Assert.Equal((400, "نوع خدمة جديد"), (page.Status, page.Title));
            Assert.Equal("بيانات الطلب غير صحيحة حقل واحد على الأقل ناقص أو غير صحيح.", page.Refusal);
            Assert.Equal(
                ("هذا الحقل مطلوب.", null, "القيمة المسموحة من 1 إلى 60.", "القيمة ليست بالصيغة الصحيحة.", "القيمة غير معروفة."),
                (page.ErrorOf("nameArabic"), page.ErrorOf("nameEnglish"), page.ErrorOf("capacity"), page.ErrorOf("order"), page.ErrorOf("mode")));
            // A list cannot show a value that it does not have. It chooses nothing then.
            Assert.Equal((" ", $"<Van> {number}", "٦١", "1.5", "", null), FormOf(page));
            Assert.Contains("""aria-invalid="true" aria-describedby="capacity-hint capacity-error" """.TrimEnd(), page.Input("capacity"), StringComparison.Ordinal);
            Assert.DoesNotContain("aria-invalid", page.Input("nameEnglish"), StringComparison.Ordinal);

            // In the other language, on the same page.
            await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.Equal(List + "/new", browser.Page.Address);
            page = await browser.SaveAsync(("nameArabic", new string('س', 61)), ("nameEnglish", "Van"), ("capacity", "99999999999"), ("order", "-0"));
            Assert.Equal(
                (400, "The value must be 1 to 60.", null, "The value must be 1 to 60.", "The value must be 1 to 999."),
                (page.Status, page.ErrorOf("nameArabic"), page.ErrorOf("nameEnglish"), page.ErrorOf("capacity"), page.ErrorOf("order")));

            page = await browser.SaveAsync(("nameArabic", $"نقل {number}"), ("nameEnglish", $"<Van> {number}"), ("capacity", "5"), ("order", "1"));
            Assert.Equal(303, page.Status);
        }
    }

    [Fact]
    public async Task A_taken_name_comes_back_with_the_form()
    {
        var number = CatalogCalls.NewNumber();
        await server.Staff.AddAsync(CatalogCalls.TypeForm(arabic: $"سريع {number}"));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync(List + "/new");
            var page = await browser.SaveAsync(("nameArabic", $"سريع {number}"), ("nameEnglish", $"Fast {number}"), ("capacity", "4"));

            Assert.Equal((409, "نوع خدمة جديد"), (page.Status, page.Title));
            Assert.StartsWith("الاسم مستخدم", page.Refusal, StringComparison.Ordinal);
            Assert.Equal(($"سريع {number}", $"Fast {number}", "4", "1", "Broadcast", "on"), FormOf(page));
        }
    }

    [Fact]
    public async Task A_stale_save_shows_the_newer_values_and_the_next_one_works()
    {
        var number = CatalogCalls.NewNumber();
        var id = await server.Staff.AddAsync(CatalogCalls.TypeForm($"مدينة {number}", $"City {number}", capacity: 4));
        var (_, first) = await server.SignInAsync("OperationsSupervisor");
        var (_, second) = await server.SignInAsync("SystemAdmin");
        using (first)
        using (second)
        {
            await first.OpenAsync($"{List}/{id}");
            await second.OpenAsync($"{List}/{id}");
            Assert.Equal(303, (await second.SaveAsync(("capacity", "6"))).Status);

            var page = await first.SaveAsync(("order", "77"));
            Assert.Equal((409, "نوع الخدمة"), (page.Status, page.Title));
            Assert.Equal(
                "تغيّر السجل عدّل شخص آخر هذا السجل بعد أن فتحت الصفحة. تعرض الصفحة الآن القيم الأحدث. أعد ما أردته إن كان لا يزال لازماً.", page.Refusal);
            Assert.Equal(($"مدينة {number}", $"City {number}", "6", "1", "Broadcast", "on"), FormOf(page));

            Assert.Equal((303, List + "?done=changed"), (await first.SaveAsync(("order", "77")) is var answer ? answer.Status : 0, answer.Location));
            Assert.Equal((6, 77), (await server.Staff.TypeAsync(id) is var type ? type.Capacity : 0, type.Order));

            // A form that says no version is as old as a form can be.
            await first.OpenAsync($"{List}/{id}");
            Assert.Equal(409, (await first.SaveAsync(("rowVersion", null))).Status);
        }
    }

    [Fact]
    public async Task A_button_of_the_list_changes_the_flag_alone()
    {
        var number = CatalogCalls.NewNumber();
        var id = await server.Staff.AddAsync(CatalogCalls.TypeForm(arabic: $"ليلي {number}", capacity: 5));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            var list = $"{List}?text={number}";
            var page = await browser.OpenAsync(list);
            Assert.EndsWith("إيقاف", page.Rows[0][6][..page.Rows[0][6].IndexOf(" لا يراه", StringComparison.Ordinal)], StringComparison.Ordinal);
            Assert.Equal((303, List + "?done=changed"), (await browser.SendAndStayAsync($"{List}/{id}/active", ("active", "off")) is var answer ? answer.Status : 0, answer.Location));

            page = await browser.OpenAsync(list);
            Assert.Equal("موقوف تفعيل", page.Rows[0][6]);
            await browser.SendAsync($"{List}/{id}/active", ("active", "on"));
            var type = await server.Staff.TypeAsync(id);
            Assert.Equal((true, 5, 3L), (type.IsActive, type.Capacity, type.RowVersion));

            // The button of a page that is old.
            browser.Return(page);
            page = await browser.SendAsync($"{List}/{id}/active", ("active", "off"));
            Assert.Equal((409, "نوع الخدمة", "on"), (page.Status, page.Title, page.Value("active")));
            Assert.StartsWith("تغيّر السجل", page.Refusal, StringComparison.Ordinal);
            Assert.True((await server.Staff.TypeAsync(id)).IsActive);
        }
    }

    // The deletion

    [Fact]
    public async Task A_deletion_asks_first_and_then_the_type_is_gone()
    {
        var id = await server.Staff.AddAsync(CatalogCalls.TypeForm(arabic: $"مؤقت {CatalogCalls.NewNumber()}"));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync($"{List}/{id}")).LinkOf("حذف")!);
            Assert.Equal((200, "حذف نوع الخدمة"), (page.Status, page.Title));
            Assert.Contains("هل تريد حذف هذا السجل نهائياً؟", page.Text, StringComparison.Ordinal);
            Assert.StartsWith("مؤقت", page.Values[0], StringComparison.Ordinal);

            // Somebody changes the record between the question and the answer.
            await server.Staff.CallAsync<IServiceTypes>(types => types.SwitchAsync(Actor.System, id, isActive: false, 1, Cancellation));
            page = await browser.SendAsync($"{List}/{id}/delete");
            Assert.Equal((409, "حذف نوع الخدمة"), (page.Status, page.Title));
            Assert.StartsWith("تغيّر السجل", page.Refusal, StringComparison.Ordinal);

            var answer = await browser.SendAndStayAsync($"{List}/{id}/delete");
            Assert.Equal((303, List + "?done=removed"), (answer.Status, answer.Location));
            Assert.Equal("حُذف السجل.", (await browser.OpenAsync(answer.Location!)).Notice);
            Assert.Equal((404, "غير موجود"), (await browser.OpenAsync($"{List}/{id}") is var gone ? gone.Status : 0, gone.Title));
        }
    }

    [Fact]
    public async Task A_type_with_a_vehicle_is_not_deleted_and_the_page_offers_to_switch_it_off()
    {
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var seats = await server.Staff.AddAsync(CatalogCalls.SeatsForm());
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(seats, type));
        await server.Staff.AddAsync(CatalogCalls.VehicleForm(seats, type, isActive: false));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            await browser.OpenAsync($"{List}/{type}/delete");
            var page = await browser.SendAsync($"{List}/{type}/delete");
            Assert.Equal((409, "حذف نوع الخدمة"), (page.Status, page.Title));
            Assert.Equal("السجل مستخدم لا يمكن حذف سجل يستخدمه النظام. عدد المركبات التي تمنع ذلك: 2", page.Refusal);
            Assert.Contains("يمكنك إيقاف السجل بدلاً من حذفه", page.Text, StringComparison.Ordinal);

            page = await browser.SendAsync($"{List}/{type}/active", ("active", "off"));
            Assert.Equal((200, "أنواع الخدمة"), (page.Status, page.Title));
            Assert.False((await server.Staff.TypeAsync(type)).IsActive);

            // It is off already, so the next refusal offers nothing.
            await browser.OpenAsync($"{List}/{type}/delete");
            page = await browser.SendAsync($"{List}/{type}/delete");
            Assert.Equal(409, page.Status);
            Assert.DoesNotContain("يمكنك إيقاف السجل", page.Text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task A_type_that_another_module_uses_says_so_without_a_number()
    {
        var use = new PlayedUse();
        await using var host = server.Staff.Start(builder => builder.ConfigureServices(use.AddTo));
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"), host);
        var id = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        use.Used[(CatalogRecordKind.ServiceType, id)] = true;

        await browser.OpenAsync($"{List}/{id}/delete");
        var page = await browser.SendAsync($"{List}/{id}/delete");

        Assert.Equal(409, page.Status);
        Assert.Equal("السجل مستخدم لا يمكن حذف سجل يستخدمه النظام. يستخدم هذا السجل جزء آخر من النظام.", page.Refusal);
    }

    // The languages

    [Fact]
    public async Task A_typed_name_keeps_its_direction_and_no_page_has_a_script()
    {
        var number = CatalogCalls.NewNumber();
        var id = await server.Staff.AddAsync(CatalogCalls.TypeForm($"فاخر {number}", $"Lux {number}"));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            foreach (var (language, direction) in ((string, string)[])[("ar", "rtl"), ("en", "ltr")])
            {
                await browser.SendAsync("/admin/language", ("language", language), ("returnTo", "/admin"));
                foreach (var address in (string[])[$"{List}?text={number}", $"{List}/new", $"{List}/{id}", $"{List}/{id}/delete"])
                {
                    var page = await browser.OpenAsync(address);
                    Assert.Equal((address, 200), (address, page.Status));
                    Assert.Contains($"""<html lang="{language}" dir="{direction}">""", page.Html, StringComparison.Ordinal);
                    Assert.DoesNotMatch("<script|<style|style=|javascript:", page.Html);
                    Assert.DoesNotMatch("[٠-٩۰-۹]", page.Text);
                    Assert.Equal(MapPageTests.PolicyWithoutMap, Assert.Single(page.Headers.GetValues("Content-Security-Policy")));
                    // A name stands in an element of its own, or in a field that finds the direction by itself.
                    var html = WebUtility.HtmlDecode(page.Html);
                    Assert.All(
                        Regex.Matches(html, $"(فاخر|Lux) {number}"),
                        name => Assert.Matches("""(<bdi>|dir="auto"[^>]* value=")$""", html[..name.Index]));
                }
            }
        }
    }

    private static (string?, string?, string?, string?, string?, string?) FormOf(Page page) =>
        (page.Value("nameArabic"), page.Value("nameEnglish"), page.Value("capacity"), page.Value("order"), page.Value("mode"), page.Value("active"));
}
