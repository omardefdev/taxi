using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Panel;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Catalog;

/// <summary>The places of the company, S-A-14. One permission is for all of it, so nobody may only see them.</summary>
[Area("Catalog")]
[NeedsPermission(Permissions.Catalog.PlaceManage)]
internal sealed class PlacePages(IPlaces places, IRequestContext request, ISettings settings)
    : RecordPages<PlaceView>(request, settings, new(PanelText.Places, PanelText.Place, PanelText.PlaceNew, PanelText.PlaceDelete))
{
    private const string Base = PanelRoutes.Places;
    private const string Latitude = "lat";
    private const string Longitude = "lng";

    /// <summary>Near enough to see the streets around a place.</summary>
    private const double Near = 16;

    protected override string Address => Base;

    protected override string Permission => Permissions.Catalog.PlaceManage;

    /// <summary>The map shows the rows of this page of the list, and no others.</summary>
    [HttpGet(Base)]
    [ShowsMap]
    public async Task<IActionResult> List()
    {
        var page = await places.ListAsync(Actor, Query(Text), await PageAsync(), Cancellation);
        var list = ListOf(page, TextFilter(PanelText.FilterName));
        return View("Places", list with
        {
            Frame = list.Frame with
            {
                Map = new() { Markers = [.. page.Rows.Select(place => new PanelMarker(PanelMarkerKind.Place, place.Point, NameOf(place)))] },
            },
        });
    }

    [HttpGet(Base + RecordRoutes.New)]
    [ShowsMap]
    public Task<IActionResult> New() => EmptyFormAsync();

    [HttpPost(Base + RecordRoutes.New)]
    [ShowsMap]
    public Task<IActionResult> Create() => CreateAsync(typed => places.AddAsync(Actor, FormOf(typed), Cancellation));

    [HttpGet(Base + RecordRoutes.One)]
    [ShowsMap]
    public Task<IActionResult> Show() => RecordAsync();

    [HttpPost(Base + RecordRoutes.One)]
    [ShowsMap]
    public Task<IActionResult> Save() =>
        SaveAsync((id, typed, version) => places.ChangeAsync(Actor, id, FormOf(typed), version, Cancellation));

    [HttpGet(Base + RecordRoutes.Delete)]
    public Task<IActionResult> Ask() => AskAsync();

    [HttpPost(Base + RecordRoutes.Delete)]
    public Task<IActionResult> Delete() => RemoveAsync((id, version) => places.RemoveAsync(Actor, id, version, Cancellation));

    protected override Task<PlaceView> FindAsync(Guid id) => places.GetAsync(Actor, id, Cancellation);

    protected override RecordValues ValuesOf(PlaceView record) => new(
        new Dictionary<string, string?>
        {
            ["nameArabic"] = record.NameArabic,
            ["nameEnglish"] = record.NameEnglish,
            [Latitude] = record.Point.Lat.ToString(CultureInfo.InvariantCulture),
            [Longitude] = record.Point.Lng.ToString(CultureInfo.InvariantCulture),
        },
        record.RowVersion,
        IsActive: null);

    protected override Task<IReadOnlyList<PanelField>> FieldsAsync(Func<string, string?> values, PlaceView? record) => Task.FromResult<IReadOnlyList<PanelField>>(
    [
        NameField("nameArabic", PanelText.NameArabic, PlaceForm.LongestName, isRequired: true, values),
        NameField("nameEnglish", PanelText.NameEnglish, PlaceForm.LongestName, isRequired: false, values) with { Hint = Say(PanelText.OptionalHint) },
        new(Latitude, PanelText.Latitude, PanelFieldKind.Latitude, values(Latitude)) { IsRequired = true, Hint = Say(PanelText.PickHint) },
        new(Longitude, PanelText.Longitude, PanelFieldKind.Longitude, values(Longitude)) { IsRequired = true },
    ]);

    protected override Task<PanelMap?> MapAsync(Func<string, string?> values, Guid? id, AppException? refusal, bool isForm)
    {
        var point = DegreesOf(values(Latitude)) is { } lat && GeoPoint.IsLatitude(lat) && DegreesOf(values(Longitude)) is { } lng && GeoPoint.IsLongitude(lng)
            ? new GeoPoint(lat, lng)
            : null;
        return Task.FromResult<PanelMap?>(new() { Place = point, Zoom = point is null ? null : Near, Pick = new(Latitude, Longitude) });
    }

    private string NameOf(PlaceView place) => new RecordNames(place.NameArabic, place.NameEnglish).In(Language);

    private static PlaceForm FormOf(TypedForm typed)
    {
        var (lat, lng) = (Read(Latitude, 90), Read(Longitude, 180));
        var form = new PlaceForm
        {
            NameArabic = typed.Text("nameArabic"),
            NameEnglish = typed.Text("nameEnglish"),
            Point = lat is null || lng is null ? null : new(lat.Value, lng.Value),
        };
        typed.ThrowIfUnread(validation => form.Check(validation));
        return form;

        // The form of a place knows one point, and the page has two fields for it.
        double? Read(string field, int most)
        {
            if (string.IsNullOrWhiteSpace(typed.Text(field)))
            {
                typed.Note(field, FieldError.Required);
                return null;
            }

            var degrees = typed.Read<double>(field, FieldError.Malformed, DegreesOf);
            if (degrees is { } number && Math.Abs(number) > most)
            {
                typed.Note(field, FieldError.OutOfRange(-most, most));
                return null;
            }

            return degrees;
        }
    }

    /// <summary>A number as a field for a number sends it, the same under every culture.</summary>
    private static double? DegreesOf(string? text) =>
        double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var degrees)
        && double.IsFinite(degrees)
            ? degrees
            : null;
}
