using System.Net;
using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Catalog;
using Taxi.Shared.Panel;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>
/// The pages of the fare rules: AC-15-o, AC-15-p, and their part of AC-15-s. The amounts and the approvals are
/// invented, and nobody approved anything.
/// </summary>
public sealed class FareRulePageTests(PanelServer server) : IClassFixture<PanelServer>
{
    private const string List = PanelRoutes.FareRules;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    // The list

    [Fact]
    public async Task The_list_has_a_word_for_every_version_and_a_filter_for_each_of_them()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm($"اقتصادي {number}", $"Economy {number}"));
        var zone = await server.Staff.AddAsync(CatalogCalls.ZoneForm(FareRuleTests.Square(33, 36), $"المدينة {number}", $"City {number}"));
        var (one, two, three) = (Midnight(1), Midnight(2), Midnight(3));
        // The list has the order in which somebody made them, so a second lies between two of them.
        await PublishedAsync(CatalogCalls.RuleForm(type, null, one));
        await PublishedAsync(CatalogCalls.RuleForm(type, null, two, pricePerKm: 2.5m));
        await PublishedAsync(CatalogCalls.RuleForm(type, zone, three, flagFall: 1000));
        var back = await PublishedAsync(CatalogCalls.RuleForm(type, null, three.AddHours(14.5)));
        await server.Staff.CallAsync<IFareRules>(rules => rules.WithdrawAsync(Actor.System, back, "خطأ في السعر", 2, Cancellation));
        await server.Staff.AddAsync(CatalogCalls.RuleForm(type, zone));
        server.Staff.Clock.Advance(two - server.Staff.Clock.GetUtcNow());
        var (_, browser) = await server.SignInAsync("Auditor");
        using (browser)
        {
            var (first, second, third) = (DamascusTime.Write(one), DamascusTime.Write(two), DamascusTime.Write(three));
            string[] amounts = ["100 SYP", "20 SYP", "5 SYP", "150 SYP", "10 SYP"];

            // The newest first.
            string[][] rows =
            [
                Row($"المدينة {number}", "لا يوجد", "مسودة", "لا يوجد", amounts),
                Row("كل المناطق", "3", "مسحوب", third.Replace("00:00", "14:30", StringComparison.Ordinal), amounts),
                Row($"المدينة {number}", "1", "منشور لم يبدأ بعد", third, "1000 SYP", "20 SYP", "5 SYP", "150 SYP", "10 SYP"),
                Row("كل المناطق", "2", "سارٍ", second, "100 SYP", "2.50 SYP", "5 SYP", "150 SYP", "10 SYP"),
                Row("كل المناطق", "1", "منتهٍ", first, amounts),
            ];
            var page = await browser.OpenAsync($"{List}?serviceType={type}");
            Assert.Equal((200, "قواعد الأجرة"), (page.Status, page.Title));
            Assert.Equal(rows, page.Rows);

            foreach (var (filter, wanted) in ((string, int[])[])
            [
                ("&state=Draft", [0]), ("&state=Withdrawn", [1]), ("&state=Planned", [2]), ("&state=InForce", [3]), ("&state=Ended", [4]),
                ("&zone=all", [1, 3, 4]), ($"&zone={zone}", [0, 2]), ("&zone=all&state=Ended", [4]), ($"&zone={zone}&state=Ended", []),
                // What the list does not offer filters nothing.
                ("&state=Lost&zone=x", [0, 1, 2, 3, 4]),
            ])
            {
                page = await browser.OpenAsync($"{List}?serviceType={type}{filter}");
                Assert.Equal((filter, string.Join('|', wanted.Select(row => string.Join(',', rows[row])))), (filter, string.Join('|', page.Rows.Select(row => string.Join(',', row)))));
            }

            page = await browser.OpenAsync($"{List}?serviceType={type}&zone=all&state=InForce");
            page = await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.Equal((200, "Fare rules"), (page.Status, page.Title));
            Assert.Equal([$"Economy {number}", "All zones", "2", "In force", second, "100 SYP", "2.50 SYP", "5 SYP", "150 SYP", "10 SYP"], Assert.Single(page.Rows));
            Assert.Equal(
                ["Draft", "Withdrawn", "Published, still to start", "In force", "Ended"],
                (await browser.OpenAsync($"{List}?serviceType={type}")).Rows.Select(row => row[3]));
        }

        string[] Row(string zone, string version, string state, string start, params string[] amounts) => [$"اقتصادي {number}", zone, version, state, start, .. amounts];

        async Task<Guid> PublishedAsync(FareRuleForm form)
        {
            var id = await server.Staff.AddPublishedAsync(form);
            server.Staff.Clock.Advance(TimeSpan.FromSeconds(1));
            return id;
        }
    }

    // A draft

    [Fact]
    public async Task A_draft_takes_amounts_in_both_forms_of_the_digits_and_a_start_in_the_time_of_Damascus()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm($"عائلي {number}", $"Family {number}"));
        var (person, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync(List)).LinkOf("مسودة قاعدة أجرة جديدة")!);
            Assert.Equal((200, "مسودة قاعدة أجرة جديدة"), (page.Status, page.Title));
            // The unit comes from the setting, and the time is the beginning of a day. Nothing else is offered.
            Assert.Equal(["", "", "", "", "", "", "1", "", "00:00", ""], FormOf(page));

            var answer = await browser.SaveAsync(
                ("serviceType", type.ToString()), ("zone", "all"), ("flagFall", "١٠٠٫٥٠"), ("pricePerKm", "20.5"), ("pricePerMinute", "۵"),
                ("minimumFare", " 150 "), ("rounding", "٠٫٥"), ("effectiveFrom", "٢٠٢٩/٧/٥"), ("effectiveTime", "٩:٣٠"), ("approvalReference", "  م  12 "));
            Assert.Equal((303, List + "?done=added"), (answer.Status, answer.Location));
            Assert.Equal("أُضيف السجل.", (await browser.OpenAsync(answer.Location!)).Notice);

            page = await browser.OpenAsync((await browser.OpenAsync($"{List}?serviceType={type}")).LinkOf($"عائلي {number}")!);
            Assert.Equal((200, "إصدار من قاعدة الأجرة"), (page.Status, page.Title));
            Assert.Equal([type.ToString(), "all", "100.50", "20.50", "5", "150", "0.50", "2029-07-05", "09:30", "م 12"], FormOf(page));
            var rule = await server.Staff.RuleAsync(IdOf(page));
            Assert.Equal((FareRuleState.Draft, new DateTimeOffset(2029, 7, 5, 6, 30, 0, TimeSpan.Zero)), (rule.State, rule.EffectiveFrom));
            Assert.Equal(new() { FlagFall = 100.5m, PricePerKm = 20.5m, PricePerMinute = 5, MinimumFare = 150, Rounding = 0.5m, Currency = "SYP" }, rule.Prices);
            Assert.Equal([person.Id.ToString()], await server.Staff.QueryAsync<string>(
                $"SELECT body ->> 'actorId' FROM catalog.outbox_events WHERE body ->> 'subjectId' = '{rule.Id}' AND body ->> 'action' = 'catalog.fare_rule.added'"));

            // Its deletion asks first.
            page = await browser.OpenAsync(page.LinkOf("حذف")!);
            Assert.Equal((200, "حذف المسودة"), (page.Status, page.Title));
            Assert.Equal([$"عائلي {number}", "كل المناطق", "مسودة", "100.50 SYP", "20.50 SYP", "5 SYP", "150 SYP", "0.50 SYP", "2029-07-05 09:30", "م 12"], page.Values);
            page = await browser.SendAsync($"{List}/{rule.Id}/delete");
            Assert.Equal((200, "حُذف السجل."), (page.Status, page.Notice));
            Assert.Equal(404, (await browser.OpenAsync($"{List}/{rule.Id}")).Status);
        }
    }

    [Fact]
    public async Task Every_wrong_field_of_a_draft_is_marked_and_what_was_typed_stays()
    {
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync(List + "/new");
            var page = await browser.SaveAsync(
                ("flagFall", "1.234"), ("pricePerKm", "-5"), ("pricePerMinute", "1,000"), ("minimumFare", ""), ("rounding", "٠"),
                ("effectiveFrom", "2029-02-30"), ("effectiveTime", "24:00"), ("approvalReference", new string('x', 101)));

            const string Malformed = "القيمة ليست بالصيغة الصحيحة.";
            const string Required = "هذا الحقل مطلوب.";
            Assert.Equal((400, "مسودة قاعدة أجرة جديدة"), (page.Status, page.Title));
            Assert.Equal(
                [Required, Required, Malformed, Malformed, Malformed, Required, "القيمة المسموحة من 0.01 إلى 1000000.", Malformed, Malformed, "القيمة المسموحة من 0 إلى 100."],
                Names.Select(page.ErrorOf));
            Assert.Equal(["", "", "1.234", "-5", "1,000", "", "٠", "2029-02-30", "24:00", new string('x', 101)], FormOf(page));

            // The two halves of a start need each other. The offered time alone says nothing.
            await browser.SendAsync("/admin/language", ("language", "en"));
            foreach (var (day, time, dayError, timeError) in ((string, string, string?, string?)[])
            [
                ("", "14:30", "This field is required.", null), ("2029-03-01", "", null, "This field is required."), ("29-03-01", "0:00", "The value does not have the right form.", null),
            ])
            {
                page = await browser.SaveAsync(Right(type, ("effectiveFrom", day), ("effectiveTime", time)));
                Assert.Equal((day, time, 400, dayError, timeError), (day, time, page.Status, page.ErrorOf("effectiveFrom"), page.ErrorOf("effectiveTime")));
                Assert.All(Names[..7], name => Assert.Null(page.ErrorOf(name)));
            }

            Assert.Equal(303, (await browser.SaveAsync(Right(type, ("effectiveFrom", ""), ("effectiveTime", "00:00")))).Status);
        }
    }

    [Fact]
    public async Task A_stale_save_of_a_draft_shows_the_newer_values_and_the_next_one_works()
    {
        var id = await server.Staff.AddAsync(CatalogCalls.RuleForm(await server.Staff.AddAsync(CatalogCalls.TypeForm())));
        var (_, first) = await server.SignInAsync("Accountant");
        var (_, second) = await server.SignInAsync("SystemAdmin");
        using (first)
        using (second)
        {
            await first.OpenAsync($"{List}/{id}");
            await second.OpenAsync($"{List}/{id}");
            Assert.Equal(303, (await second.SaveAsync(("flagFall", "120"))).Status);

            var page = await first.SaveAsync(("pricePerMinute", "7"));
            Assert.Equal((409, "120", "5"), (page.Status, page.Value("flagFall"), page.Value("pricePerMinute")));
            Assert.StartsWith("تغيّر السجل عدّل شخص آخر هذا السجل", page.Refusal, StringComparison.Ordinal);
            Assert.Equal(303, (await first.SaveAsync(("pricePerMinute", "7"))).Status);
            Assert.Equal((120m, 7m), ((await server.Staff.RuleAsync(id)).Prices.FlagFall, (await server.Staff.RuleAsync(id)).Prices.PricePerMinute));
        }
    }

    [Fact]
    public async Task The_comparison_calculates_three_trips_beside_the_version_in_force()
    {
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var draft = await server.Staff.AddAsync(CatalogCalls.RuleForm(type, null, Midnight(3), flagFall: 200, minimumFare: 0, rounding: 0.5m));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            foreach (var address in (string[])[$"{List}/{draft}", $"{List}/{draft}/publish"])
            {
                var page = await browser.OpenAsync(address);
                Assert.Contains("لا يسبقه إصدار سارٍ للمقارنة به.", page.Text, StringComparison.Ordinal);
                Assert.Equal([["2 كم في 6 دقيقة", "270 SYP"], ["7 كم في 18 دقيقة", "430 SYP"], ["20 كم في 40 دقيقة", "800 SYP"]], page.Rows);
            }

            await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(type, null, Midnight(2)));
            foreach (var address in (string[])[$"{List}/{draft}", $"{List}/{draft}/publish"])
            {
                var page = await browser.OpenAsync(address);
                Assert.Contains("الأجرة بالإصدار 1 الذي يسبقه", page.Text, StringComparison.Ordinal);
                Assert.DoesNotContain("لا يسبقه", page.Text, StringComparison.Ordinal);
                Assert.Equal([["2 كم في 6 دقيقة", "270 SYP", "170 SYP"], ["7 كم في 18 دقيقة", "430 SYP", "330 SYP"], ["20 كم في 40 دقيقة", "800 SYP", "700 SYP"]], page.Rows);
            }

            // Who may only see gets it as well.
            var (_, auditor) = await server.SignInAsync("Auditor");
            using (auditor)
            {
                Assert.Equal(3, (await auditor.OpenAsync($"{List}/{draft}")).Rows.Count);
            }

            // A version that is published is compared with nothing any more.
            await server.Staff.PublishAsync(draft);
            Assert.Empty((await browser.OpenAsync($"{List}/{draft}")).Rows);
        }
    }

    // A version that was published

    [Fact]
    public async Task A_published_version_is_a_text_and_offers_a_new_draft()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm($"فاخر {number}", $"Lux {number}"));
        var id = await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(type, null, Midnight(2), "A-1", 100.5m));
        var (_, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            // F-15/AC-4.
            var page = await browser.OpenAsync($"{List}/{id}");
            Assert.Equal(200, page.Status);
            Assert.DoesNotContain(page.Forms, form => form.IsInTheMiddle);
            Assert.Equal(
                [$"فاخر {number}", "كل المناطق", "1", "منشور لم يبدأ بعد", "100.50 SYP", "20 SYP", "5 SYP", "150 SYP", "10 SYP", DamascusTime.Write(Midnight(2)), "A-1"],
                page.Values.Take(11));
            Assert.Null(page.LinkOf("حذف"));

            page = await browser.OpenAsync(page.LinkOf("مسودة جديدة من هذا الإصدار")!);
            Assert.Equal((200, "مسودة قاعدة أجرة جديدة"), (page.Status, page.Title));
            // The start and the approval belong to the old version.
            Assert.Equal([type.ToString(), "all", "100.50", "20", "5", "150", "10", "", "00:00", ""], FormOf(page));
            // The language switch comes back to it.
            page = await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.Equal("100.50", page.Value("flagFall"));
            Assert.Equal(303, (await browser.SaveAsync(("flagFall", "110"))).Status);
            Assert.Equal(["Draft", "Published, still to start"], (await browser.OpenAsync($"{List}?serviceType={type}")).Rows.Select(row => row[3]).Order(StringComparer.Ordinal));

            // A question that the state does not allow is the page of the version.
            Assert.Equal((303, $"{List}/{id}"), ((await browser.GetAsync($"{List}/{id}/delete")).Status, browser.Page.Location));
            Assert.Equal(404, (await browser.OpenAsync($"{List}/new?from={Guid.NewGuid()}")).Status);
            Assert.Equal("", (await browser.OpenAsync($"{List}/new?from=x")).Value("flagFall"));
        }
    }

    [Fact]
    public async Task A_change_that_is_sent_to_a_published_version_changes_nothing()
    {
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var id = await server.Staff.AddAsync(CatalogCalls.RuleForm(type, null, Midnight(2)));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            // The form was open before somebody published the draft.
            var (form, question, publish) = (await browser.OpenAsync($"{List}/{id}"), await browser.OpenAsync($"{List}/{id}/delete"), await browser.OpenAsync($"{List}/{id}/publish"));
            await server.Staff.PublishAsync(id);
            var before = await StateAsync(id);

            foreach (var (open, send) in ((Page, Func<Task<Page>>)[])
            [
                (form, () => browser.SaveAsync(("pricePerKm", "99"))),
                // Also in the newest version of the row (C-08/AC-4).
                (form, () => browser.SaveAsync(("pricePerKm", "99"), ("rowVersion", "2"))),
                (question, () => browser.SendAsync($"{List}/{id}/delete")),
                (publish, () => browser.SaveAsync(("approvalReference", "A-2"))),
            ])
            {
                browser.Return(open);
                var page = await send();

                Assert.Equal((409, "إصدار من قاعدة الأجرة"), (page.Status, page.Title));
                Assert.StartsWith("الإصدار ثابت", page.Refusal, StringComparison.Ordinal);
                Assert.Equal("20 SYP", page.Values[5]);
                Assert.DoesNotContain(page.Forms, form => form.IsInTheMiddle);
            }

            Assert.Equal(before, await StateAsync(id));
        }
    }

    // The publication and the withdrawal

    [Fact]
    public async Task A_publication_shows_what_it_does_and_needs_the_reference_of_the_approval()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm($"ليلي {number}", $"Night {number}"));
        var id = await server.Staff.AddAsync(CatalogCalls.RuleForm(type, null, Midnight(2)));
        var (person, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync($"{List}/{id}")).LinkOf("نشر الإصدار")!);
            Assert.Equal((200, "نشر الإصدار", ""), (page.Status, page.Title, page.Value("approvalReference")));
            Assert.Contains(DamascusTime.Write(Midnight(2)), page.Values);
            Assert.Contains("بعد النشر لا يمكن تعديل الإصدار ولا حذفه", page.Text, StringComparison.Ordinal);

            // C-08/AC-2.
            page = await browser.SaveAsync(("approvalReference", " "));
            Assert.Equal((400, "نشر الإصدار", "هذا الحقل مطلوب."), (page.Status, page.Title, page.ErrorOf("approvalReference")));
            Assert.Equal(FareRuleState.Draft, (await server.Staff.RuleAsync(id)).State);

            var answer = await browser.SaveAsync(("approvalReference", " ق  7/2027 "));
            Assert.Equal((303, List + "?done=published"), (answer.Status, answer.Location));
            Assert.Equal("نُشر الإصدار.", (await browser.OpenAsync(answer.Location!)).Notice);
            var rule = await server.Staff.RuleAsync(id);
            Assert.Equal((FareRuleState.Published, 1, "ق 7/2027"), (rule.State, rule.Number, rule.ApprovalReference));
            Assert.Equal([person.Id.ToString()], await server.Staff.QueryAsync<string>(
                $"SELECT body ->> 'actorId' FROM catalog.outbox_events WHERE body ->> 'subjectId' = '{id}' AND body ->> 'action' = 'catalog.fare_rule.published'"));

            // A draft can name its approval before. The page offers it then.
            var second = await server.Staff.AddAsync(CatalogCalls.RuleForm(type, null, Midnight(2), "A-9"));
            Assert.Equal("A-9", (await browser.OpenAsync($"{List}/{second}/publish")).Value("approvalReference"));
            page = await browser.SaveAsync();
            Assert.Equal((409, "نشر الإصدار", "A-9"), (page.Status, page.Title, page.Value("approvalReference")));
        }
    }

    [Fact]
    public async Task A_publication_without_a_start_in_the_future_marks_the_start()
    {
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var (none, past) = (await server.Staff.AddAsync(CatalogCalls.RuleForm(type)), await server.Staff.AddAsync(CatalogCalls.RuleForm(type, null, Midnight(-1))));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            foreach (var (id, arabic, english) in ((Guid, string, string)[])
            [
                (none, "هذا الحقل مطلوب.", "This field is required."), (past, "يجب أن يكون بدء السريان في المستقبل.", "The start must lie in the future."),
            ])
            {
                await browser.OpenAsync($"{List}/{id}/publish");
                foreach (var (language, words) in ((string, string)[])[("ar", arabic), ("en", english)])
                {
                    await browser.SendAsync("/admin/language", ("language", language));
                    var page = await browser.SaveAsync(("approvalReference", "A-1"));
                    Assert.Equal((400, true, "A-1"), (page.Status, page.Values.Contains(words), page.Value("approvalReference")));
                    // The way to the form, where the start is.
                    Assert.Contains($"href=\"{List}/{id}\"", page.Html, StringComparison.Ordinal);
                }
            }
        }
    }

    [Fact]
    public async Task A_publication_for_a_zone_that_overlaps_names_the_other_zone()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var south = await server.Staff.AddAsync(CatalogCalls.ZoneForm(FareRuleTests.Square(10, 36), $"الجنوب {number}", $"South {number}"));
        var north = await server.Staff.AddAsync(CatalogCalls.ZoneForm(FareRuleTests.Square(10.05, 36), $"الشمال {number}"));
        await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(type, south, Midnight(2)));
        var draft = await server.Staff.AddAsync(CatalogCalls.RuleForm(type, north, Midnight(2), "A-1"));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync($"{List}/{draft}/publish");
            var page = await browser.SaveAsync();
            Assert.Equal((409, "نشر الإصدار"), (page.Status, page.Title));
            Assert.EndsWith($"المنطقة الأخرى: \u2068الجنوب {number}\u2069", page.Refusal, StringComparison.Ordinal);

            await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.EndsWith($"The other zone: \u2068South {number}\u2069", (await browser.SaveAsync()).Refusal, StringComparison.Ordinal);
            Assert.Equal(FareRuleState.Draft, (await server.Staff.RuleAsync(draft)).State);
        }
    }

    [Fact]
    public async Task A_withdrawal_needs_a_reason_and_works_only_before_the_start()
    {
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        // So near that the session of the browser still lives when the version starts.
        var now = server.Staff.Clock.GetUtcNow();
        var soon = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute)).AddMinutes(2);
        var (first, second) = (await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(type, null, soon)), await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(type, null, Midnight(3))));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync($"{List}/{second}")).LinkOf("سحب الإصدار")!);
            Assert.Equal((200, "سحب الإصدار"), (page.Status, page.Title));
            page = await browser.SaveAsync(("reason", ""));
            Assert.Equal((400, "سحب الإصدار", "هذا الحقل مطلوب."), (page.Status, page.Title, page.ErrorOf("reason")));

            var answer = await browser.SaveAsync(("reason", "خطأ في سعر الدقيقة"));
            Assert.Equal((303, List + "?done=withdrawn"), (answer.Status, answer.Location));
            Assert.Equal("سُحب الإصدار.", (await browser.OpenAsync(answer.Location!)).Notice);
            page = await browser.OpenAsync($"{List}/{second}");
            Assert.Equal(("2", "مسحوب", "خطأ في سعر الدقيقة"), (page.Values[2], page.Values[3], page.Values[^1]));
            Assert.Null(page.LinkOf("سحب الإصدار"));
            Assert.NotNull(page.LinkOf("مسودة جديدة من هذا الإصدار"));

            // The page was open when the version started.
            await browser.OpenAsync($"{List}/{first}/withdraw");
            server.Staff.Clock.Advance(soon - server.Staff.Clock.GetUtcNow());
            page = await browser.SaveAsync(("reason", "متأخر"));
            Assert.Equal((409, "إصدار من قاعدة الأجرة", "سارٍ"), (page.Status, page.Title, page.Values[3]));
            Assert.StartsWith("بدأ سريان الإصدار", page.Refusal, StringComparison.Ordinal);
            Assert.Equal((303, $"{List}/{first}"), ((await browser.GetAsync($"{List}/{first}/withdraw")).Status, browser.Page.Location));
            Assert.Null((await browser.OpenAsync($"{List}/{first}")).LinkOf("سحب الإصدار"));
        }
    }

    [Theory]
    [InlineData("SystemAdmin", true, true)]
    [InlineData("OperationsSupervisor", false, false)]
    [InlineData("Accountant", true, false)]
    [InlineData("CustomerService", false, false)]
    [InlineData("Auditor", false, false)]
    public async Task Each_role_prepares_and_publishes_what_its_permissions_say(string role, bool mayPrepare, bool mayPublish)
    {
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var (draft, published) = (await server.Staff.AddAsync(CatalogCalls.RuleForm(type, null, Midnight(2), "A-1")), await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(type, null, Midnight(3))));
        var (person, browser) = await server.SignInAsync(role);
        using (browser)
        {
            Assert.Equal((mayPrepare, true), ((await browser.OpenAsync(List)).LinkOf("مسودة قاعدة أجرة جديدة") is not null, browser.Page.Rows.Count > 0));
            var page = await browser.OpenAsync($"{List}/{draft}");
            Assert.Equal((mayPrepare, mayPublish), (page.Forms.Any(form => form.IsInTheMiddle), page.LinkOf("نشر الإصدار") is not null));
            page = await browser.OpenAsync($"{List}/{published}");
            Assert.Equal((false, mayPublish, mayPrepare), (page.Forms.Any(form => form.IsInTheMiddle), page.LinkOf("سحب الإصدار") is not null, page.LinkOf("مسودة جديدة من هذا الإصدار") is not null));

            var before = (await StateAsync(draft), await StateAsync(published));
            await browser.OpenAsync("/admin");
            Assert.NotNull(browser.Page.LinkOf("قواعد الأجرة"));
            var token = browser.Page.Forms[0].Hidden.Single(field => field.Name == "__RequestVerificationToken");
            foreach (var (address, action, field) in ((string, string, string)[])[($"{List}/{draft}/publish", "publish", "approvalReference"), ($"{List}/{published}/withdraw", "withdraw", "reason")])
            {
                Assert.Equal((address, mayPublish ? 200 : 303), (address, (await browser.GetAsync(address)).Status));
                if (!mayPublish)
                {
                    // F-15/AC-6 and C-08/AC-5: the request is refused, stands in the audit log, and changes nothing.
                    Assert.Equal("/admin/access-denied", (await browser.PostAsync(address, token, ("rowVersion", "1"), (field, "A-1"))).Location);
                    Assert.Contains($"POST {List}/{{id:guid}}/{action} missing_permissions=>{Permissions.Catalog.FareRulePublish}", await server.RefusalsAsync(person));
                }
            }

            Assert.Equal(before, (await StateAsync(draft), await StateAsync(published)));
        }
    }

    // The other pages of the catalog (AC-15-q)

    [Fact]
    public async Task The_list_of_the_service_types_says_which_one_has_no_price_now()
    {
        var number = CatalogCalls.NewNumber();
        var (now, tomorrow, never, off) = (await TypeAsync("أ", 1), await TypeAsync("ب", 2), await TypeAsync("ج", 3), await TypeAsync("د", 4, isActive: false));
        await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(now, null, Midnight(1)));
        await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(tomorrow, null, Midnight(2)));
        await server.Staff.AddAsync(CatalogCalls.RuleForm(never, null, Midnight(1), "A-1"));
        server.Staff.Clock.Advance(Midnight(1) - server.Staff.Clock.GetUtcNow());
        var (_, browser) = await server.SignInAsync("Auditor");
        using (browser)
        {
            const string NoPrice = "مفعّل لا يراه الركاب بعد، لأنه بلا قاعدة أجرة سارية.";
            var page = await browser.OpenAsync($"{PanelRoutes.ServiceTypes}?text={number}");
            Assert.Equal(["مفعّل", NoPrice, NoPrice, "موقوف"], page.Rows.Select(row => row[^1]));
        }

        Assert.False((await server.Staff.TypeAsync(off)).HasFareRule);

        Task<Guid> TypeAsync(string name, int order, bool isActive = true) =>
            server.Staff.AddAsync(CatalogCalls.TypeForm($"{name} {number}", $"{name} {number}", order: order, isActive: isActive));
    }

    [Fact]
    public async Task A_zone_that_would_overlap_is_refused_with_the_name_of_the_other_one()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm());
        var (west, east) = (
            await server.Staff.AddAsync(CatalogCalls.ZoneForm(FareRuleTests.Square(12, 36), $"الغرب {number}", $"West {number}")),
            await server.Staff.AddAsync(CatalogCalls.ZoneForm(FareRuleTests.Square(12, 36.2), $"الشرق {number}")));
        await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(type, west, Midnight(2)));
        await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(type, east, Midnight(3)));
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            const string Corners = "12, 36.05\n12, 36.15\n12.1, 36.15\n12.1, 36.05";
            await browser.OpenAsync($"{PanelRoutes.Zones}/{east}");
            var page = await browser.SaveAsync(("corners", Corners));
            // F-15/AC-9. What was drawn stays.
            Assert.Equal((409, "المنطقة", Corners), (page.Status, page.Title, page.Value("corners")));
            Assert.EndsWith($"المنطقة الأخرى: \u2068الغرب {number}\u2069", page.Refusal, StringComparison.Ordinal);

            // Switched off it may lie there, and the switch is refused after that.
            Assert.Equal(303, (await browser.SaveAsync(("active", null))).Status);
            await browser.OpenAsync("/admin");
            await browser.SendAsync("/admin/language", ("language", "en"));
            await browser.OpenAsync($"{PanelRoutes.Zones}?text={number}");
            page = await browser.SendAsync($"{PanelRoutes.Zones}/{east}/active", ("active", "on"));
            Assert.Equal((409, "Zone", null), (page.Status, page.Title, page.Value("active")));
            Assert.EndsWith($"The other zone: \u2068West {number}\u2069", page.Refusal, StringComparison.Ordinal);

            // A zone and a service type that a version names are not deleted, and the page says what names them.
            foreach (var address in (string[])[$"{PanelRoutes.Zones}/{west}/delete", $"{PanelRoutes.ServiceTypes}/{type}/delete"])
            {
                await browser.OpenAsync(address);
                page = await browser.SendAsync(address);
                Assert.Equal((address, 409), (address, page.Status));
                Assert.EndsWith(" A record that something uses cannot be deleted. A fare rule uses it.", page.Refusal, StringComparison.Ordinal);
            }
        }
    }

    // The languages

    [Fact]
    public async Task Every_page_has_its_direction_Western_digits_and_no_script()
    {
        var number = CatalogCalls.NewNumber();
        var type = await server.Staff.AddAsync(CatalogCalls.TypeForm($"مريح {number}", $"Comfort {number}"));
        var (draft, published) = (await server.Staff.AddAsync(CatalogCalls.RuleForm(type, null, Midnight(2), $"مرجع {number}")), await server.Staff.AddPublishedAsync(CatalogCalls.RuleForm(type, null, Midnight(3))));
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            foreach (var (language, direction, words) in ((string, string, string)[])[("ar", "rtl", "إلى 100000000 SYP، بمنزلتين عشريتين"), ("en", "ltr", "to 100000000 SYP, with at most two decimals")])
            {
                await browser.SendAsync("/admin/language", ("language", language), ("returnTo", "/admin"));
                foreach (var address in (string[])[$"{List}?serviceType={type}", $"{List}/new", $"{List}/{draft}", $"{List}/{draft}/delete", $"{List}/{draft}/publish", $"{List}/{published}", $"{List}/{published}/withdraw"])
                {
                    var page = await browser.OpenAsync(address);
                    Assert.Equal((address, 200), (address, page.Status));
                    Assert.Contains($"""<html lang="{language}" dir="{direction}">""", page.Html, StringComparison.Ordinal);
                    Assert.DoesNotMatch("<script|<style|style=|javascript:", page.Html);
                    Assert.DoesNotMatch("[٠-٩۰-۹]", page.Text);
                    Assert.Equal(MapPageTests.PolicyWithoutMap, Assert.Single(page.Headers.GetValues("Content-Security-Policy")));
                    // A name, an amount and a moment stand in an element of their own, a field, or a line of a list.
                    var html = WebUtility.HtmlDecode(page.Html);
                    Assert.All(
                        Regex.Matches(html, $@"(مريح|Comfort|مرجع) {number}|(?<=>)[0-9.]+ SYP|(?<=>){Regex.Escape(DamascusTime.Write(Midnight(2)))}"),
                        found => Assert.Matches("""(<bdi>|dir="auto"[^>]* value="|<option [^>]*>\u2068?)$""", html[..found.Index]));
                }

                Assert.Contains(words, (await browser.OpenAsync($"{List}/new")).Text, StringComparison.Ordinal);
                // An amount, a day and a time run from left to right, with the keyboard that has the digits.
                Assert.Matches("""type="text" dir="ltr" inputmode="decimal" """.TrimEnd(), browser.Page.Input("flagFall"));
                Assert.Matches("""type="text" dir="ltr" """.TrimEnd(), browser.Page.Input("effectiveFrom"));
            }
        }
    }

    private static readonly string[] Names = ["serviceType", "zone", "flagFall", "pricePerKm", "pricePerMinute", "minimumFare", "rounding", "effectiveFrom", "effectiveTime", "approvalReference"];

    /// <summary>The beginning of a day in Damascus, counted from the day of the clock.</summary>
    private DateTimeOffset Midnight(int days) =>
        DamascusTime.MomentOf(DamascusTime.Of(server.Staff.Clock.GetUtcNow()).Day.AddDays(days), TimeOnly.MinValue);

    private static IEnumerable<string?> FormOf(Page page) => Names.Select(page.Value);

    private static Guid IdOf(Page page) => Guid.Parse(page.Address.Split('/')[^1]);

    /// <summary>A form without a mistake, but for what a test changes.</summary>
    private static (string, string?)[] Right(Guid type, params (string Name, string? Value)[] changes) =>
    [
        .. new (string Name, string? Value)[]
        {
            ("serviceType", type.ToString()), ("zone", "all"), ("flagFall", "100"), ("pricePerKm", "20"), ("pricePerMinute", "5"), ("minimumFare", "150"), ("rounding", "10"),
            ("effectiveFrom", ""), ("effectiveTime", "00:00"), ("approvalReference", ""),
        }.Where(field => !changes.Any(change => change.Name == field.Name)),
        .. changes,
    ];

    private async Task<string> StateAsync(Guid id) => Assert.Single(await server.Staff.QueryAsync<string>(
        $"SELECT row_to_json(row)::text FROM catalog.fare_rule_versions row WHERE id = '{id}'"));
}
