using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Messaging;

/// <summary>
/// The texts of the notifications, one half of S-A-24 (PLAN-19 section 3.14). The code knows the kinds, so the list has no
/// filter, no page and no empty form.
/// </summary>
[Area("Messaging")]
internal sealed class NotificationTextPages(INotificationTexts texts, IRequestContext request) : FormPages(request)
{
    private const string Base = PanelRoutes.NotificationTexts;
    private const string One = Base + "/{kind}";
    private const string Default = One + DefaultEnd;
    private const string DefaultEnd = "/default";
    private const string Manage = Permissions.Messaging.TemplateManage;

    private const string Arabic = "arabic";
    private const string English = "english";
    private const string Changed = "changed";
    private const string Reset = "reset";

    // Not an argument of an action: the framework writes those into its log.
    private string Kind => (string)RouteData.Values["kind"]!;

    [HttpGet(Base)]
    [NeedsPermission(Manage)]
    public async Task<IActionResult> List() => View("NotificationTexts", new NotificationTextList(
        await texts.ListAsync(Actor, Cancellation),
        Query(PanelList.Done) switch
        {
            Changed => PanelText.Changed,
            Reset => PanelText.TextIsDefaultAgain,
            _ => null,
        }));

    [HttpGet(One)]
    [NeedsPermission(Manage)]
    public async Task<IActionResult> Show() => Form(await FindAsync(), refusal: null);

