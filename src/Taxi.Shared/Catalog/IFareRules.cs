using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Shared.Catalog;

/// <summary>
/// The fare rules with their versions (C-08, F-15.2). The versions of one service type in one zone, or for
/// all zones, are a series. A method with an <see cref="Actor"/> is for staff and asks for its permission, and
/// each change writes an entry into the audit log.
/// </summary>
public interface IFareRules
{
    /// <summary>One page of the versions, the newest first.</summary>
    Task<ListPage<FareRuleView>> ListAsync(Actor actor, FareRuleFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>One version. <c>common.not_found</c> when it is not there.</summary>
    Task<FareRuleView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>What a filter and the form of a new version offer.</summary>
    Task<FareRuleOffer> GetOfferAsync(Actor actor, CancellationToken cancellationToken);

    /// <summary>
    /// The fares of three sample trips by a version, beside those of the version that it would follow: the one
    /// of its series that is in force at its start, or now while it has no start (F-15 BR-5).
    /// </summary>
    Task<FareComparison> CompareAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>Adds a draft and returns its identifier. It gets the currency of the setting.</summary>
    Task<Guid> AddAsync(Actor actor, FareRuleForm form, CancellationToken cancellationToken);

    /// <summary>Changes a draft. <c>catalog.fare_rule_fixed</c> for a version that is no draft any more.</summary>
    Task ChangeAsync(Actor actor, Guid id, FareRuleForm form, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Deletes a draft, with the same refusal.</summary>
    Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken);

    /// <summary>
    /// Publishes a draft and gives it its number. It needs the reference of the approval, and a start that lies
    /// in the future. <c>catalog.fare_rule_start_taken</c> when another published version of the series starts at
    /// that moment, and <c>catalog.zones_overlap</c> when an active zone with a rule for this service type
    /// overlaps the zone of the version.
    /// </summary>
    Task PublishAsync(Actor actor, Guid id, string? approvalReference, long rowVersion, CancellationToken cancellationToken);

    /// <summary>
    /// Takes a published version back before its start, with a reason. <c>catalog.fare_rule_started</c> from its
    /// start on: a new version corrects it then.
    /// </summary>
    Task WithdrawAsync(Actor actor, Guid id, string? reason, long rowVersion, CancellationToken cancellationToken);

    /// <summary>
    /// What the price page shows (C-08 BR-8): the versions that are in force and the published ones that start
    /// later, and nothing else. They come in the order of the service types, for each of them the series for all
    /// zones first, and in a series the earliest start first.
    /// </summary>
    Task<IReadOnlyList<PublishedFareRule>> ListPublishedAsync(CancellationToken cancellationToken);
}

/// <summary>What was decided about a version. What it means at a moment is <see cref="FareRuleStanding"/>.</summary>
public enum FareRuleState
{
    /// <summary>It is prepared and counts for nothing yet.</summary>
    Draft,

    /// <summary>It counts from its start on, and nobody changes it any more.</summary>
    Published,

    /// <summary>It was taken back before its start.</summary>
    Withdrawn,
}

/// <summary>What a version is at a moment, in one word for the list.</summary>
public enum FareRuleStanding
{
    Draft,

    /// <summary>Published, and its start is still to come.</summary>
    Planned,

    /// <summary>The published version of its series with the latest start that has come.</summary>
    InForce,

    /// <summary>A later version of its series has started.</summary>
    Ended,

    Withdrawn,
}

/// <summary>What the list of the versions shows. Null filters nothing.</summary>
/// <param name="ServiceTypeId">Only the versions of this service type.</param>
/// <param name="Zone">Only the versions of one zone, or those for all zones.</param>
/// <param name="Standing">Only the versions with this word.</param>
public sealed record FareRuleFilter(Guid? ServiceTypeId = null, FareRuleZone? Zone = null, FareRuleStanding? Standing = null);

/// <summary>The zone of a series.</summary>
/// <param name="Id">The zone, or null for all zones.</param>
public sealed record FareRuleZone(Guid? Id);

/// <summary>What a person says about a version while it is a draft.</summary>
public sealed class FareRuleForm
{
    public const decimal LargestAmount = 100_000_000m;
    public const decimal SmallestRounding = 0.01m;
    public const decimal LargestRounding = 1_000_000m;
    public const int LongestReference = 100;
    public const int LongestReason = 500;

    public Guid? ServiceTypeId { get; init; }

    /// <summary>Null for all zones.</summary>
    public Guid? ZoneId { get; init; }

    /// <summary>0 to 100,000,000, with at most two decimals. So are the next three.</summary>
    public decimal? FlagFall { get; init; }

    /// <summary>For 1,000 metres.</summary>
    public decimal? PricePerKm { get; init; }

    /// <summary>For 60 seconds.</summary>
    public decimal? PricePerMinute { get; init; }

    public decimal? MinimumFare { get; init; }

    /// <summary>0.01 to 1,000,000.</summary>
    public decimal? Rounding { get; init; }

    /// <summary>The moment from which the version counts, to the minute. A draft may have none.</summary>
    public DateTimeOffset? EffectiveFrom { get; init; }

