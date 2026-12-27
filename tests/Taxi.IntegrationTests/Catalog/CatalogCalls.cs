using System.Globalization;
using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>What the tests of the records of the catalog have in common. The names and the plates are invented.</summary>
internal static class CatalogCalls
{
    private static int _numbers;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>The first page of a list, with room for everything that a test makes.</summary>
    public static PageRequest All { get; } = new(1, 1000);

    /// <summary>A number that no other test uses, so that names and plates do not meet.</summary>
    public static string NewNumber() => Interlocked.Increment(ref _numbers).ToString("D5", CultureInfo.InvariantCulture);

    public static Actor StaffWith(params string[] permissions) => Actor.Of(new()
    {
        AccountId = Guid.NewGuid(),
        SessionId = Guid.NewGuid(),
        UserName = "sara",
        Name = "سارة",
        Language = Language.Arabic,
        Roles = [],
        Permissions = permissions.ToHashSet(StringComparer.Ordinal),
    });

    /// <summary>Somebody who has every permission but these.</summary>
    public static Actor Without(params string[] permissions) => StaffWith([.. Permissions.All.Except(permissions)]);

    public static ServiceTypeForm TypeForm(
        string? arabic = null, string? english = null, int? capacity = 4, int? order = 1, DispatchMode? mode = DispatchMode.Broadcast, bool isActive = true)
    {
        var number = NewNumber();
        return new()
        {
            NameArabic = arabic ?? $"اقتصادي {number}",
            NameEnglish = english ?? $"Economy {number}",
            Capacity = capacity,
            Order = order,
            Mode = mode,
            IsActive = isActive,
        };
    }

    public static VehicleTypeForm SeatsForm(int? seats = 4, string? arabic = null, string? english = null)
    {
        var number = NewNumber();
        return new() { NameArabic = arabic ?? $"سيدان {number}", NameEnglish = english ?? $"Sedan {number}", Seats = seats };
    }

    public static VehicleForm VehicleForm(
        Guid? vehicleType, Guid? serviceType, string? plate = null, VehicleColour? colour = VehicleColour.White, string? mark = null, bool isActive = true)
    {
        return new()
        {
            Plate = plate ?? $"T {NewNumber()}",
            VehicleTypeId = vehicleType,
            ServiceTypeId = serviceType,
            Colour = colour,
            Mark = mark,
            IsActive = isActive,
        };
    }

    public static ZoneForm ZoneForm(IReadOnlyList<GeoPoint> corners, string? arabic = null, string? english = null, bool isActive = true) =>
        new() { NameArabic = arabic ?? $"منطقة {NewNumber()}", NameEnglish = english, Corners = corners, IsActive = isActive };

    /// <summary>The test rule of F-04, for one service type. Its amounts are invented.</summary>
    public static FareRuleForm RuleForm(
        Guid? serviceType,
        Guid? zone = null,
        DateTimeOffset? start = null,
        string? reference = null,
        decimal? flagFall = 100,
        decimal? pricePerKm = 20,
        decimal? pricePerMinute = 5,
        decimal? minimumFare = 150,
        decimal? rounding = 10) => new()
        {
            ServiceTypeId = serviceType,
            ZoneId = zone,
            EffectiveFrom = start,
            ApprovalReference = reference,
            FlagFall = flagFall,
            PricePerKm = pricePerKm,
            PricePerMinute = pricePerMinute,
            MinimumFare = minimumFare,
            Rounding = rounding,
        };

    /// <summary>
    /// The code of the refusal, or its fields with their codes, and with the number or the sentence that says what
    /// stands in the way. Empty when the call worked.
    /// </summary>
    public static Task<string> RefusalAsync<TService>(this StaffServer server, Func<TService, Task> call)
        where TService : notnull => RefusalAsync(() => server.CallAsync(call));

    /// <inheritdoc cref="RefusalAsync{TService}(StaffServer, Func{TService, Task})"/>
    public static async Task<string> RefusalAsync(Func<Task> call)
    {
        try
        {
            await call();
            return "";
        }
        catch (AppException refusal)
        {
            return refusal.Fields is { } fields
                ? string.Join(", ", fields.OrderBy(field => field.Key, StringComparer.Ordinal).Select(field => $"{field.Key}: {field.Value[0].Code}"))
                : refusal.InTheWay is { } number
                    ? string.Create(CultureInfo.InvariantCulture, $"{refusal.Error.Code} {number}")
                    : refusal.Reason is { } reason
                        ? $"{refusal.Error.Code} {reason.English}"
                        : refusal.Error.Code;
        }
    }

    /// <summary>The entries of the audit log about a record.</summary>
    public static Task<List<string>> EntriesAsync(this StaffServer server, Guid id) => server.RecordedAsync(id.ToString(), "catalog");

    public static Task<Guid> AddAsync(this StaffServer server, ServiceTypeForm form) =>
        server.CallAsync<IServiceTypes, Guid>(types => types.AddAsync(Actor.System, form, Cancellation));

    public static Task<Guid> AddAsync(this StaffServer server, VehicleTypeForm form) =>
        server.CallAsync<IVehicleTypes, Guid>(types => types.AddAsync(Actor.System, form, Cancellation));

    public static Task<Guid> AddAsync(this StaffServer server, VehicleForm form) =>
        server.CallAsync<IVehicles, Guid>(vehicles => vehicles.AddAsync(Actor.System, form, Cancellation));

    public static Task<Guid> AddAsync(this StaffServer server, ZoneForm form) =>
        server.CallAsync<IZones, Guid>(zones => zones.AddAsync(Actor.System, form, Cancellation));

    public static Task<Guid> AddAsync(this StaffServer server, FareRuleForm form) =>
        server.CallAsync<IFareRules, Guid>(rules => rules.AddAsync(Actor.System, form, Cancellation));

    /// <summary>Publishes a draft that nobody changed. The approval is invented.</summary>
    public static Task PublishAsync(this StaffServer server, Guid id) =>
        server.CallAsync<IFareRules>(rules => rules.PublishAsync(Actor.System, id, "A-1", 1, Cancellation));

    /// <summary>A published version. Its start has to lie in the future.</summary>
    public static async Task<Guid> AddPublishedAsync(this StaffServer server, FareRuleForm form)
    {
        var id = await server.AddAsync(form);
        await server.PublishAsync(id);
        return id;
    }

    public static Task<FareRuleView> RuleAsync(this StaffServer server, Guid id) =>
        server.CallAsync<IFareRules, FareRuleView>(rules => rules.GetAsync(Actor.System, id, Cancellation));

    public static Task<VehicleView> VehicleAsync(this StaffServer server, Guid id) =>
        server.CallAsync<IVehicles, VehicleView>(vehicles => vehicles.GetAsync(Actor.System, id, Cancellation));

    public static Task<ServiceTypeView> TypeAsync(this StaffServer server, Guid id) =>
        server.CallAsync<IServiceTypes, ServiceTypeView>(types => types.GetAsync(Actor.System, id, Cancellation));
}
