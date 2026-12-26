using System.Globalization;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>
/// One version of the fare rule of a service type in a zone, or for all zones (C-08). Together they are a
/// series. Only a draft changes: a published version keeps what it says for ever.
/// </summary>
internal sealed class FareRuleVersion : CatalogRecord
{
    public Guid ServiceTypeId { get; private set; }

    public ServiceType ServiceType { get; private set; } = null!;

    /// <summary>Null for all zones.</summary>
    public Guid? ZoneId { get; private set; }

    public Zone? Zone { get; private set; }

    public decimal FlagFall { get; private set; }

    public decimal PricePerKm { get; private set; }

    public decimal PricePerMinute { get; private set; }

    public decimal MinimumFare { get; private set; }

    public decimal Rounding { get; private set; }

    /// <summary>The one of the setting when the version was made. A later change of the setting changes no version.</summary>
    public required string Currency { get; init; }

    /// <summary>To the minute. Only a draft may have none.</summary>
    public DateTimeOffset? EffectiveFrom { get; private set; }

    /// <summary>What a person typed. Nothing here checks an approval.</summary>
    public string? ApprovalReference { get; private set; }

    public FareRuleState State { get; private set; } = FareRuleState.Draft;

    /// <summary>Its place among the published versions of its series, from 1. A withdrawn one keeps it.</summary>
    public int? Number { get; private set; }

    public DateTimeOffset? PublishedAt { get; private set; }

    public DateTimeOffset? WithdrawnAt { get; private set; }

    public string? WithdrawalReason { get; private set; }

    public FarePrices Prices => new()
    {
        FlagFall = FlagFall,
        PricePerKm = PricePerKm,
        PricePerMinute = PricePerMinute,
        MinimumFare = MinimumFare,
        Rounding = Rounding,
        Currency = Currency,
    };

    public override IReadOnlyList<(string Field, string? Value)> Values =>
    [
        ("service_type", ServiceType.NameArabic),
        ("zone", Zone?.NameArabic),
        ("flag_fall", Write(FlagFall)),
        ("price_per_km", Write(PricePerKm)),
        ("price_per_minute", Write(PricePerMinute)),
        ("minimum_fare", Write(MinimumFare)),
        ("rounding", Write(Rounding)),
        ("effective_from", Start),
        ("approval_reference", ApprovalReference),
    ];

    /// <summary>The start as the audit log writes it.</summary>
    public string? Start => EffectiveFrom?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture);

    public bool HasStarted(DateTimeOffset now) => EffectiveFrom <= now;

    /// <summary>What a version is at a moment, C-08 BR-5.</summary>
    /// <param name="next">The start of the next published version of its series, or null.</param>
    /// <param name="now">The moment.</param>
    public FareRuleStanding StandingAt(DateTimeOffset? next, DateTimeOffset now) => State switch
    {
        FareRuleState.Draft => FareRuleStanding.Draft,
        FareRuleState.Withdrawn => FareRuleStanding.Withdrawn,
        _ when !HasStarted(now) => FareRuleStanding.Planned,
        _ => next <= now ? FareRuleStanding.Ended : FareRuleStanding.InForce,
    };

    /// <summary>What a draft says.</summary>
    /// <param name="serviceType">The service type of its series.</param>
    /// <param name="zone">The zone of its series, or null for all zones.</param>
    /// <param name="form">A form without a fault.</param>
    /// <param name="reference">The clean reference, or null.</param>
    public void Fill(ServiceType serviceType, Zone? zone, FareRuleForm form, string? reference)
    {
        (ServiceTypeId, ServiceType) = (serviceType.Id, serviceType);
        (ZoneId, Zone) = (zone?.Id, zone);
        (FlagFall, PricePerKm, PricePerMinute) = (form.FlagFall!.Value, form.PricePerKm!.Value, form.PricePerMinute!.Value);
        (MinimumFare, Rounding) = (form.MinimumFare!.Value, form.Rounding!.Value);
        (EffectiveFrom, ApprovalReference) = (form.EffectiveFrom, reference);
    }

    public void Publish(int number, string reference, DateTimeOffset now) =>
        (State, Number, ApprovalReference, PublishedAt) = (FareRuleState.Published, number, reference, now);

    public void Withdraw(string reason, DateTimeOffset now) =>
        (State, WithdrawalReason, WithdrawnAt) = (FareRuleState.Withdrawn, reason, now);

    private string Write(decimal amount) => new Money(amount, Currency).ToString();
}
