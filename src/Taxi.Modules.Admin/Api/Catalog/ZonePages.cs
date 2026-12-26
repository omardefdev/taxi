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

/// <summary>The zones, S-A-12. Their list has a map with all of them, and their form a drawing.</summary>
[Area("Catalog")]
internal sealed class ZonePages(IZones zones, IServiceArea serviceArea, IRequestContext request, ISettings settings)
    : RecordPages<ZoneView>(request, settings, new(PanelText.Zones, PanelText.Zone, PanelText.ZoneNew, PanelText.ZoneDelete))
{
    private const string Base = PanelRoutes.Zones;
    private const string See = Permissions.Catalog.ServiceTypeView;
    private const string Manage = Permissions.Catalog.ZoneManage;

    protected override string Address => Base;

    protected override string Permission => Manage;

    protected override IReadOnlyDictionary<string, string?> Offer { get; } = new Dictionary<string, string?> { [PanelForm.Active] = PanelField.On };

    [HttpGet(Base)]
    [NeedsPermission(See, Manage)]
    [ShowsMap]
    public async Task<IActionResult> List()
    {
        var page = await zones.ListAsync(Actor, new(Query(Text), ActiveQuery()), await PageAsync(), Cancellation);
        var all = await zones.ListAllAsync(Actor, Cancellation);
        var list = ListOf(page, TextFilter(PanelText.FilterName), ActiveFilter());
        return View("Zones", new ZoneList(
            list with { Frame = list.Frame with { Map = new() { Areas = [.. all.Select(zone => AreaOf(zone, LookOf(zone)))] } } },
            await serviceArea.IsClosedAsync(Cancellation)));
    }

    [HttpGet(Base + RecordRoutes.New)]
    [NeedsPermission(Manage)]
    [ShowsMap]
    public Task<IActionResult> New() => EmptyFormAsync();

    [HttpPost(Base + RecordRoutes.New)]
    [NeedsPermission(Manage)]
    [ShowsMap]
    public Task<IActionResult> Create() => CreateAsync(typed => zones.AddAsync(Actor, FormOf(typed), Cancellation));

    [HttpGet(Base + RecordRoutes.One)]
    [NeedsPermission(See, Manage)]
    [ShowsMap]
    public Task<IActionResult> Show() => RecordAsync();

    [HttpPost(Base + RecordRoutes.One)]
    [NeedsPermission(Manage)]
    [ShowsMap]
    public Task<IActionResult> Save() =>
        SaveAsync((id, typed, version) => zones.ChangeAsync(Actor, id, FormOf(typed), version, Cancellation));

    [HttpPost(Base + RecordRoutes.Active)]
    [NeedsPermission(Manage)]
    [ShowsMap]
    public Task<IActionResult> Switch() =>
        SwitchAsync((id, isActive, version) => zones.SwitchAsync(Actor, id, isActive, version, Cancellation));

    [HttpGet(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Ask() => AskAsync();

    [HttpPost(Base + RecordRoutes.Delete)]
    [NeedsPermission(Manage)]
    public Task<IActionResult> Delete() => RemoveAsync((id, version) => zones.RemoveAsync(Actor, id, version, Cancellation));

    protected override Task<ZoneView> FindAsync(Guid id) => zones.GetAsync(Actor, id, Cancellation);

    protected override RecordValues ValuesOf(ZoneView record) => new(
        new Dictionary<string, string?>
        {
            ["nameArabic"] = record.Names.Arabic,
            ["nameEnglish"] = record.Names.English,
            [CornerText.Field] = CornerText.Write(record.Border.Corners),
            [PanelForm.Active] = record.IsActive ? PanelField.On : null,
        },
        record.RowVersion,
        record.IsActive);

    protected override Task<IReadOnlyList<PanelField>> FieldsAsync(Func<string, string?> values, ZoneView? record) => Task.FromResult<IReadOnlyList<PanelField>>(
    [
        NameField("nameArabic", PanelText.NameArabic, ZoneForm.LongestName, isRequired: true, values),
        NameField("nameEnglish", PanelText.NameEnglish, ZoneForm.LongestName, isRequired: false, values) with { Hint = Say(PanelText.OptionalHint) },
        new(CornerText.Field, PanelText.Corners, PanelFieldKind.Lines, values(CornerText.Field)) { IsRequired = true, Hint = Say(PanelText.CornersHint) },
        ActiveField(values),
    ]);

    /// <summary>The form draws the zone beside the other ones. Who may only see gets the zone alone.</summary>
    protected override async Task<PanelMap?> MapAsync(Func<string, string?> values, Guid? id, AppException? refusal, bool isForm)
    {
        if (!isForm)
        {
            var zone = await FindAsync(id!.Value);
            return new() { Areas = [AreaOf(zone, LookOf(zone))] };
        }

        var others = (await zones.ListAllAsync(Actor, Cancellation)).Where(zone => zone.Id != id);
        return new()
        {
            Areas = [.. others.Select(zone => AreaOf(zone, PanelAreaKind.Beside))],
            Draw = new(CornerText.Field, CornerText.Read(values(CornerText.Field), out _), refusal?.At),
        };
    }

    private PanelArea AreaOf(ZoneView zone, PanelAreaKind look) => new(look, zone.Border.Corners, zone.Names.In(Language));

    private static PanelAreaKind LookOf(ZoneView zone) => zone.IsActive ? PanelAreaKind.Active : PanelAreaKind.Inactive;

    private static ZoneForm FormOf(TypedForm typed)
    {
        var corners = CornerText.Read(typed.Text(CornerText.Field), out var error);
        if (error is not null)
        {
            typed.Note(CornerText.Field, error);
        }

        var form = new ZoneForm
        {
            NameArabic = typed.Text("nameArabic"),
            NameEnglish = typed.Text("nameEnglish"),
            Corners = corners,
            IsActive = typed.Flag(PanelForm.Active),
        };
        typed.ThrowIfUnread(form.Check);
        return form;
    }
}

/// <summary>The page with every zone.</summary>
/// <param name="List">The zones of this page of the list. Its map has every zone.</param>
/// <param name="IsClosed">Whether no trip can start anywhere (PLAN-14 section 3.4).</param>
internal sealed record ZoneList(RecordList<ZoneRow> List, bool IsClosed);