    /// <summary>The number of the written approval, at most 100 characters. A draft may have none.</summary>
    public string? ApprovalReference { get; init; }

    /// <summary>Notes everything that is wrong with it.</summary>
    public void Check(Validation validation)
    {
        validation.Require(ServiceTypeId is not null, "serviceType", FieldError.Required);
        Check(FlagFall, 0, LargestAmount, "flagFall", validation);
        Check(PricePerKm, 0, LargestAmount, "pricePerKm", validation);
        Check(PricePerMinute, 0, LargestAmount, "pricePerMinute", validation);
        Check(MinimumFare, 0, LargestAmount, "minimumFare", validation);
        Check(Rounding, SmallestRounding, LargestRounding, "rounding", validation);
        validation.Require(EffectiveFrom is not { } start || start.UtcTicks % TimeSpan.TicksPerMinute == 0, "effectiveFrom", FieldError.Malformed);
        CheckReference(ApprovalReference, isRequired: false, validation);
    }

    /// <summary>Notes what is wrong with the reference of an approval. It counts as <see cref="PlaceName.Clean"/> writes it.</summary>
    public static void CheckReference(string? text, bool isRequired, Validation validation) =>
        RecordNames.Check(text, isRequired, LongestReference, "approvalReference", validation);

    /// <summary>Notes what is wrong with the reason of a withdrawal.</summary>
    public static void CheckReason(string? text, Validation validation) =>
        RecordNames.Check(text, isRequired: true, LongestReason, "reason", validation);

    private static void Check(decimal? amount, decimal from, decimal to, string field, Validation validation) => validation
        .Require(amount is not null, field, FieldError.Required)
        .Require(amount is null || (amount >= from && amount <= to), field, FieldError.OutOfRange(from, to))
        .Require(amount is not { } typed || typed > to || decimal.Round(typed, 2) == typed, field, FieldError.Malformed);
}

/// <summary>A version as staff see it.</summary>
public sealed class FareRuleView
{
    public required Guid Id { get; init; }

    public required Guid ServiceTypeId { get; init; }

    public required RecordNames ServiceType { get; init; }

    /// <summary>Null for all zones.</summary>
    public required Guid? ZoneId { get; init; }

    /// <summary>Null for all zones.</summary>
    public required RecordNames? Zone { get; init; }

    public required FarePrices Prices { get; init; }

    public required DateTimeOffset? EffectiveFrom { get; init; }

    /// <summary>The start of the next published version of the series, or null.</summary>
    public required DateTimeOffset? EffectiveUntil { get; init; }

    public required string? ApprovalReference { get; init; }

    public required FareRuleState State { get; init; }

    /// <summary>What the version is now.</summary>
    public required FareRuleStanding Standing { get; init; }

    /// <summary>The number that people say, within its series. A draft has none.</summary>
    public required int? Number { get; init; }

    public required DateTimeOffset? PublishedAt { get; init; }

    public required DateTimeOffset? WithdrawnAt { get; init; }

    public required string? WithdrawalReason { get; init; }

    /// <summary>The version of the record that a change names. It has nothing to do with <see cref="Number"/>.</summary>
    public required long RowVersion { get; init; }
}

/// <summary>A version as everybody may see it. It has no approval reference, because that is a matter of the company.</summary>
public sealed class PublishedFareRule
{
    public required Guid Id { get; init; }

    public required Guid ServiceTypeId { get; init; }

    public required RecordNames ServiceType { get; init; }

    /// <summary>Null for all zones.</summary>
    public required Guid? ZoneId { get; init; }

    /// <summary>Null for all zones.</summary>
    public required RecordNames? Zone { get; init; }

    public required int Number { get; init; }

    public required FarePrices Prices { get; init; }

    public required DateTimeOffset EffectiveFrom { get; init; }

    /// <summary>The start of the next version of the series, or null.</summary>
    public required DateTimeOffset? EffectiveUntil { get; init; }
}

/// <summary>What a filter and the form of a new version offer.</summary>
public sealed class FareRuleOffer
{
    /// <summary>Every service type, in its order.</summary>
    public required IReadOnlyList<RecordChoice> ServiceTypes { get; init; }

    /// <summary>Every zone, the oldest first.</summary>
    public required IReadOnlyList<ZoneInfo> Zones { get; init; }

    /// <summary>The currency that a new version gets.</summary>
    public required string Currency { get; init; }

    public required decimal Rounding { get; init; }
}

/// <summary>The sample trips by a version and by the one that it would follow.</summary>
/// <param name="FollowsNumber">The number of the other version, or null when it would be the first one of its series.</param>
/// <param name="Trips">The sample trips, the shortest first.</param>
public sealed record FareComparison(int? FollowsNumber, IReadOnlyList<SampleTrip> Trips);

/// <summary>A trip that nobody made, with its fare by two versions.</summary>
/// <param name="DistanceMetres">Its distance.</param>
/// <param name="DurationSeconds">Its duration.</param>
/// <param name="Fare">The fare by the version.</param>
/// <param name="OtherFare">The fare by the version that it would follow, or null without one.</param>
public sealed record SampleTrip(int DistanceMetres, int DurationSeconds, Money Fare, Money? OtherFare);