    [HttpPost(One)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Save() => ChangeAsync(
        () => texts.ChangeAsync(Actor, Kind, new() { Arabic = Field(Arabic), English = Field(English) }, TypedVersion, Cancellation), Changed);

    [HttpGet(Default)]
    [NeedsPermission(Manage)]
    public async Task<IActionResult> AskToReset() =>
        await FindAsync() is { IsChanged: true } text ? View("RecordStep", Question(text)) : SeeOther(AddressOf(Kind));

    [HttpPost(Default)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> GoBack() => ChangeAsync(() => texts.ResetAsync(Actor, Kind, TypedVersion, Cancellation), Reset);

    /// <summary>The page of one kind.</summary>
    public static string AddressOf(string kind) => $"{Base}/{kind}";

    public static PanelText WordsOf(NotificationReader reader) => reader switch
    {
        NotificationReader.NumberOwner => PanelText.ReaderNumberOwner,
        NotificationReader.Rider => PanelText.ReaderRider,
        NotificationReader.Driver => PanelText.ReaderDriver,
        NotificationReader.DispatchStaff => PanelText.ReaderStaff,
        _ => throw new ArgumentOutOfRangeException(nameof(reader)),
    };

    /// <summary>The ways of a kind in their order. A page of staff takes the place of an app.</summary>
    public static IEnumerable<PanelText> WaysOf(NotificationTextView text)
    {
        if (text.Ways.HasFlag(NotificationWays.Channel))
        {
            yield return text.Reader == NotificationReader.DispatchStaff ? PanelText.WayOpenPage : PanelText.WayOpenApp;
        }

        if (text.Ways.HasFlag(NotificationWays.Push))
        {
            yield return PanelText.WayPush;
        }

        if (text.Ways.HasFlag(NotificationWays.Sms))
        {
            yield return PanelText.WaySms;
        }
    }

    /// <summary>What counts for a kind now, and the look of these words.</summary>
    public static (PanelText Words, string Mark) StateOf(NotificationTextView text) =>
        text.IsPassedOver ? (PanelText.TextPassedOver, "wrong")
        : text.IsChanged ? (PanelText.TextChanged, "planned")
        : (PanelText.TextDefault, "inactive");

    private Task<NotificationTextView> FindAsync() => texts.GetAsync(Actor, Kind, Cancellation);

    private async Task<IActionResult> ChangeAsync(Func<Task> change, string done)
    {
        try
        {
            await change();
        }
        catch (AppException refusal) when (ComesBack(refusal))
        {
            return Form(await FindAsync(), refusal);
        }

        return SeeOther($"{Base}?{PanelList.Done}={done}");
    }

    /// <summary>
    /// The form of a kind. After a refusal it has what was typed, and after a stale save what is stored now, as the form
    /// of every record does.
    /// </summary>
    private ViewResult Form(NotificationTextView text, AppException? refusal)
    {
        var isTyped = refusal is not null && refusal.Error != CommonErrors.VersionConflict;
        IReadOnlyList<PanelField> fields = [FieldOf(Arabic, PanelText.TextArabic, text.Arabic), FieldOf(English, PanelText.TextEnglish, text.English)];
        return Answer(
            "RecordForm",
            PageOf(PanelText.NotificationText, AddressOf(text.Kind), isTyped ? TypedVersion : text.RowVersion) with
            {
                Fields = Marked(fields, refusal),
                Refusal = refusal is not null ? WordsOf(refusal)
                    : text.IsPassedOver ? new(Say(PanelText.TextPassedOver), Say(PanelText.TextPassedOverHint))
                    : null,
                Shown = FactsOf(text),
                Tables = [ValuesOf(text), ExamplesOf(text)],
                Links = text.IsChanged ? [new(AddressOf(text.Kind) + DefaultEnd, PanelText.TextGoBack)] : [],
            },
            refusal);

        PanelField FieldOf(string name, PanelText label, TextOfKind stored) =>
            new(name, label, PanelFieldKind.Paragraph, isTyped ? Field(name) : stored.Written)
            {
                IsRequired = true,
                Longest = NotificationTextForm.Longest,
                Hint = Say(PanelText.TextHint, NotificationTextForm.Longest),
                Error = isTyped ? null : stored.PassedOver?.Message,
            };
    }

    private PanelForm Question(NotificationTextView text) =>
        PageOf(PanelText.TextGoBack, AddressOf(text.Kind) + DefaultEnd, text.RowVersion) with
        {
            Shown =
            [
                Fact("event", PanelText.NotificationEvent, text.Event.In(Language)),
                Fact(Arabic, PanelText.TextArabic, text.Arabic.Written),
                Fact("defaultArabic", PanelText.TextArabicDefault, text.Arabic.Default),
                Fact(English, PanelText.TextEnglish, text.English.Written),
                Fact("defaultEnglish", PanelText.TextEnglishDefault, text.English.Default),
            ],
            Question = PanelText.TextGoBackQuestion,
            Button = PanelText.TextUseDefault,
            Links = [new(AddressOf(text.Kind), PanelText.NotificationText)],
        };

    private static PanelForm PageOf(PanelText title, string address, long rowVersion) => new()
    {
        Title = title,
        Address = address,
        ListAddress = Base,
        ListTitle = PanelText.NotificationTexts,
        Fields = [],
        RowVersion = rowVersion,
    };

    private IReadOnlyList<PanelField> FactsOf(NotificationTextView text) =>
    [
        Fact("event", PanelText.NotificationEvent, text.Event.In(Language)),
        Fact("reader", PanelText.NotificationReader, Say(WordsOf(text.Reader))),
        Fact("ways", PanelText.NotificationWays, string.Join('\n', WaysOf(text).Select(Say))),
    ];

    private PanelTable ValuesOf(NotificationTextView text) => new(
        PanelText.TextValues,
        text.Values.Count == 0 ? Say(PanelText.TextNoValues) : null,
        [Say(PanelText.TextValue), Say(PanelText.TextValueExample), Say(PanelText.TextValueUse)],
        [
            .. text.Values.Select(IReadOnlyList<string> (value) =>
                [$"{{{value.Name}}}", value.Example.In(Language), Say(value.CanBeMissing ? PanelText.TextValueCanBeMissing : PanelText.TextValueNeeded)]),
        ]);

    /// <summary>How the texts that count look with the examples of their values.</summary>
    private PanelTable ExamplesOf(NotificationTextView text)
    {
        List<IReadOnlyList<string>> rows = [Row(text.IsListed ? PanelText.ExampleInList : PanelText.ExampleAlone, one => one.Example)];
        if (text.Ways.HasFlag(NotificationWays.Push))
        {
            rows.Add(Row(PanelText.ExampleAsPush, one => one.ExampleOfPush!));
        }

        rows.Add(Row(PanelText.ExampleSmsCount, one => one.Sms.ToString(CultureInfo.InvariantCulture)));
        return new(PanelText.TextExamples, null, ["", Say(PanelText.TextArabic), Say(PanelText.TextEnglish)], rows);

        IReadOnlyList<string> Row(PanelText title, Func<TextOfKind, string> read) => [Say(title), read(text.Arabic), read(text.English)];
    }

    private static PanelField Fact(string name, PanelText label, string value) => new(name, label, PanelFieldKind.Text, value);
}

/// <summary>The list of the kinds.</summary>
/// <param name="Texts">Every kind, in the order of the specification.</param>
/// <param name="Notice">What was done just now, or null.</param>
internal sealed record NotificationTextList(IReadOnlyList<NotificationTextView> Texts, PanelText? Notice);
