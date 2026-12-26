using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Catalog;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Catalog;

/// <summary>The vehicle types, one of the two lists of S-A-09. A type has no flag.</summary>
[Area("Catalog")]
internal sealed class VehicleTypePages(IVehicleTypes types, IRequestContext request, ISettings settings)
    : RecordPages<VehicleTypeView>(request, settings, new(PanelText.VehicleTypes, PanelText.VehicleType, PanelText.VehicleTypeNew, PanelText.VehicleTypeDelete))
{
    private const string Base = PanelRoutes.VehicleTypes;
    private const string See = Permissions.Catalog.ServiceTypeView;
    private const string Manage = Permissions.Catalog.VehicleManage;

    protected override string Address => Base;

    protected override string Permission => Manage;

    [HttpGet(Base)]
    [NeedsPermission(See, Manage)]
    public async Task<IActionResult> List() =>
        View("VehicleTypes", ListOf(await types.ListAsync(Actor, Query(Text), await PageAsync(), Cancellation), TextFilter(PanelText.FilterName)));

    [HttpGet(Base + RecordRoutes.New)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> New() => EmptyFormAsync();

    [HttpPost(Base + RecordRoutes.New)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Create() => CreateAsync(typed => types.AddAsync(Actor, FormOf(typed), Cancellation));

    [HttpGet(Base + RecordRoutes.One)]
    [NeedsPermission(See, Manage)]
    public Task<IActionResult> Show() => RecordAsync();

    [HttpPost(Base + RecordRoutes.One)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Save() =>
        SaveAsync((id, typed, version) => types.ChangeAsync(Actor, id, FormOf(typed), version, Cancellation));

    [HttpGet(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Ask() => AskAsync();

    [HttpPost(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Delete() => RemoveAsync((id, version) => types.RemoveAsync(Actor, id, version, Cancellation));

    protected override Task<VehicleTypeView> FindAsync(Guid id) => types.GetAsync(Actor, id, Cancellation);

    protected override RecordValues ValuesOf(VehicleTypeView record) => new(
        new Dictionary<string, string?>
        {
            ["nameArabic"] = record.Names.Arabic,
            ["nameEnglish"] = record.Names.English,
            ["seats"] = record.Seats.ToString(CultureInfo.InvariantCulture),
        },
        record.RowVersion,
        IsActive: null);

    protected override Task<IReadOnlyList<PanelField>> FieldsAsync(Func<string, string?> values, VehicleTypeView? record) => Task.FromResult<IReadOnlyList<PanelField>>(
    [
        NameField("nameArabic", PanelText.NameArabic, VehicleTypeForm.LongestName, isRequired: true, values),
        NameField("nameEnglish", PanelText.NameEnglish, VehicleTypeForm.LongestName, isRequired: true, values),
        NumberField("seats", PanelText.Seats, PanelText.SeatLimits, 1, VehicleTypeForm.MostSeats, values),
    ]);

    private static VehicleTypeForm FormOf(TypedForm typed)
    {
        var form = new VehicleTypeForm
        {
            NameArabic = typed.Text("nameArabic"),
            NameEnglish = typed.Text("nameEnglish"),
            Seats = typed.Number("seats"),
        };
        typed.ThrowIfUnread(form.Check);
        return form;
    }
}
