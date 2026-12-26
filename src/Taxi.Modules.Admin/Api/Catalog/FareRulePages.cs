using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Catalog;

/// <summary>
/// The fare rules with their versions, S-A-13. A draft is a form for who may prepare it. A version that was
/// published is a text for everybody, and a new draft corrects it.
/// </summary>
[Area("Catalog")]
internal sealed class FareRulePages(IFareRules rules, IRequestContext request, ISettings settings)
    : RecordPages<FareRuleView>(request, settings, new(PanelText.FareRules, PanelText.FareRule, PanelText.FareRuleNew, PanelText.FareRuleDelete))
{
    private const string Base = PanelRoutes.FareRules;
    private const string See = Permissions.Catalog.ServiceTypeView;
    private const string Manage = Permissions.Catalog.FareRuleManage;
    private const string MayPublish = Permissions.Catalog.FareRulePublish;

    /// <summary>The parameter with the version that a new draft begins with.</summary>
    private const string From = "from";

    /// <summary>The value for a series that names no zone. An empty one means that nobody has chosen yet.</summary>
    private const string AllZones = "all";

    /// <summary>The day has the name that the service gives to the whole moment, so its errors stand there.</summary>
    private const string StartDay = "effectiveFrom";
    private const string StartTime = "effectiveTime";
    private const string Reference = "approvalReference";
    private const string Reason = "reason";

    private static readonly string BeginningOfADay = DamascusTime.Write(TimeOnly.MinValue);

    private FareRuleOffer? _offer;

    protected override string Address => Base;

    protected override string Permission => Manage;

    private RecordStep<FareRuleView> Publication => new(
        "publish",
        "published",
        PanelText.FareRulePublish,
        PanelText.FareRulePublishQuestion,
        PanelText.Publish,
        version => version.State == FareRuleState.Draft,
        version => ValuesOf(version).Read,
        values => [ReferenceField(values) with { IsRequired = true }]);

    private static RecordStep<FareRuleView> Withdrawal => new(
        "withdraw",
        "withdrawn",
        PanelText.FareRuleWithdraw,
        PanelText.FareRuleWithdrawQuestion,
        PanelText.Withdraw,
        version => version.Standing == FareRuleStanding.Planned,
        _ => _ => null,
        values => [NameField(Reason, PanelText.WithdrawalReason, FareRuleForm.LongestReason, isRequired: true, values)]);

    [HttpGet(Base)]
    [NeedsPermission(See, Manage, MayPublish)]
    public async Task<IActionResult> List()
    {
        var offer = await OfferAsync();
        var type = ChoiceFilter("serviceType", PanelText.ServiceType, ServiceTypesOf(offer));
        var zone = ChoiceFilter("zone", PanelText.Zone, ZonesOf(offer));
        var state = ChoiceFilter("state", PanelText.State, Enum.GetValues<FareRuleStanding>().Select(one => new PanelOption(one.ToString(), Say(WordsOf(one)))));
        var filter = new FareRuleFilter(
            string.IsNullOrEmpty(type.Value) ? null : Guid.Parse(type.Value),
            zone.Value switch
            {
                null or "" => null,
                AllZones => new(null),
                { } id => new(Guid.Parse(id)),
            },
            string.IsNullOrEmpty(state.Value) ? null : Enum.Parse<FareRuleStanding>(state.Value));
        return View("FareRules", ListOf(await rules.ListAsync(Actor, filter, await PageAsync(), Cancellation), type, zone, state));
    }

    /// <summary>The form of a draft. It can begin with the amounts of another version, and never with its start or its approval.</summary>
    [HttpGet(Base + RecordRoutes.New)]
    [NeedsPermission(Manage)]
    public async Task<IActionResult> New()
    {
        if (Guid.TryParse(Query(From), out var other))
        {
            var values = new Dictionary<string, string?>(ValuesOf(await rules.GetAsync(Actor, other, Cancellation)).Values)
            {
                [StartDay] = null,
                [StartTime] = BeginningOfADay,
                [Reference] = null,
            };
            return await EmptyFormAsync(values, $"?{From}={other}");
        }

        return await EmptyFormAsync(new Dictionary<string, string?>
        {
            ["rounding"] = PanelView.Write((await OfferAsync()).Rounding),
            [StartTime] = BeginningOfADay,
        });
    }

    [HttpPost(Base + RecordRoutes.New)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Create() => CreateAsync(typed => rules.AddAsync(Actor, FormOf(typed), Cancellation));

    [HttpGet(Base + RecordRoutes.One)]
    [NeedsPermission(See, Manage, MayPublish)]
    public Task<IActionResult> Show() => RecordAsync();

    [HttpPost(Base + RecordRoutes.One)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Save() =>
        SaveAsync((id, typed, version) => rules.ChangeAsync(Actor, id, FormOf(typed), version, Cancellation));

    [HttpGet(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Ask() => AskAsync();

    [HttpPost(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Delete() => RemoveAsync((id, version) => rules.RemoveAsync(Actor, id, version, Cancellation));

    [HttpGet(Base + RecordRoutes.Publish)]
    [NeedsPermission(MayPublish)]
    public Task<IActionResult> AskToPublish() => AskStepAsync(Publication);

    [HttpPost(Base + RecordRoutes.Publish)]
    [NeedsPermission(MayPublish)]
    public Task<IActionResult> Publish() =>
        TakeStepAsync(Publication, (id, version) => rules.PublishAsync(Actor, id, Field(Reference), version, Cancellation));

    [HttpGet(Base + RecordRoutes.Withdraw)]
    [NeedsPermission(MayPublish)]
    public Task<IActionResult> AskToWithdraw() => AskStepAsync(Withdrawal);

    [HttpPost(Base + RecordRoutes.Withdraw)]
    [NeedsPermission(MayPublish)]
    public Task<IActionResult> Withdraw() =>
        TakeStepAsync(Withdrawal, (id, version) => rules.WithdrawAsync(Actor, id, Field(Reason), version, Cancellation));

    /// <summary>What a version is now, in the words of a page.</summary>
    public static PanelText WordsOf(FareRuleStanding standing) => standing switch
    {
        FareRuleStanding.Draft => PanelText.RuleDraft,
        FareRuleStanding.Planned => PanelText.RulePlanned,
        FareRuleStanding.InForce => PanelText.RuleInForce,
        FareRuleStanding.Ended => PanelText.RuleEnded,
        FareRuleStanding.Withdrawn => PanelText.RuleWithdrawn,
        _ => throw new ArgumentOutOfRangeException(nameof(standing)),
    };

    /// <summary>The look of that word: a version that counts, one that will, and every other one.</summary>
    public static string MarkOf(FareRuleStanding standing) => standing switch
    {
        FareRuleStanding.InForce => "active",
        FareRuleStanding.Planned => "planned",
        _ => "inactive",
    };

    /// <summary>The amounts of a version in the order of the pages.</summary>
    public static IReadOnlyList<(string Name, PanelText Label, decimal Amount)> AmountsOf(FarePrices prices) =>
    [
        ("flagFall", PanelText.FlagFall, prices.FlagFall),
        ("pricePerKm", PanelText.PricePerKm, prices.PricePerKm),
        ("pricePerMinute", PanelText.PricePerMinute, prices.PricePerMinute),
        ("minimumFare", PanelText.MinimumFare, prices.MinimumFare),
        ("rounding", PanelText.Rounding, prices.Rounding),
    ];

    protected override Task<FareRuleView> FindAsync(Guid id) => rules.GetAsync(Actor, id, Cancellation);

    protected override bool IsOpen(FareRuleView record) => record.State == FareRuleState.Draft;

    protected override PanelText? NoticeOf(string done) =>
        done == Publication.Name ? PanelText.Published
        : done == Withdrawal.Name ? PanelText.Withdrawn
        : base.NoticeOf(done);

    protected override RecordValues ValuesOf(FareRuleView record)
    {
        var start = record.EffectiveFrom is { } moment ? DamascusTime.Of(moment) : ((DateOnly Day, TimeOnly Time)?)null;
        var values = new Dictionary<string, string?>
        {
            ["serviceType"] = record.ServiceTypeId.ToString(),
            ["zone"] = record.ZoneId?.ToString() ?? AllZones,
            [StartDay] = start is { } from ? DamascusTime.Write(from.Day) : null,
            [StartTime] = start is { } at ? DamascusTime.Write(at.Time) : BeginningOfADay,
            [Reference] = record.ApprovalReference,
        };
        foreach (var (name, _, amount) in AmountsOf(record.Prices))
        {
            values[name] = PanelView.Write(amount);
        }

        return new(values, record.RowVersion, IsActive: null);
    }

    protected override async Task<IReadOnlyList<PanelField>> FieldsAsync(Func<string, string?> values, FareRuleView? record)
    {
        var offer = await OfferAsync();
        // A version keeps the currency that it got when it was made.
        var currency = record?.Prices.Currency ?? offer.Currency;
        return
        [
            ChoiceField("serviceType", PanelText.ServiceType, ServiceTypesOf(offer), values),
            ChoiceField("zone", PanelText.Zone, ZonesOf(offer), values),
            AmountField("flagFall", PanelText.FlagFall, 0),
            AmountField("pricePerKm", PanelText.PricePerKm, 0),
            AmountField("pricePerMinute", PanelText.PricePerMinute, 0),
            AmountField("minimumFare", PanelText.MinimumFare, 0),
            AmountField("rounding", PanelText.Rounding, FareRuleForm.SmallestRounding, FareRuleForm.LargestRounding),
            new(StartDay, PanelText.EffectiveFrom, PanelFieldKind.Day, values(StartDay)) { Hint = Say(PanelText.EffectiveFromHint) },
            new(StartTime, PanelText.EffectiveTime, PanelFieldKind.Time, values(StartTime)) { Hint = Say(PanelText.EffectiveTimeHint) },
            ReferenceField(values),
        ];

        PanelField AmountField(string name, PanelText label, decimal from, decimal to = FareRuleForm.LargestAmount) =>
            new(name, label, PanelFieldKind.Amount, values(name))
            {
                IsRequired = true,
                Hint = Say(PanelText.AmountLimits, PanelView.Write(from), PanelView.Write(to), currency),
            };
    }

    /// <summary>Everything that a version says. What it does not have yet is left out, but not the start and the approval that it needs.</summary>
    protected override Task<IReadOnlyList<PanelField>> ShownAsync(FareRuleView record)
    {
        List<PanelField> shown =
        [
            Value("serviceType", PanelText.ServiceType, record.ServiceType.In(Language)),
            Value("zone", PanelText.Zone, record.Zone?.In(Language) ?? Say(PanelText.AllZones)),
        ];
        if (record.Number is { } number)
        {
            shown.Add(Value("number", PanelText.FareRuleNumber, number.ToString(CultureInfo.InvariantCulture)));
        }

        shown.Add(Value("state", PanelText.State, Say(WordsOf(record.Standing))));
        shown.AddRange(AmountsOf(record.Prices).Select(one => Value(one.Name, one.Label, PanelView.Write(new Money(one.Amount, record.Prices.Currency)))));
        shown.Add(Value(StartDay, PanelText.EffectiveFrom, record.EffectiveFrom is { } start ? DamascusTime.Write(start) : null));
        shown.Add(Value(Reference, PanelText.ApprovalReference, record.ApprovalReference));
        AddMoment("effectiveUntil", PanelText.EffectiveUntil, record.EffectiveUntil);
        AddMoment("publishedAt", PanelText.PublishedAt, record.PublishedAt);
        AddMoment("withdrawnAt", PanelText.WithdrawnAt, record.WithdrawnAt);
        if (record.WithdrawalReason is { } reason)
        {
            shown.Add(Value(Reason, PanelText.WithdrawalReason, reason));
        }

        return Task.FromResult<IReadOnlyList<PanelField>>(shown);

        static PanelField Value(string name, PanelText label, string? value) => new(name, label, PanelFieldKind.Text, value);

        void AddMoment(string name, PanelText label, DateTimeOffset? moment)
        {
            if (moment is { } at)
            {
                shown.Add(Value(name, label, DamascusTime.Write(at)));
            }
        }
    }

    protected override IReadOnlyList<PanelLink> LinksOf(FareRuleView record)
    {
        List<PanelLink> links = [];
        if (Actor.May(MayPublish))
        {
            if (Publication.IsPossible(record))
            {
                links.Add(new($"{Base}/{record.Id}/{Publication.Address}", PanelText.FareRulePublish));
            }
            else if (Withdrawal.IsPossible(record))
            {
                links.Add(new($"{Base}/{record.Id}/{Withdrawal.Address}", PanelText.FareRuleWithdraw));
            }
        }

        if (MayChange && !IsOpen(record))
        {
            links.Add(new($"{Base}{RecordRoutes.New}?{From}={record.Id}", PanelText.DraftFromThis));
        }

        return links;
    }

    /// <summary>The comparison of F-15 BR-5, for a draft. The service calculates it.</summary>
    protected override async Task<PanelTable?> TableAsync(FareRuleView record)
    {
        if (!IsOpen(record))
        {
            return null;
        }

        var comparison = await rules.CompareAsync(Actor, record.Id, Cancellation);
        List<string> head = [Say(PanelText.SampleTripHead), Say(PanelText.FareByThis)];
        if (comparison.FollowsNumber is { } number)
        {
            head.Add(Say(PanelText.FareByOther, number));
        }

        return new(
            PanelText.SampleTrips,
            comparison.FollowsNumber is null ? Say(PanelText.NothingToFollow) : null,
            head,
            [.. comparison.Trips.Select(IReadOnlyList<string> (trip) =>
            [
                Say(PanelText.SampleTrip, trip.DistanceMetres / 1000, trip.DurationSeconds / 60),
                PanelView.Write(trip.Fare),
                .. trip.OtherFare is { } other ? [PanelView.Write(other)] : Array.Empty<string>(),
            ])]);
    }

    private PanelField ReferenceField(Func<string, string?> values) =>
        NameField(Reference, PanelText.ApprovalReference, FareRuleForm.LongestReference, isRequired: false, values) with { Hint = Say(PanelText.ApprovalReferenceHint) };

    private async Task<FareRuleOffer> OfferAsync() => _offer ??= await rules.GetOfferAsync(Actor, Cancellation);

    private IReadOnlyList<PanelOption> ServiceTypesOf(FareRuleOffer offer) => OptionsOf(offer.ServiceTypes, PanelText.ChoiceWithCapacity);

    private List<PanelOption> ZonesOf(FareRuleOffer offer) =>
        [new(AllZones, Say(PanelText.AllZones)), .. offer.Zones.Select(zone => new PanelOption(zone.Id.ToString(), zone.Names.In(Language)))];

    private static FareRuleForm FormOf(TypedForm typed)
    {
        var form = new FareRuleForm
        {
            ServiceTypeId = typed.Record("serviceType"),
            ZoneId = typed.Text("zone") == AllZones ? null : typed.Record("zone"),
            FlagFall = typed.Amount("flagFall"),
            PricePerKm = typed.Amount("pricePerKm"),
            PricePerMinute = typed.Amount("pricePerMinute"),
            MinimumFare = typed.Amount("minimumFare"),
            Rounding = typed.Amount("rounding"),
            EffectiveFrom = StartOf(typed),
            ApprovalReference = typed.Text(Reference),
        };
        if (typed.Text("zone") is null)
        {
            // Without a choice it would count as all zones, and nobody said that.
            typed.Note("zone", FieldError.Required);
        }

        typed.ThrowIfUnread(form.Check);
        return form;
    }

    /// <summary>
    /// The moment that a day and a time say together. A draft may have none. The form offers the beginning of a
    /// day, so that time alone says nothing, and every other one needs its day.
    /// </summary>
    private static DateTimeOffset? StartOf(TypedForm typed)
    {
        var (day, time) = (typed.Day(StartDay), typed.Time(StartTime));
        if (typed.Text(StartDay) is null && time is { } alone && alone != TimeOnly.MinValue)
        {
            typed.Note(StartDay, FieldError.Required);
        }

        if (typed.Text(StartDay) is not null && typed.Text(StartTime) is null)
        {
            typed.Note(StartTime, FieldError.Required);
        }

        return day is { } on && time is { } at ? DamascusTime.MomentOf(on, at) : null;
    }
}
