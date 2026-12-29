using Taxi.Shared.Catalog;
using Taxi.Shared.Identity;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Host;

/// <summary>What the trial of a whole trip needs beside its two persons.</summary>
/// <param name="CountsFrom">From this moment on the fare rule of the trial counts, and a rider gets an estimate.</param>
/// <param name="Made">So many records were made or switched on.</param>
internal sealed record TrialRecords(DateTimeOffset CountsFrom, int Made);

/// <summary>
/// The records of the catalog that one trip needs (PLAN-20 section 3.15): a zone when none covers its pickup point, a
/// vehicle type, a service type, a vehicle and a version of a fare rule. It makes what is missing and switches on what is
/// off, through the services of the panel, so each change has its rules and its entry in the audit log. A run knows the
/// records again by their names, which say what they are for.
/// </summary>
internal sealed class TrialCatalog(
    IZones zones,
    IVehicleTypes vehicleTypes,
    IServiceTypes serviceTypes,
    IVehicles vehicles,
    IFareRules fareRules,
    IDriverVehicles driverVehicles,
    TimeProvider clock)
{
    public const string NameArabic = "رحلة تجريبية";
    public const string NameEnglish = "Trial trip";

    /// <summary>It has letters, so nobody takes it for a plate of the street, and no digits that look like a code.</summary>
    public const string Plate = "TRIAL-1";

    private const int Seats = 4;

    /// <summary>Half the side of the zone, some 5 kilometres.</summary>
    private const double Around = 0.05;

    /// <summary>A version must start in the future, so there is always time to publish it.</summary>
    private static readonly TimeSpan LeastWait = TimeSpan.FromSeconds(5);

    private static readonly Actor Who = Actor.System;

    private int _made;

    /// <summary>Makes what is missing, and gives the driver the vehicle.</summary>
    public async Task<TrialRecords> SwitchOnAsync(Guid driver, GeoPoint pickup, CancellationToken cancellationToken)
    {
        await CoverAsync(pickup, cancellationToken);
        var serviceType = await FindServiceTypeAsync(cancellationToken) is { } type
            ? await SwitchOnAsync(type, cancellationToken)
            : Made(await serviceTypes.AddAsync(
                Who,
                new()
                {
                    NameArabic = NameArabic,
                    NameEnglish = NameEnglish,
                    Capacity = Seats,
                    Order = ServiceTypeForm.LastOrder,
                    Mode = DispatchMode.Sequential,
                    IsActive = true,
                },
                cancellationToken));
        var vehicle = await FindVehicleAsync(cancellationToken) is { } known
            ? await SwitchOnAsync(known, cancellationToken)
            : await AddVehicleAsync(serviceType, cancellationToken);
        await driverVehicles.SetAsync(Who, driver, vehicle, cancellationToken);
        return new(await PriceAsync(serviceType, cancellationToken), _made);
    }

    /// <summary>
    /// Switches the service type, the vehicle and the zone of the trial off, so that no rider meets them. The version of the
    /// fare rule stays, because nobody changes a published one, and without its service type it counts for nothing.
    /// </summary>
    /// <returns>So many records were on.</returns>
    public async Task<int> SwitchOffAsync(CancellationToken cancellationToken)
    {
        var count = 0;
        // First the service type, because that is what a rider sees.
        if (await FindServiceTypeAsync(cancellationToken) is { IsActive: true } type)
        {
            await serviceTypes.SwitchAsync(Who, type.Id, false, type.RowVersion, cancellationToken);
            count++;
        }

        if (await FindVehicleAsync(cancellationToken) is { IsActive: true } vehicle)
        {
            await vehicles.SwitchAsync(Who, vehicle.Id, false, vehicle.RowVersion, cancellationToken);
            count++;
        }

        if (await FindZoneAsync(cancellationToken) is { IsActive: true } zone)
        {
            await zones.SwitchAsync(Who, zone.Id, false, zone.RowVersion, cancellationToken);
            count++;
        }

        return count;
    }

    /// <summary>A zone of the company that covers the point is enough. The one of the trial moves with its pickup point.</summary>
    private async Task CoverAsync(GeoPoint pickup, CancellationToken cancellationToken)
    {
        if ((await zones.ListCoveringAsync(pickup, cancellationToken)).Count > 0)
        {
            return;
        }

        var form = new ZoneForm
        {
            NameArabic = NameArabic,
            NameEnglish = NameEnglish,
            Corners =
            [
                new(pickup.Lat - Around, pickup.Lng - Around), new(pickup.Lat - Around, pickup.Lng + Around),
                new(pickup.Lat + Around, pickup.Lng + Around), new(pickup.Lat + Around, pickup.Lng - Around),
            ],
            IsActive = true,
        };
        if (await FindZoneAsync(cancellationToken) is { } zone)
        {
            await zones.ChangeAsync(Who, zone.Id, form, zone.RowVersion, cancellationToken);
        }
        else
        {
            await zones.AddAsync(Who, form, cancellationToken);
        }

        _made++;
    }

    private async Task<Guid> SwitchOnAsync(ServiceTypeView type, CancellationToken cancellationToken)
    {
        if (!type.IsActive)
        {
            await serviceTypes.SwitchAsync(Who, type.Id, true, type.RowVersion, cancellationToken);
            _made++;
        }

        return type.Id;
    }

    private async Task<Guid> SwitchOnAsync(VehicleView vehicle, CancellationToken cancellationToken)
    {
        if (!vehicle.IsActive)
        {
            await vehicles.SwitchAsync(Who, vehicle.Id, true, vehicle.RowVersion, cancellationToken);
            _made++;
        }

        return vehicle.Id;
    }

    private async Task<Guid> AddVehicleAsync(Guid serviceType, CancellationToken cancellationToken)
    {
        var types = await vehicleTypes.ListAsync(Who, NameEnglish, FirstPage, cancellationToken);
        var type = types.Rows.FirstOrDefault(known => known.Names.English == NameEnglish)?.Id
            ?? Made(await vehicleTypes.AddAsync(
                Who, new() { NameArabic = NameArabic, NameEnglish = NameEnglish, Seats = Seats }, cancellationToken));
        return Made(await vehicles.AddAsync(
            Who,
            new()
            {
                Plate = Plate,
                VehicleTypeId = type,
                Colour = VehicleColour.White,
                ServiceTypeId = serviceType,
                IsActive = true,
            },
            cancellationToken));
    }

    /// <summary>The moment from which a version counts for the service type: one of before, or the next full minute.</summary>
    private async Task<DateTimeOffset> PriceAsync(Guid serviceType, CancellationToken cancellationToken)
    {
        var known = (await fareRules.ListAsync(Who, new(serviceType, new(null)), FirstPage, cancellationToken)).Rows
            .Where(version => version.Standing is FareRuleStanding.InForce or FareRuleStanding.Planned)
            .Min(version => version.EffectiveFrom);
        if (known is { } since)
        {
            return since;
        }

        var soon = clock.GetUtcNow() + LeastWait;
        var from = new DateTimeOffset(soon.UtcTicks - (soon.UtcTicks % TimeSpan.TicksPerMinute), TimeSpan.Zero).AddMinutes(1);
        var draft = Made(await fareRules.AddAsync(
            Who,
            new()
            {
                ServiceTypeId = serviceType,
                FlagFall = 100,
                PricePerKm = 20,
                PricePerMinute = 5,
                MinimumFare = 150,
                Rounding = 10,
                EffectiveFrom = from,
            },
            cancellationToken));
        var version = await fareRules.GetAsync(Who, draft, cancellationToken);
        await fareRules.PublishAsync(Who, draft, NameEnglish, version.RowVersion, cancellationToken);
        return from;
    }

    private async Task<ServiceTypeView?> FindServiceTypeAsync(CancellationToken cancellationToken) =>
        (await serviceTypes.ListAsync(Who, new(NameEnglish), FirstPage, cancellationToken)).Rows
            .FirstOrDefault(type => type.Names.English == NameEnglish);

    private async Task<VehicleView?> FindVehicleAsync(CancellationToken cancellationToken) =>
        (await vehicles.ListAsync(Who, new(Plate), FirstPage, cancellationToken)).Rows.FirstOrDefault(vehicle => vehicle.Plate == Plate);

    private async Task<ZoneRow?> FindZoneAsync(CancellationToken cancellationToken) =>
        (await zones.ListAsync(Who, new(NameEnglish), FirstPage, cancellationToken)).Rows.FirstOrDefault(zone => zone.Names.English == NameEnglish);

    private static PageRequest FirstPage => new(1, 100);

    private Guid Made(Guid id)
    {
        _made++;
        return id;
    }
}
