using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;
using Taxi.Shared.Panel;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>AC-19-q: the page of the notification texts (PLAN-19 section 3.14). Each test changes a kind of its own.</summary>
public sealed class NotificationTextPageTests(PanelServer server) : IClassFixture<PanelServer>
{
    private const string List = PanelRoutes.NotificationTexts;
    private const string Accepted = "ntf.trip_accepted_rider";
    private const string Arrived = "ntf.driver_arrived_rider";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Only_a_role_with_the_permission_sees_and_changes_the_texts()
    {
        foreach (var (role, _) in RoleTable.Roles)
        {
            var may = RoleTable.Of(role).Contains(Permissions.Messaging.TemplateManage);
            var (_, browser) = await server.SignInAsync(role);
            using (browser)
            {
                var home = await browser.OpenAsync(PanelRoutes.Home);
                Assert.Equal((role, may ? List : null), (role, home.LinkOf("نصوص الإشعارات")));
                foreach (var address in (string[])[List, $"{List}/{Arrived}"])
                {
                    var page = await browser.GetAsync(address);
                    Assert.Equal((role, may ? 200 : 303), (role, page.Status));
                    Assert.Equal(may ? null : PanelRoutes.AccessDenied, page.Location?.Split('?')[0]);
                }
            }
        }

        Assert.Equal(["SystemAdmin"], RoleTable.Roles.Where(role => RoleTable.Of(role.Name).Contains(Permissions.Messaging.TemplateManage)).Select(role => role.Name));
        // The service asks for itself too.
        var without = CatalogCalls.Without(Permissions.Messaging.TemplateManage);
        foreach (var call in (Func<INotificationTexts, Task>[])
        [
            texts => texts.ListAsync(without, Cancellation),
            texts => texts.GetAsync(without, Arrived, Cancellation),
            texts => texts.ChangeAsync(without, Arrived, new(), 0, Cancellation),
            texts => texts.ResetAsync(without, Arrived, 0, Cancellation),
        ])
        {
            Assert.Equal("common.permission_denied", (await Assert.ThrowsAsync<AppException>(() => server.Staff.CallAsync(call))).Error.Code);
        }
    }

