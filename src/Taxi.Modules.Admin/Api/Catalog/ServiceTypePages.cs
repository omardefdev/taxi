using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Catalog;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Catalog;

/// <summary>The service types, S-A-11.</summary>
[Area("Catalog")]
internal sealed class ServiceTypePages(IServiceTypes types, IRequestContext request, ISettings settings)
    : RecordPages<ServiceTypeView>(request, settings, new(PanelText.ServiceTypes, PanelText.ServiceType, PanelText.ServiceTypeNew, PanelText.ServiceTypeDelete))
{
    private const string Base = PanelRoutes.ServiceTypes;
    private const string See = Permissions.Catalog.ServiceTypeView;
    private const string Manage = Permissions.Catalog.ServiceTypeManage;

    protected override string Address => Base;

    protected override string Permission => Manage;

    /// <summary>The mode is the default of <c>cfg.dispatch.mode</c> in docs/spec/06-settings.md. A new type waits for its price.</summary>
    protected override IReadOnlyDictionary<string, string?> Offer { get; } = new Dictionary<string, string?>
    {
        ["order"] = "1",
        ["mode"] = nameof(DispatchMode.Broadcast),
        [PanelForm.Active] = PanelField.On,
    };

    [HttpGet(Base)]
    [NeedsPermission(See, Manage)]
    public async Task<IActionResult> List()
    {
        var page = await types.ListAsync(Actor, new(Query(Text), ActiveQuery()), await PageAsync(), Cancellation);
        return View("ServiceTypes", ListOf(page, TextFilter(PanelText.FilterName), ActiveFilter()));
    }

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

    [HttpPost(Base + RecordRoutes.Active)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Switch() =>
        SwitchAsync((id, isActive, version) => types.SwitchAsync(Actor, id, isActive, version, Cancellation));

    [HttpGet(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Ask() => AskAsync();

    [HttpPost(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Delete() => RemoveAsync((id, version) => types.RemoveAsync(Actor, id, version, Cancellation));

    /// <summary>The mode in the words of a page.</summary>
    public static PanelText WordsOf(DispatchMode mode) => mode switch
    {
        DispatchMode.Broadcast => PanelText.ModeBroadcast,
        DispatchMode.Sequential => PanelText.ModeSequential,
        DispatchMode.Manual => PanelText.ModeManual,
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };

    protected override Task<ServiceTypeView> FindAsync(Guid id) => types.GetAsync(Actor, id, Cancellation);

    protected override RecordValues ValuesOf(ServiceTypeView record) => new(
        new Dictionary<string, string?>
        {
            ["nameArabic"] = record.Names.Arabic,
            ["nameEnglish"] = record.Names.English,
            ["capacity"] = record.Capacity.ToString(CultureInfo.InvariantCulture),
            ["order"] = record.Order.ToString(CultureInfo.InvariantCulture),
            ["mode"] = record.Mode.ToString(),
            [PanelForm.Active] = record.IsActive ? PanelField.On : null,
        },
        record.RowVersion,
        record.IsActive);

    protected override Task<IReadOnlyList<PanelField>> FieldsAsync(Func<string, string?> values, ServiceTypeView? record) => Task.FromResult<IReadOnlyList<PanelField>>(
    [
        NameField("nameArabic", PanelText.NameArabic, ServiceTypeForm.LongestName, isRequired: true, values),
        NameField("nameEnglish", PanelText.NameEnglish, ServiceTypeForm.LongestName, isRequired: true, values),
        NumberField("capacity", PanelText.Capacity, PanelText.CapacityLimits, 1, ServiceTypeForm.MostPassengers, values),
        NumberField("order", PanelText.Order, PanelText.OrderLimits, 1, ServiceTypeForm.LastOrder, values),
        ChoiceField("mode", PanelText.DispatchMode, [.. Enum.GetValues<DispatchMode>().Select(mode => new PanelOption(mode.ToString(), Say(WordsOf(mode))))], values),
        ActiveField(values),
    ]);

    private static ServiceTypeForm FormOf(TypedForm typed)
    {
        var form = new ServiceTypeForm
        {
            NameArabic = typed.Text("nameArabic"),
            NameEnglish = typed.Text("nameEnglish"),
            Capacity = typed.Number("capacity"),
            Order = typed.Number("order"),
            Mode = typed.Choice<DispatchMode>("mode"),
            IsActive = typed.Flag(PanelForm.Active),
        };
        typed.ThrowIfUnread(form.Check);
        return form;
    }
}
