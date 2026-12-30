using System.Globalization;
using System.Text.RegularExpressions;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.UnitTests;

/// <summary>The kinds and their texts, without a server (PLAN-19 sections 3.1, 3.3 and 3.14): AC-19-c and AC-19-f.</summary>
public sealed partial class NotificationTextTests
{
    private const string Specification = "docs/spec/07-notifications.md";

    /// <summary>The first keys are the first ten rows of PLAN-19 section 3.1, which stand in a list.</summary>
    private static readonly string[] Listed =
    [
        "ntf.trip_accepted_rider", "ntf.driver_arrived_rider", "ntf.trip_started_rider", "ntf.trip_ended_rider",
        "ntf.trip_completed_rider", "ntf.trip_no_driver_rider", "ntf.trip_searching_again_rider", "ntf.trip_cancelled_rider",
        "ntf.trip_cancelled_driver", "ntf.driver_offline_driver",
    ];

    public static TheoryData<string> Kinds => [.. NotificationKinds.All.Select(kind => kind.Key)];

    [Fact]
    public void The_kinds_are_rows_of_the_specification_in_its_order_with_their_readers_their_ways_and_their_texts()
    {
        var rows = Row().Matches(Repository.Read(Specification))
            .Select(row => (
                Key: row.Groups["key"].Value,
                Reader: row.Groups["reader"].Value,
                Ways: row.Groups["ways"].Value,
                Arabic: row.Groups["ar"].Value,
                English: row.Groups["en"].Value))
            .Where(row => NotificationKinds.Find(row.Key) is not null).ToList();

        Assert.Equal(
            rows,
            NotificationKinds.All.Select(kind => (kind.Key, ReaderOf(kind), WaysOf(kind), kind.Default.Arabic, kind.Default.English)));
        Assert.Equal(15, rows.Count);
    }

    [Fact]
    public void The_list_and_the_sms_take_the_kinds_of_the_plan()
    {
        Assert.Equal(Listed, NotificationKinds.All.Where(kind => kind.IsListed).Select(kind => kind.Key));
        // All of them but the start of a ride, which has no push.
        Assert.Equal(
            Listed.Where(key => key != "ntf.trip_started_rider"),
            NotificationKinds.All.Where(kind => kind.MayFollowBySms).Select(kind => kind.Key));
        Assert.Null(NotificationKinds.Find("ntf.nothing"));
    }

    [Theory]
    [InlineData(1, "دقيقة واحدة", "1 minute")]
    [InlineData(2, "دقيقتين", "2 minutes")]
    [InlineData(3, "3 دقائق", "3 minutes")]
    [InlineData(10, "10 دقائق", "10 minutes")]
    [InlineData(11, "11 دقيقة", "11 minutes")]
    [InlineData(99, "99 دقيقة", "99 minutes")]
    [InlineData(100, "100 دقيقة", "100 minutes")]
    [InlineData(101, "101 دقيقة", "101 minutes")]
    [InlineData(102, "102 دقيقة", "102 minutes")]
    [InlineData(103, "103 دقائق", "103 minutes")]
    [InlineData(110, "110 دقائق", "110 minutes")]
    [InlineData(111, "111 دقيقة", "111 minutes")]
    [InlineData(1500, "1500 دقيقة", "1500 minutes")]
    public void A_number_of_minutes_comes_with_its_noun(int count, string arabic, string english) =>
        Everywhere(() => Assert.Equal(new LocalizedText(arabic, english), TextForms.Minutes(count)));

    [Theory]
    [InlineData(0, "1 minute")]
    [InlineData(1, "1 minute")]
    [InlineData(60, "1 minute")]
    [InlineData(61, "2 minutes")]
    [InlineData(120, "2 minutes")]
    [InlineData(121, "3 minutes")]
    public void An_arrival_time_is_rounded_up_and_is_one_minute_at_least(int seconds, string english) =>
        Everywhere(() => Assert.Equal(english, TextForms.Arrival(seconds).English));

