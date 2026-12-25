using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Catalog.Application.Fares;

/// <summary>Manages the versions of the fare rules (C-08, F-15.2).</summary>
internal sealed class FareRuleService(
    IFareRuleStore store,
    IServiceTypeStore serviceTypes,
    IZoneStore zones,
    RecordChanges changes,
    OverlapRule overlaps,
    ISettings settings,
    TimeProvider clock) : IFareRules
{
    private const string Kind = "fare_rule";

    /// <summary>The sample trips of F-15 BR-5: a short one, one across the city, and one out of it.</summary>
    private static readonly (int Metres, int Seconds)[] Samples = [(2_000, 6 * 60), (7_000, 18 * 60), (20_000, 40 * 60)];

    private static readonly FieldError NotInTheFuture = new(
        FieldError.OutOfRange(0, 0).Code, new("يجب أن يكون بدء السريان في المستقبل.", "The start must lie in the future."));

    public async Task<ListPage<FareRuleView>> ListAsync(Actor actor, FareRuleFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        RequireSight(actor);
        var now = clock.GetUtcNow();
        return (await store.ListAsync(filter, page, now, cancellationToken)).Select(found => ViewOf(found, now));
    }

    public async Task<FareRuleView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        RequireSight(actor);
        return ViewOf(await ReadAsync(id, cancellationToken), clock.GetUtcNow());
    }

    public async Task<FareRuleOffer> GetOfferAsync(Actor actor, CancellationToken cancellationToken)
    {
        RequireSight(actor);
        return new()
        {
            ServiceTypes = [.. (await serviceTypes.ListAllAsync(cancellationToken)).Select(ServiceTypeService.ChoiceOf)],
            Zones = await zones.ListNamesAsync(cancellationToken),
            Currency = await settings.GetAsync(CatalogSettings.FareCurrency, cancellationToken),
            Rounding = await settings.GetAsync(CatalogSettings.FareRounding, cancellationToken),
        };
    }

    public async Task<FareComparison> CompareAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        RequireSight(actor);
        var version = (await ReadAsync(id, cancellationToken)).Version;
        var other = await store.ReadInForceAsync(
            version.ServiceTypeId, version.ZoneId, version.EffectiveFrom ?? clock.GetUtcNow(), cancellationToken);
        return new(other?.Number, [.. Samples.Select(trip => new SampleTrip(trip.Metres, trip.Seconds, FareOf(version, trip), other is null ? null : FareOf(other, trip)))]);

        static Money FareOf(FareRuleVersion version, (int Metres, int Seconds) trip) =>
            FareCalculation.Of(version.Prices, trip.Metres, trip.Seconds).Total;
    }

    public async Task<Guid> AddAsync(Actor actor, FareRuleForm form, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.FareRuleManage);
        Check(form);
        var (id, now) = changes.New();
        var version = new FareRuleVersion
        {
            Id = id,
            Currency = await settings.GetAsync(CatalogSettings.FareCurrency, cancellationToken),
            CreatedAt = now,
            UpdatedAt = now,
        };
        return await changes.AddAsync(store, Kind, actor, version, record => FillAsync(record, form, cancellationToken), cancellationToken);
    }

    public Task ChangeAsync(Actor actor, Guid id, FareRuleForm form, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.FareRuleManage);
        Check(form);
        return changes.ChangeAsync(
            store,
            Kind,
            actor,
            id,
            rowVersion,
            version => FillAsync(version, form, cancellationToken),
            _ => Task.CompletedTask,
            cancellationToken,
            RefuseUnlessDraft);
    }

    public Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.FareRuleManage);
        return changes.RemoveAsync(
            store, Kind, actor, id, rowVersion, usedAs: null, countVehicles: null, cancellationToken, RefuseUnlessDraft);
    }

    public Task PublishAsync(Actor actor, Guid id, string? approvalReference, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.FareRulePublish);
        return changes.StepAsync(
            store,
            Kind,
            "published",
            actor,
            id,
            rowVersion,
            RefuseUnlessDraft,
            async (version, now) =>
            {
                var validation = new Validation()
                    .Require(version.EffectiveFrom is not null, "effectiveFrom", FieldError.Required)
                    .Require(!version.HasStarted(now), "effectiveFrom", NotInTheFuture);
                FareRuleForm.CheckReference(approvalReference, isRequired: true, validation);
                validation.ThrowIfAny();
                if (await store.IsStartTakenAsync(version, cancellationToken))
                {
                    throw new AppException(CatalogErrors.FareRuleStartTaken);
                }

                await overlaps.RefuseAsync(version, cancellationToken);
                var draft = version.ApprovalReference;
                version.Publish(await store.NextNumberAsync(version, cancellationToken), PlaceName.Clean(approvalReference), now);
                return
                [
                    AuditChange.Of("number", null, FormattableString.Invariant($"{version.Number}")),
                    AuditChange.Of("effective_from", version.Start, version.Start),
                    AuditChange.Of("approval_reference", draft, version.ApprovalReference),
                ];
            },
            cancellationToken);
    }

    public Task WithdrawAsync(Actor actor, Guid id, string? reason, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.FareRulePublish);
        return changes.StepAsync(
            store,
            Kind,
            "withdrawn",
            actor,
            id,
            rowVersion,
            RefuseUnlessItCanBeWithdrawn,
            (version, now) =>
            {
                var validation = new Validation();
                FareRuleForm.CheckReason(reason, validation);
                validation.ThrowIfAny();
                version.Withdraw(PlaceName.Clean(reason), now);
                return Task.FromResult<IReadOnlyList<AuditChange>>([AuditChange.Of("reason", null, version.WithdrawalReason)]);
            },
            cancellationToken);
    }

    public async Task<IReadOnlyList<PublishedFareRule>> ListPublishedAsync(CancellationToken cancellationToken) =>
    [
        .. (await store.ListPublishedAsync(clock.GetUtcNow(), cancellationToken)).Select(found => new PublishedFareRule
        {
            Id = found.Version.Id,
            ServiceTypeId = found.Version.ServiceTypeId,
            ServiceType = found.ServiceType,
            ZoneId = found.Version.ZoneId,
            Zone = found.Zone,
            Number = found.Version.Number!.Value,
            Prices = found.Version.Prices,
            EffectiveFrom = found.Version.EffectiveFrom!.Value,
            EffectiveUntil = found.Next,
        }),
    ];

    private static void RequireSight(Actor actor) =>
        actor.Require(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.FareRuleManage, Permissions.Catalog.FareRulePublish);

    /// <summary>The state comes before the version of the row: it says more than that somebody was faster.</summary>
    private static void RefuseUnlessDraft(FareRuleVersion version, DateTimeOffset now)
    {
        if (version.State != FareRuleState.Draft)
        {
            throw new AppException(CatalogErrors.FareRuleFixed);
        }
    }

    private static void RefuseUnlessItCanBeWithdrawn(FareRuleVersion version, DateTimeOffset now)
    {
        // There is nothing to withdraw at a draft: it is deleted.
        ErrorCode? refusal = version.State switch
        {
            FareRuleState.Draft => CommonErrors.NotFound,
            FareRuleState.Withdrawn => CatalogErrors.FareRuleFixed,
            _ => version.HasStarted(now) ? CatalogErrors.FareRuleStarted : null,
        };
        if (refusal is not null)
        {
            throw new AppException(refusal);
        }
    }

    private static void Check(FareRuleForm form)
    {
        var validation = new Validation();
        form.Check(validation);
        validation.ThrowIfAny();
    }

    /// <summary>What the form says. The service type and the zone are those of this moment.</summary>
    private async Task FillAsync(FareRuleVersion version, FareRuleForm form, CancellationToken cancellationToken)
    {
        var (serviceType, zone) = await store.FindSeriesAsync(form.ServiceTypeId!.Value, form.ZoneId, cancellationToken);
        new Validation()
            .Require(serviceType is not null, "serviceType", FieldError.UnknownValue)
            .Require(zone is not null || form.ZoneId is null, "zone", FieldError.UnknownValue)
            .ThrowIfAny();
        version.Fill(serviceType!, zone, form, PlaceName.Clean(form.ApprovalReference) is { Length: > 0 } reference ? reference : null);
    }

    private async Task<FoundVersion> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        await store.ReadAsync(id, cancellationToken) ?? throw new AppException(CommonErrors.NotFound);

    private static FareRuleView ViewOf(FoundVersion found, DateTimeOffset now) => new()
    {
        Id = found.Version.Id,
        ServiceTypeId = found.Version.ServiceTypeId,
        ServiceType = found.ServiceType,
        ZoneId = found.Version.ZoneId,
        Zone = found.Zone,
        Prices = found.Version.Prices,
        EffectiveFrom = found.Version.EffectiveFrom,
        EffectiveUntil = found.Version.State == FareRuleState.Published ? found.Next : null,
        ApprovalReference = found.Version.ApprovalReference,
        State = found.Version.State,
        Standing = found.Version.StandingAt(found.Next, now),
        Number = found.Version.Number,
        PublishedAt = found.Version.PublishedAt,
        WithdrawnAt = found.Version.WithdrawnAt,
        WithdrawalReason = found.Version.WithdrawalReason,
        RowVersion = found.Version.RowVersion,
    };
}