    [Fact]
    public async Task The_list_has_every_kind_in_the_order_of_the_specification()
    {
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var page = await browser.OpenAsync(List);

            Assert.Equal((200, "نصوص الإشعارات"), (page.Status, page.Title));
            Assert.Equal(NotificationKinds.All.Select(kind => kind.Event.Arabic), page.Rows.Select(row => row[0]));
            Assert.Equal(
                ["طلب شخص رمز التحقق", "صاحب الرقم", "رسالة نصية", "رمز التحقق: {code}. صالح لمدة {minutes}. لا تشاركه مع أحد.", "Verification code: {code}. Valid for {minutes}. Do not share it.", "أصلي"],
                page.Rows[0]);
            Assert.Equal(("السائق", "إشعار الهاتف"), (page.Rows[13][1], page.Rows[13][2]));
            Assert.Equal(("من يسند الرحلات من الموظفين", "الصفحة المفتوحة"), (page.Rows[14][1], page.Rows[14][2]));
            Assert.Equal(("صاحب الرقم", "رسالة نصية"), (page.Rows[1][1], page.Rows[1][2]));
            Assert.Equal(("الزبون", "رسالة نصية"), (page.Rows[2][1], page.Rows[2][2]));

            page = await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.Equal((List, "Notification texts"), (page.Address, page.Title));
            Assert.Equal(NotificationKinds.All.Select(kind => kind.Event.English), page.Rows.Select(row => row[0]));
            Assert.Equal(["Rider", "Open app Push"], page.Rows[3].Skip(1).Take(2).Select(words => string.Join(' ', words.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries))));
        }
    }

    [Fact]
    public async Task The_form_shows_the_values_with_their_examples_and_how_the_texts_look()
    {
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var page = await browser.OpenAsync((await browser.OpenAsync(List)).LinkOf("قبِل سائق الرحلة")!);

            Assert.Equal((200, "نص إشعار", $"{List}/{Accepted}"), (page.Status, page.Title, page.Address));
            Assert.Equal(["قبِل سائق الرحلة", "الزبون", "التطبيق المفتوح إشعار الهاتف"], page.Values);
            Assert.Equal(
                ("قبِل السائق[ {driverName}] رحلتك[، ويصل خلال {minutes}].", "Your driver[ {driverName}] accepted your trip[ and arrives in {minutes}]."),
                (page.Value("arabic"), page.Value("english")));
            Assert.Equal(
                [
                    ["{driverName}", "أحمد", "اختيارية، بين [ ]"],
                    ["{minutes}", "5 دقائق", "اختيارية، بين [ ]"],
                    ["في قائمة الإشعارات", "قبِل السائق أحمد رحلتك، ويصل خلال 5 دقائق.", "Your driver Ahmad accepted your trip and arrives in 5 minutes."],
                    // A push names nobody.
                    ["كإشعار هاتف", "قبِل السائق رحلتك، ويصل خلال 5 دقائق.", "Your driver accepted your trip and arrives in 5 minutes."],
                    ["عدد الرسائل النصية", "1", "1"],
                ],
                page.Rows);
            Assert.Null(page.LinkOf("العودة إلى النص الأصلي"));

            // A code goes by SMS alone, and its values are needed.
            page = await browser.OpenAsync($"{List}/ntf.otp_code");
            Assert.Equal(["{code} 123456 لازمة", "{minutes} 5 دقائق لازمة"], page.Rows.Take(2).Select(row => string.Join(' ', row)));
            Assert.Equal(["النص", "عدد الرسائل النصية"], page.Rows.Skip(2).Select(row => row[0]));
            Assert.Contains("لا قيم لهذا الإشعار.", (await browser.OpenAsync($"{List}/{Arrived}")).Text, StringComparison.Ordinal);
            Assert.Equal(404, (await browser.OpenAsync($"{List}/ntf.nothing")).Status);
        }
    }

    [Fact]
    public async Task A_change_counts_at_once_has_one_audit_entry_and_goes_back_to_the_default()
    {
        const string Kind = "ntf.trip_ended_rider";
        const string Written = "وصلت. الأجرة <b>{amount}</b> & شكراً.";
        var (person, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            await browser.OpenAsync($"{List}/{Kind}");
            var answer = await browser.SaveAsync(("arabic", $"  {Written} "));
            Assert.Equal((303, List + "?done=changed"), (answer.Status, answer.Location));
            var page = await browser.OpenAsync(answer.Location!);
            var row = Assert.Single(page.Rows, row => row[0] == "انتهت الرحلة");
            Assert.Equal(("حُفظ التغيير.", Written, "Your trip has ended. Final fare {amount}.", "معدّل"), (page.Notice, row[3], row[4], row[5]));
            // As it was typed, and never as a part of the page.
            Assert.Contains("&lt;b&gt;{amount}&lt;/b&gt; &amp;", page.Html, StringComparison.Ordinal);
            Assert.DoesNotContain("<b>{amount}", page.Html, StringComparison.Ordinal);

            page = await browser.OpenAsync($"{List}/{Kind}");
            Assert.Equal((Written, "1"), (page.Value("arabic"), page.Value("rowVersion")));
            Assert.Equal("وصلت. الأجرة <b>25000 SYP</b> & شكراً.", page.Rows[1][1]);

            // The same texts again are no change.
            Assert.Equal(303, (await browser.SaveAsync()).Status);
            Assert.Equal("1", (await browser.OpenAsync($"{List}/{Kind}")).Value("rowVersion"));
            Assert.Equal([$"{person.Id} arabic: انتهت الرحلة. الأجرة النهائية {{amount}}. > {Written} | english: Your trip has ended. Final fare {{amount}}. > Your trip has ended. Final fare {{amount}}."], await AuditAsync(Kind));

            page = await browser.OpenAsync(browser.Page.LinkOf("العودة إلى النص الأصلي")!);
            Assert.Equal((200, "العودة إلى النص الأصلي"), (page.Status, page.Title));
            Assert.Equal(["انتهت الرحلة", Written, "انتهت الرحلة. الأجرة النهائية {amount}."], page.Values.Take(3));
            page = await browser.SendAsync($"{List}/{Kind}/default");
            Assert.Equal((200, "عاد النص الأصلي."), (page.Status, page.Notice));
            Assert.Equal("أصلي", Assert.Single(page.Rows, row => row[0] == "انتهت الرحلة")[5]);
            Assert.Equal(2, (await AuditAsync(Kind)).Count);

            // There is nothing to go back to any more.
            Assert.Equal((200, "نص إشعار"), ((await browser.OpenAsync($"{List}/{Kind}/default")).Status, browser.Page.Title));

            // Whoever types the default himself has the default, and no text of his own beside it.
            Assert.Equal(303, (await browser.SaveAsync(("arabic", Written))).Status);
            await browser.OpenAsync($"{List}/{Kind}");
            Assert.Equal(303, (await browser.SaveAsync(("arabic", "انتهت الرحلة. الأجرة النهائية {amount}."))).Status);
            Assert.Equal("أصلي", Assert.Single((await browser.OpenAsync(List)).Rows, row => row[0] == "انتهت الرحلة")[5]);
        }
    }

    [Theory]
    [InlineData("ntf.trip_completed_rider", "تم {total}.", "لا قيمة باسم {total} في هذا الإشعار.")]
    [InlineData("ntf.otp_code", "رمزك صالح لمدة {minutes}.", "القيمة {code} لازمة في هذا النص.")]
    [InlineData(Accepted, "قبِل السائق {driverName} رحلتك.", "القيمة {driverName} قد لا تُعرف، فيجب أن تكون بين قوسين مربعين.")]
    [InlineData(Accepted, "قبِل السائق[ {driverName} رحلتك.", "كل قوس يُفتح ويُغلق، ولا قوس داخل قوس.")]
    [InlineData(Accepted, "قبِل السائق[ {driverName}[ x]] رحلتك.", "كل قوس يُفتح ويُغلق، ولا قوس داخل قوس.")]
    [InlineData(Accepted, "قبِل السائق[ الآن] رحلتك.", "بين القوسين المربعين قيمة واحدة على الأقل.")]
    [InlineData(Accepted, "[{driverName}]", "يبقى شيء من النص خارج الأقواس المربعة.")]
    [InlineData(Accepted, "قبِل السائق\nرحلتك.", "النص سطر واحد بلا رموز تحكم.")]
    [InlineData(Accepted, "x*201", "القيمة المسموحة من 1 إلى 200.")]
    [InlineData(Accepted, "س*180", "النص أطول من رسالتين نصيتين مع أطول القيم.")]
    [InlineData(Accepted, "", "هذا الحقل مطلوب.")]
    [InlineData(Accepted, "   ", "هذا الحقل مطلوب.")]
    public async Task A_text_that_the_kind_cannot_have_is_refused_and_what_was_typed_stays(string kind, string typed, string error)
    {
        typed = typed.Split('*') is [var sign, var times] ? string.Concat(Enumerable.Repeat(sign, int.Parse(times, System.Globalization.CultureInfo.InvariantCulture))) : typed;
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var english = (await browser.OpenAsync($"{List}/{kind}")).Value("english")!.Replace('.', '!');
            var page = await browser.SaveAsync(("arabic", typed), ("english", english));

            Assert.Equal((400, "نص إشعار", error), (page.Status, page.Title, page.ErrorOf("arabic")));
            Assert.Null(page.ErrorOf("english"));
            Assert.Equal((typed, english), (page.Value("arabic"), page.Value("english")));
            Assert.NotNull(page.Refusal);
            Assert.Equal([], await AuditAsync(kind));

            // Both wrong texts are marked at once.
            page = await browser.SaveAsync(("english", "{"));
            Assert.Equal((400, error), (page.Status, page.ErrorOf("arabic")));
            Assert.NotNull(page.ErrorOf("english"));
        }
    }

    [Fact]
    public async Task A_stale_save_shows_what_is_stored_now_and_of_two_first_changes_one_wins()
    {
        const string Kind = "ntf.trip_no_driver_rider";
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var old = await browser.OpenAsync($"{List}/{Kind}");
            Assert.Equal(303, (await browser.SaveAsync(("arabic", "لا سائق الآن."))).Status);
            browser.Return(old);

            var page = await browser.SaveAsync(("arabic", "نص آخر."));

            Assert.Equal((409, "لا سائق الآن.", "1"), (page.Status, page.Value("arabic"), page.Value("rowVersion")));
            Assert.NotNull(page.Refusal);
            Assert.Single(await AuditAsync(Kind));

            // The step back is as strict.
            var question = await browser.OpenAsync($"{List}/{Kind}/default");
            await browser.OpenAsync($"{List}/{Kind}");
            Assert.Equal(303, (await browser.SaveAsync(("arabic", "لا سائق قريب."))).Status);
            browser.Return(question);
            Assert.Equal((409, "لا سائق قريب."), ((await browser.SendAsync($"{List}/{Kind}/default")).Status, browser.Page.Value("arabic")));
        }

        const string Other = "ntf.trip_searching_again_rider";
        var staff = CatalogCalls.StaffWith(Permissions.Messaging.TemplateManage);
        var answers = await Task.WhenAll(Enumerable.Range(1, 8).Select(number => Task.Run(() => server.Staff.CallAsync<INotificationTexts, string>(async texts =>
        {
            try
            {
                await texts.ChangeAsync(staff, Other, new() { Arabic = $"نص {number}.", English = "Text." }, 0, Cancellation);
                return "";
            }
            catch (AppException refusal)
            {
                return refusal.Error.Code;
            }
        }))));
        Assert.Equal((1, 7), (answers.Count(answer => answer.Length == 0), answers.Count(answer => answer == "common.version_conflict")));
        Assert.Single(await AuditAsync(Other));
    }

    [Fact]
    public async Task A_text_that_no_longer_passes_is_not_in_use_and_the_page_says_so()
    {
        const string Kind = "ntf.trip_cancelled_driver";
        await server.Staff.QueryAsync<int>(
            $$"""INSERT INTO messaging.notification_texts (kind, arabic, english, row_version) VALUES ('{{Kind}}', 'أُلغيت {old}.', 'It is over.', 3) RETURNING 1""");
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var row = Assert.Single((await browser.OpenAsync(List)).Rows, row => row[0] == "ألغى الزبون أو الإدارة رحلة لها سائق");
            Assert.Equal(("أُلغيت الرحلة.[ السبب: {reason}.]", "It is over.", "معدّل ولا يُستخدم"), (row[3], row[4], row[5]));

            var page = await browser.OpenAsync($"{List}/{Kind}");
            Assert.Equal((200, "أُلغيت {old}.", "لا قيمة باسم {old} في هذا الإشعار."), (page.Status, page.Value("arabic"), page.ErrorOf("arabic")));
            Assert.Contains("نص محفوظ لا يناسب الإصدار الجديد", page.Refusal, StringComparison.Ordinal);
            Assert.Equal("أُلغيت الرحلة. السبب: طلب مكرر.", page.Rows[1][1]);

            // A correction makes it count again.
            Assert.Equal(303, (await browser.SaveAsync(("arabic", "أُلغيت."))).Status);
            Assert.Equal("معدّل", Assert.Single((await browser.OpenAsync(List)).Rows, one => one[4] == "It is over.")[5]);
        }
    }

    /// <summary>AC-19-u at the page: what staff type stands in their audit entry, and in no line of the log at its finest level.</summary>
    [Fact]
    public async Task What_staff_type_is_in_no_line_of_the_log()
    {
        const string Address = $"{List}/ntf.trip_started_rider";
        var log = new CapturedLog();
        await using var host = server.Staff.Start(log.AddTo);
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"), host);

        await browser.OpenAsync(Address);
        Assert.Equal(400, (await browser.SaveAsync(("arabic", "زبرجد {nobody}"), ("english", "Malachite ["))).Status);
        Assert.Equal(303, (await browser.SaveAsync(("arabic", "ملكيت."), ("english", "Peridot."))).Status);
        await browser.OpenAsync($"{Address}/default");
        Assert.Equal(200, (await browser.SendAsync($"{Address}/default")).Status);

        foreach (var line in (string[])["POST admin/messages/texts/{kind} 400", "POST admin/messages/texts/{kind} 303", "INSERT INTO messaging.notification_texts"])
        {
            Assert.True(log.Lines.Any(entry => entry.Contains(line, StringComparison.Ordinal)), line);
        }

        Assert.All((string[])["زبرجد", "Malachite", "ملكيت", "Peridot"], part => Assert.False(
            log.Lines.Any(line => line.Contains(part, StringComparison.OrdinalIgnoreCase)), part));
        Assert.Contains("ملكيت", (await AuditAsync("ntf.trip_started_rider"))[0], StringComparison.Ordinal);
    }

    private Task<List<string>> AuditAsync(string kind) => server.Staff.QueryAsync<string>(
        $"""
        SELECT concat(body ->> 'actorId', ' ', (
            SELECT string_agg(concat(change ->> 'field', ': ', change -> 'before' ->> 0, ' > ', change -> 'after' ->> 0), ' | ')
            FROM jsonb_array_elements(body -> 'changes') AS change))
        FROM messaging.outbox_events WHERE body ->> 'action' = 'messaging.notification_text.changed' AND body ->> 'subjectId' = '{kind}' ORDER BY id
        """);
}
