using Microsoft.AspNetCore.Mvc;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Catalog;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Catalog;

/// <summary>The vehicles, one of the two lists of S-A-09. Nothing here says who drives one.</summary>
[Area("Catalog")]
internal sealed class VehiclePages(IVehicles vehicles, IVehicleTypes vehicleTypes, IServiceTypes serviceTypes, IRequestContext request, ISettings settings)
    : RecordPages<VehicleView>(request, settings, new(PanelText.Vehicles, PanelText.Vehicle, PanelText.VehicleNew, PanelText.VehicleDelete))
{
    private const string Base = PanelRoutes.Vehicles;
    private const string See = Permissions.Catalog.ServiceTypeView;
    private const string Manage = Permissions.Catalog.VehicleManage;

    protected override string Address => Base;

    protected override string Permission => Manage;

    protected override IReadOnlyDictionary<string, string?> Offer { get; } = new Dictionary<string, string?> { [PanelForm.Active] = PanelField.On };

    [HttpGet(Base)]
    [NeedsPermission(See, Manage)]
    public async Task<IActionResult> List()
    {
        var service = ChoiceFilter("serviceType", PanelText.ServiceType, await ServiceTypesAsync());
        var type = ChoiceFilter("vehicleType", PanelText.VehicleType, await VehicleTypesAsync());
        var filter = new VehicleFilter(Query(Text), IdOf(service), IdOf(type), ActiveQuery());
        return View("Vehicles", ListOf(
            await vehicles.ListAsync(Actor, filter, await PageAsync(), Cancellation), TextFilter(PanelText.FilterVehicle), service, type, ActiveFilter()));

        static Guid? IdOf(PanelField choice) => string.IsNullOrEmpty(choice.Value) ? null : Guid.Parse(choice.Value);
    }

    [HttpGet(Base + RecordRoutes.New)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> New() => EmptyFormAsync();

    [HttpPost(Base + RecordRoutes.New)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Create() => CreateAsync(typed => vehicles.AddAsync(Actor, FormOf(typed), Cancellation));

    [HttpGet(Base + RecordRoutes.One)]
    [NeedsPermission(See, Manage)]
    public Task<IActionResult> Show() => RecordAsync();

    [HttpPost(Base + RecordRoutes.One)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Save() =>
        SaveAsync((id, typed, version) => vehicles.ChangeAsync(Actor, id, FormOf(typed), version, Cancellation));

    [HttpPost(Base + RecordRoutes.Active)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Switch() =>
        SwitchAsync((id, isActive, version) => vehicles.SwitchAsync(Actor, id, isActive, version, Cancellation));

    [HttpGet(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Ask() => AskAsync();

    [HttpPost(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Delete() => RemoveAsync((id, version) => vehicles.RemoveAsync(Actor, id, version, Cancellation));

    protected override Task<VehicleView> FindAsync(Guid id) => vehicles.GetAsync(Actor, id, Cancellation);

    protected override RecordValues ValuesOf(VehicleView record) => new(
        new Dictionary<string, string?>
        {
            ["plate"] = record.Plate,
            ["vehicleType"] = record.VehicleType.Id.ToString(),
            ["colour"] = record.Colour.ToString(),
            ["serviceType"] = record.ServiceType.Id.ToString(),
            ["mark"] = record.Mark,
            [PanelForm.Active] = record.IsActive ? PanelField.On : null,
        },
        record.RowVersion,
        record.IsActive);

    protected override async Task<IReadOnlyList<PanelField>> FieldsAsync(Func<string, string?> values, VehicleView? record) =>
    [
        NameField("plate", PanelText.Plate, VehicleForm.LongestPlate, isRequired: true, values),
        ChoiceField("vehicleType", PanelText.VehicleType, await VehicleTypesAsync(), values),
        ChoiceField("colour", PanelText.Colour, Colours(), values),
        ChoiceField("serviceType", PanelText.ServiceType, await ServiceTypesAsync(), values),
        NameField("mark", PanelText.DistinguishingMark, VehicleForm.LongestMark, isRequired: false, values) with { Hint = Say(PanelText.MarkHint) },
        ActiveField(values),
    ];

    private async Task<IReadOnlyList<PanelOption>> VehicleTypesAsync() =>
        OptionsOf(await vehicleTypes.ListChoicesAsync(Actor, Cancellation), PanelText.ChoiceWithSeats);

    private async Task<IReadOnlyList<PanelOption>> ServiceTypesAsync() =>
        OptionsOf(await serviceTypes.ListChoicesAsync(Actor, Cancellation), PanelText.ChoiceWithCapacity);

    private List<PanelOption> Colours() =>
        [.. Enum.GetValues<VehicleColour>().Select(colour => new PanelOption(colour.ToString(), VehicleColours.NameOf(colour).In(Language)))];

    private static VehicleForm FormOf(TypedForm typed)
    {
        var form = new VehicleForm
        {
            Plate = typed.Text("plate"),
            VehicleTypeId = typed.Record("vehicleType"),
            Colour = typed.Choice<VehicleColour>("colour"),
            ServiceTypeId = typed.Record("serviceType"),
            Mark = typed.Text("mark"),
            IsActive = typed.Flag(PanelForm.Active),
        };
        typed.ThrowIfUnread(form.Check);
        return form;
    }
}
