using System.Globalization;
using Microsoft.AspNetCore.Http;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>A page with a list of records: its rows, and what every list has around them.</summary>
/// <param name="Rows">What the page shows.</param>
/// <param name="Frame">The filter, the count and the links, for the views <c>_ListTop</c> and <c>_ListEnd</c>.</param>
internal sealed record RecordList<TRow>(IReadOnlyList<TRow> Rows, PanelList Frame);

/// <summary>What stands around the rows of a list.</summary>
internal sealed record PanelList
{
    /// <summary>The parameter of the address with the number of the page.</summary>
    public const string Page = "page";

    /// <summary>The parameter with what was done just now.</summary>
    public const string Done = "done";

    public required string Address { get; init; }

    /// <summary>The fields of the filter, with what is in them now.</summary>
    public required IReadOnlyList<PanelField> Filter { get; init; }

    public required int Matching { get; init; }

    public required int Number { get; init; }

    public required int Pages { get; init; }

    /// <summary>False when not one record exists.</summary>
    public required bool HasRecords { get; init; }

    /// <summary>Whether the reader may add and change records.</summary>
    public required bool MayChange { get; init; }

    /// <summary>The words of the link to the empty form.</summary>
    public required PanelText New { get; init; }

    /// <summary>What was done just now, or null.</summary>
    public PanelText? Notice { get; init; }

    /// <summary>The map above the list, or null.</summary>
    public PanelMap? Map { get; init; }

    public bool IsFiltered => Filter.Any(one => !string.IsNullOrEmpty(one.Value));

    public string NewAddress => Address + RecordRoutes.New;

    /// <summary>This page of the list with its filter.</summary>
    public string Own => PageAt(Number);

    public string First => PageAt(1);

    public string Previous => PageAt(Number - 1);

    public string Next => PageAt(Number + 1);

    public string Last => PageAt(Pages);

    /// <summary>The page of one record.</summary>
    public string AddressOf(Guid id) => $"{Address}/{id}";

    /// <summary>What the row of a record has as its <c>id</c>.</summary>
    public static string IdOf(Guid id) => $"record-{id}";

    /// <summary>The flag of a record in its row, with the button for who may change it.</summary>
    public PanelState StateOf(Guid id, bool isActive, long rowVersion) =>
        new(isActive, MayChange ? new($"{Address}/{id}/active", isActive, rowVersion, IdOf(id)) : null);

    /// <summary>The address of a page of the same list, with the same filter.</summary>
    private string PageAt(int number) => Address + QueryString.Create(
        Filter.Where(field => !string.IsNullOrEmpty(field.Value))
            .Select(field => KeyValuePair.Create(field.Name, field.Value))
            .Append(KeyValuePair.Create<string, string?>(Page, number.ToString(CultureInfo.InvariantCulture))));

    public static PanelList Of<TRow>(
        ListPage<TRow> page, string address, IReadOnlyList<PanelField> filter, bool mayChange, PanelText add, PanelText? notice) => new()
        {
            Address = address,
            Filter = filter,
            Matching = page.Matching,
            Number = page.Number,
            Pages = page.Pages,
            HasRecords = page.HasRecords,
            MayChange = mayChange,
            New = add,
            Notice = notice,
        };
}

/// <summary>The ends of the addresses of a record, the same for every kind (PLAN-14 section 3.10).</summary>
internal static class RecordRoutes
{
    /// <summary>The empty form, and the creation.</summary>
    public const string New = "/new";

    /// <summary>One record, and its save.</summary>
    public const string One = "/{id:guid}";

    /// <summary>The flag <c>active</c> alone.</summary>
    public const string Active = One + "/active";

    /// <summary>The question before a deletion, and the deletion.</summary>
    public const string Delete = One + "/delete";

    /// <summary>The page before a publication, and the publication.</summary>
    public const string Publish = One + "/publish";

    /// <summary>The page before a withdrawal, and the withdrawal.</summary>
    public const string Withdraw = One + "/withdraw";
}