    [Theory]
    [InlineData("25000", "25000 SYP")]
    [InlineData("25000.00", "25000 SYP")]
    [InlineData("0", "0 SYP")]
    [InlineData("1234.5", "1234.50 SYP")]
    [InlineData("9999999999999999.99", "9999999999999999.99 SYP")]
    public void An_amount_has_its_currency_and_its_cents_when_there_are_any(string amount, string expected) =>
        Everywhere(() => Assert.Equal(
            new LocalizedText(expected, expected),
            TextForms.Amount(new Money(decimal.Parse(amount, CultureInfo.InvariantCulture), "SYP"))));

    [Fact]
    public void Each_text_with_its_values_and_without_each_value_that_can_be_missing_reads_well()
    {
        var examples = new[]
        {
            ("ntf.otp_code", "", "رمز التحقق: 123456. صالح لمدة 5 دقائق. لا تشاركه مع أحد.", "Verification code: 123456. Valid for 5 minutes. Do not share it."),
            ("ntf.account_deletion_code", "", "رمز حذف حسابك: 123456. صالح لمدة 5 دقائق. لا تشاركه مع أحد.", "Code to delete your account: 123456. Valid for 5 minutes. Do not share it."),
            ("ntf.trip_code_rider", "", "رمز رحلتك 1234. أعطه للسائق أحمد عند الركوب. المركبة 123456.", "Your trip code: 1234. Give it to the driver Ahmad at pickup. Vehicle 123456."),
            ("ntf.trip_code_rider", "driverName", "رمز رحلتك 1234. أعطه للسائق عند الركوب. المركبة 123456.", "Your trip code: 1234. Give it to the driver at pickup. Vehicle 123456."),
            ("ntf.trip_code_rider", "plate", "رمز رحلتك 1234. أعطه للسائق أحمد عند الركوب.", "Your trip code: 1234. Give it to the driver Ahmad at pickup."),
            ("ntf.trip_code_rider", "driverName,plate", "رمز رحلتك 1234. أعطه للسائق عند الركوب.", "Your trip code: 1234. Give it to the driver at pickup."),
            ("ntf.trip_accepted_rider", "", "قبِل السائق أحمد رحلتك، ويصل خلال 5 دقائق.", "Your driver Ahmad accepted your trip and arrives in 5 minutes."),
            ("ntf.trip_accepted_rider", "driverName", "قبِل السائق رحلتك، ويصل خلال 5 دقائق.", "Your driver accepted your trip and arrives in 5 minutes."),
            ("ntf.trip_accepted_rider", "minutes", "قبِل السائق أحمد رحلتك.", "Your driver Ahmad accepted your trip."),
            ("ntf.trip_accepted_rider", "driverName,minutes", "قبِل السائق رحلتك.", "Your driver accepted your trip."),
            ("ntf.trip_ended_rider", "", "انتهت الرحلة. الأجرة النهائية 25000 SYP.", "Your trip has ended. Final fare 25000 SYP."),
            ("ntf.trip_cancelled_rider", "", "ألغت الإدارة رحلتك. السبب: طلب مكرر.", "The company cancelled your trip. Reason: Duplicate request."),
            ("ntf.trip_cancelled_rider", "reason", "ألغت الإدارة رحلتك.", "The company cancelled your trip."),
            ("ntf.trip_cancelled_driver", "", "أُلغيت الرحلة. السبب: طلب مكرر.", "The trip was cancelled. Reason: Duplicate request."),
            ("ntf.trip_cancelled_driver", "reason", "أُلغيت الرحلة.", "The trip was cancelled."),
            ("ntf.offer_new_driver", "", "رحلة جديدة على بعد 5 دقائق.", "New trip, 5 minutes away."),
            ("ntf.offer_new_driver", "minutes", "رحلة جديدة.", "New trip."),
            ("ntf.trip_needs_attention_staff", "", "الرحلة 1024 تحتاج إلى متابعة: الدفع غير مؤكد.", "Trip 1024 needs attention: the payment is not confirmed."),
            ("ntf.trip_needs_attention_staff", "tripNumber", "الرحلة تحتاج إلى متابعة: الدفع غير مؤكد.", "Trip needs attention: the payment is not confirmed."),
        };

        Everywhere(() =>
        {
            foreach (var (key, missing, arabic, english) in examples)
            {
                Assert.Equal((arabic, english), (Fill(key, missing.Split(','), Language.Arabic), Fill(key, missing.Split(','), Language.English)));
            }

            // Every other text has no value.
            var covered = examples.Select(example => example.Item1).ToHashSet(StringComparer.Ordinal);
            foreach (var kind in NotificationKinds.All.Where(kind => !covered.Contains(kind.Key)))
            {
                Assert.Empty(kind.Values);
                Assert.Equal((kind.Default.Arabic, kind.Default.English), (Fill(kind.Key, [], Language.Arabic), Fill(kind.Key, [], Language.English)));
            }
        });
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void No_text_has_a_hole_whatever_is_missing(string key)
    {
        var kind = NotificationKinds.Find(key)!;
        var free = kind.Values.Where(value => value.CanBeMissing).Select(value => value.Name).ToList();
        for (var choice = 0; choice < 1 << free.Count; choice++)
        {
            var missing = free.Where((_, place) => (choice & (1 << place)) != 0).ToArray();
            foreach (var text in new[] { Fill(key, missing, Language.Arabic), Fill(key, missing, Language.English) })
            {
                Assert.DoesNotMatch(@"\s\s|^\s|\s$|\s[.,،:]|[.,،:]{2}|[\[\]{}]", text);
                Assert.EndsWith(".", text, StringComparison.Ordinal);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void A_text_needs_two_sms_at_most_with_its_longest_values_and_the_code_one(string key)
    {
        var kind = NotificationKinds.Find(key)!;
        var most = key == SmsKinds.VerificationCode ? 1 : 2;

        Assert.All(Enum.GetValues<Language>(), language =>
            Assert.InRange(SmsLength.Of(NotificationTexts.DefaultOf(kind, language).Fill(kind.LongestValues, language)), 1, most));
    }

    [Theory]
    [InlineData(4, 20, 1)]
    [InlineData(4, 21, 2)]
    [InlineData(6, 18, 1)]
    [InlineData(6, 19, 2)]
    public void The_code_of_a_trip_needs_one_sms_with_a_usual_name_and_plate(int digits, int nameAndPlate, int messages)
    {
        // The name stands for both: the text gives each of them one sign more, the space before it.
        var values = new Dictionary<string, LocalizedText>(StringComparer.Ordinal)
        {
            [NotificationKinds.Code] = TextForms.Same(new string('1', digits)),
            [NotificationKinds.DriverName] = TextForms.Same(new string('س', nameAndPlate - 6)),
            [NotificationKinds.Plate] = TextForms.Same("123456"),
        };

        Assert.Equal(messages, SmsLength.Of(NotificationTexts.DefaultOf(NotificationKinds.TripCode, Language.Arabic).Fill(values, Language.Arabic)));
    }

    [Theory]
    [InlineData("a", 160, 1)]
    [InlineData("a", 161, 2)]
    [InlineData("a", 306, 2)]
    [InlineData("a", 307, 3)]
    // Two places in the small alphabet.
    [InlineData("€", 80, 1)]
    [InlineData("€", 81, 2)]
    [InlineData("س", 70, 1)]
    [InlineData("س", 71, 2)]
    [InlineData("س", 134, 2)]
    [InlineData("س", 135, 3)]
    public void An_sms_has_so_many_signs(string sign, int count, int messages) =>
        Assert.Equal(messages, SmsLength.Of(string.Concat(Enumerable.Repeat(sign, count))));

    [Theory]
    [InlineData(CancellationReason.RiderChangedMind, null, "غيّر الزبون رأيه", "The rider changed their mind")]
    [InlineData(CancellationReason.RiderDriverLate, null, "قال الزبون إنك تأخرت", "The rider said that you were late")]
    [InlineData(CancellationReason.RiderWrongAddress, null, "أدخل الزبون عنواناً غير صحيح", "The rider entered a wrong address")]
    [InlineData(CancellationReason.RiderDriverAsked, null, "قال الزبون إنك طلبت الإلغاء", "The rider said that you asked to cancel")]
    [InlineData(CancellationReason.AdminRiderNoShow, "You did not come to the pickup point", "لم يحضر الزبون", "The rider did not show up")]
    [InlineData(CancellationReason.AdminRiderRequest, "At your request", "بطلب من الزبون", "At the rider's request")]
    [InlineData(CancellationReason.AdminSafety, "Safety", "سبب يتعلق بالسلامة", "Safety")]
    [InlineData(CancellationReason.AdminDuplicate, "Duplicate request", "طلب مكرر", "Duplicate request")]
    public void A_reason_is_told_in_the_words_of_its_reader(CancellationReason reason, string? rider, string driverArabic, string driver)
    {
        Assert.Equal(rider, CancellationReasons.ToldTo(TripActorKind.Rider, reason)?.English);
        Assert.Equal(new LocalizedText(driverArabic, driver), CancellationReasons.ToldTo(TripActorKind.Driver, reason));
        Assert.Null(CancellationReasons.ToldTo(TripActorKind.Staff, reason));
    }

    [Fact]
    public void Another_reason_says_nothing_and_every_reason_fits_into_the_longest_text()
    {
        foreach (var reason in Enum.GetValues<CancellationReason>())
        {
            var by = CancellationReasons.ActorOf(reason);
            var told = new[] { TripActorKind.Rider, TripActorKind.Driver }.Where(reader => reader != by).ToList();
            var words = told.Select(reader => CancellationReasons.ToldTo(reader, reason)).ToList();
            if (CancellationReasons.NeedsText(reason) || by == TripActorKind.Driver)
            {
                // What a driver gives a trip back for is told to nobody: his rider hears that the search goes on.
                Assert.All(words, Assert.Null);
            }
            else
            {
                Assert.All(words, Assert.NotNull);
            }

            Assert.All(words.OfType<LocalizedText>(), Fits);
        }

        Assert.All(Enum.GetValues<TripAlertReason>(), reason => Fits(AlertWords.Of(reason)));
        Assert.Equal(Enum.GetValues<TripAttention>().Length + 1, Enum.GetValues<TripAlertReason>().Length);
        Assert.Equal(Enum.GetNames<TripAttention>(), Enum.GetValues<TripAttention>().Select(attention => AlertWords.Of(attention).ToString()));

        static void Fits(LocalizedText words)
        {
            var longest = NotificationKinds.CancelledForRider.LongestValues[NotificationKinds.Reason];
            Assert.InRange(words.Arabic.Length, 1, longest.Arabic.Length);
            Assert.InRange(words.English.Length, 1, longest.English.Length);
        }
    }

    [Theory]
    [InlineData("", "required")]
    [InlineData("   ", "required")]
    [InlineData("Your driver came.\nOpen the app.", "malformed")]
    [InlineData("Your driver came.\u0007", "malformed")]
    [InlineData("{driver} accepted your trip.", "unknown_value")]
    [InlineData("[{DriverName} ]accepted your trip.", "unknown_value")]
    // It can be missing, so it stands inside square brackets.
    [InlineData("{driverName} accepted your trip.", "malformed")]
    [InlineData("Accepted[ by {driverName}", "malformed")]
    [InlineData("Accepted by {driverName].", "malformed")]
    [InlineData("Accepted] by a driver.", "malformed")]
    [InlineData("Accepted} by a driver.", "malformed")]
    [InlineData("Accepted {} by a driver.", "malformed")]
    [InlineData("Accepted[ by[ {driverName}]].", "malformed")]
    [InlineData("Accepted[ by {driver{Name}}].", "malformed")]
    [InlineData("Accepted[ by a driver].", "malformed")]
    [InlineData("[{driverName}]", "malformed")]
    public void A_text_that_does_not_fit_its_kind_is_refused(string text, string code)
    {
        Assert.Null(KindText.Read(NotificationKinds.TripAccepted, text, Language.English, out var error));
        Assert.Equal(code, error?.Code);
    }

    [Fact]
    public void A_text_has_a_longest_form_and_needs_what_its_kind_needs()
    {
        // As many characters as may be, and Arabic ones need more than two SMS then.
        var full = new string('a', 200);
        Assert.NotNull(KindText.Read(NotificationKinds.DriverArrived, full, Language.English, out _));
        Assert.Null(KindText.Read(NotificationKinds.DriverArrived, full + "a", Language.English, out var tooLong));
        Assert.Equal("out_of_range", tooLong?.Code);
        Assert.NotNull(KindText.Read(NotificationKinds.DriverArrived, new string('س', 134), Language.Arabic, out _));
        Assert.Null(KindText.Read(NotificationKinds.DriverArrived, new string('س', 135), Language.Arabic, out var tooManySms));
        Assert.Equal("out_of_range", tooManySms?.Code);

        Assert.Null(KindText.Read(NotificationKinds.VerificationCode, "Valid for {minutes}.", Language.English, out var noCode));
        Assert.Equal(("required", true), (noCode?.Code, noCode?.Message.English.Contains("{code}", StringComparison.Ordinal)));
        // What is always there may stand in brackets too, and a value may come twice.
        Assert.NotNull(KindText.Read(NotificationKinds.VerificationCode, "{code}, {code}[ for {minutes}]", Language.English, out _));
        // A text may say less than the default.
        Assert.NotNull(KindText.Read(NotificationKinds.TripAccepted, "A driver is coming.", Language.English, out _));
    }

    [Fact]
    public void A_value_is_written_as_it_is()
    {
        var text = KindText.Read(NotificationKinds.TripAccepted, "Driver[ {driverName}] comes[ in {minutes}].", Language.English, out _)!;

        Assert.Equal("Driver {minutes}[x] comes.", text.Fill(
            new Dictionary<string, LocalizedText> { ["driverName"] = TextForms.Same("{minutes}[x]") }, Language.English));
    }

    [Fact]
    public void The_setting_of_the_sms_takes_the_kinds_of_the_plan_and_always_both_verification_codes()
    {
        Assert.Equal("ntf.otp_code,ntf.account_deletion_code,ntf.trip_code_rider", MessagingSettings.SmsEvents.DefaultText);
        Assert.Null(MessagingSettings.SmsEvents.Check("ntf.account_deletion_code,ntf.otp_code"));
        Assert.Null(MessagingSettings.SmsEvents.Check(
            "ntf.driver_arrived_rider,ntf.otp_code,ntf.account_deletion_code," + string.Join(',', Listed.Except(["ntf.trip_started_rider", "ntf.driver_arrived_rider"]))));
    }

    [Theory]
    [InlineData("", "required")]
    [InlineData("ntf.trip_code_rider", "required")]
    [InlineData("ntf.otp_code", "required")]
    [InlineData("ntf.account_deletion_code,ntf.trip_code_rider", "required")]
    [InlineData("ntf.otp_code,ntf.account_deletion_code,ntf.nothing", "unknown_value")]
    [InlineData("ntf.otp_code,ntf.account_deletion_code,", "unknown_value")]
    [InlineData("ntf.otp_code,ntf.account_deletion_code, ntf.trip_code_rider", "unknown_value")]
    // No kind without a second step, no offer, no alert.
    [InlineData("ntf.otp_code,ntf.account_deletion_code,ntf.trip_started_rider", "unknown_value")]
    [InlineData("ntf.otp_code,ntf.account_deletion_code,ntf.offer_new_driver", "unknown_value")]
    [InlineData("ntf.otp_code,ntf.account_deletion_code,ntf.trip_needs_attention_staff", "unknown_value")]
    [InlineData("ntf.otp_code,ntf.account_deletion_code,ntf.trip_code_rider,ntf.otp_code", "malformed")]
    public void A_list_for_the_sms_that_the_plan_forbids_is_refused(string list, string code) =>
        Assert.Equal(code, MessagingSettings.SmsEvents.Check(list)?.Code);

    /// <summary>A list that staff chose before a kind existed keeps their choice, and gets the kind that must be in it.</summary>
    [Theory]
    [InlineData("ntf.otp_code", "ntf.otp_code,ntf.account_deletion_code")]
    [InlineData("ntf.driver_arrived_rider,ntf.otp_code", "ntf.driver_arrived_rider,ntf.otp_code,ntf.account_deletion_code")]
    [InlineData("ntf.account_deletion_code,ntf.otp_code", "ntf.account_deletion_code,ntf.otp_code")]
    [InlineData("ntf.nothing", "ntf.nothing,ntf.otp_code,ntf.account_deletion_code")]
    public void A_stored_list_of_the_sms_gets_what_must_be_in_it(string stored, string read)
    {
        Assert.Equal(read, MessagingSettings.SmsEvents.Complete(stored));
        Assert.Equal("33", MessagingSettings.PushDelaySeconds.Complete("33"));
    }

    [Theory]
    [InlineData("1", false)]
    [InlineData("2", true)]
    [InlineData("60", true)]
    [InlineData("61", false)]
    public void The_delay_of_a_push_has_its_limits(string value, bool isGood) =>
        Assert.Equal(isGood, MessagingSettings.PushDelaySeconds.Check(value) is null);

    [Theory]
    [InlineData("6", false)]
    [InlineData("7", true)]
    [InlineData("365", true)]
    [InlineData("366", false)]
    public void The_life_of_a_notification_has_its_limits(string value, bool isGood) =>
        Assert.Equal(isGood, MessagingSettings.InboxDays.Check(value) is null);

    private static string Fill(string key, string[] missing, Language language)
    {
        var kind = NotificationKinds.Find(key)!;
        return NotificationTexts.DefaultOf(kind, language).Fill(
            kind.ExampleValues.Where(value => !missing.Contains(value.Key)).ToDictionary(StringComparer.Ordinal), language);
    }

    /// <summary>The same under a culture with other digits and another calendar.</summary>
    private static void Everywhere(Action check)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { "en-US", "ar-SA", "de-DE" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                check();
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    private static string ReaderOf(NotificationKind kind) => kind.Reader switch
    {
        NotificationReader.NumberOwner => "Owner of the phone number",
        NotificationReader.DispatchStaff => "Staff with `perm.dispatch.trip.assign`",
        _ => kind.Reader.ToString(),
    };

    private static string WaysOf(NotificationKind kind) => kind.Key == "ntf.offer_new_driver"
        ? "Realtime with a sound, a local notification in the background, push"
        : kind.Ways switch
        {
            NotificationWays.Channel | NotificationWays.Push => "Realtime, push",
            NotificationWays.Channel => "Realtime",
            NotificationWays.Push => "Push",
            NotificationWays.Sms => "SMS",
            _ => "",
        };

    [GeneratedRegex(
        @"^\| `(?<key>ntf\.[a-z0-9_]+)` \| [^|]+ \| (?<reader>[^|]+) \| (?<ways>[^|]+) \| (?<ar>[^|]+) \| (?<en>[^|]+) \|",
        RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex Row();
}
