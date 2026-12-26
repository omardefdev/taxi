using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Taxi.Modules.Admin.Application;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// The base of the pages of one kind of record: a list, an empty form, one record, the flag, the question
/// before a deletion (PLAN-14 section 3.10), and the page before a step that changes the state of a record
/// (PLAN-15 section 3.12). A controller names its addresses, its permissions, its fields and its service, and
/// this class does what is the same for all.
/// </summary>
/// <typeparam name="TRecord">The record as the service gives it to staff.</typeparam>
internal abstract class RecordPages<TRecord>(IRequestContext request, ISettings settings, RecordWords words) : PanelPages
{
    /// <summary>The filter for a part of a name.</summary>
    protected const string Text = "text";

    private const int LongestFilter = 100;

    protected Actor Actor => request.Actor;

    protected Language Language => request.Language;

    protected CancellationToken Cancellation => HttpContext.RequestAborted;

    /// <summary>The address of the list.</summary>
    protected abstract string Address { get; }

    /// <summary>The permission for every change.</summary>
    protected abstract string Permission { get; }

    /// <summary>What an empty form offers.</summary>
    protected virtual IReadOnlyDictionary<string, string?> Offer { get; } = new Dictionary<string, string?>();

    protected bool MayChange => Actor.May(Permission);

    // Not an argument of an action: the framework writes those into its log. The route takes only an identifier.
    protected Guid Id => Guid.Parse((string)RouteData.Values["id"]!);

    private string OwnAddress => $"{Address}/{Id}";

    /// <summary>One record, or <c>common.not_found</c>.</summary>
    protected abstract Task<TRecord> FindAsync(Guid id);

    /// <summary>The values of the fields of a record, its version, and its flag when it has one.</summary>
    protected abstract RecordValues ValuesOf(TRecord record);

    /// <summary>The fields of the form, in their order.</summary>
    /// <param name="values">Gives the value of a field by its name.</param>
    /// <param name="record">The record as it is stored, or null for a new one.</param>
    protected abstract Task<IReadOnlyList<PanelField>> FieldsAsync(Func<string, string?> values, TRecord? record);

    /// <summary>Whether the record can still be changed. One with a state may be closed for everybody.</summary>
    protected virtual bool IsOpen(TRecord record) => true;

    /// <summary>What a page shows of a record as a text. Without another answer it is the form.</summary>
    protected virtual Task<IReadOnlyList<PanelField>> ShownAsync(TRecord record) => FieldsAsync(ValuesOf(record).Read, record);

    /// <summary>Where the page of a record leads to beside the list and the deletion, for this reader.</summary>
    protected virtual IReadOnlyList<PanelLink> LinksOf(TRecord record) => [];

    /// <summary>The table under a record, or null.</summary>
    protected virtual Task<PanelTable?> TableAsync(TRecord record) => Task.FromResult<PanelTable?>(null);

    /// <summary>What the list says after a change, or null for a word that it does not know.</summary>
    protected virtual PanelText? NoticeOf(string done) => done switch
    {
        Added => PanelText.Added,
        Changed => PanelText.Changed,
        Removed => PanelText.Removed,
        _ => null,
    };

    /// <summary>The map above the fields, or null.</summary>
    /// <param name="values">Gives the value of a field by its name.</param>
    /// <param name="id">The record, or null for a new one.</param>
    /// <param name="refusal">What the server refused, or null.</param>
    /// <param name="isForm">Whether the reader may change something on this page.</param>
    protected virtual Task<PanelMap?> MapAsync(Func<string, string?> values, Guid? id, AppException? refusal, bool isForm) =>
        Task.FromResult<PanelMap?>(null);

    // The list

    /// <summary>The page of the list that the address asks for. A number that is none means the first page.</summary>
    protected async Task<PageRequest> PageAsync() => new(
        Query(PanelList.Page) is { } page ? TypedForm.NumberOf(page) ?? 1 : 1, await settings.GetAsync(PanelSettings.PageSize, Cancellation));

    /// <summary>One value of the filter, or null.</summary>
    protected string? Query(string name) => Request.Query[name] is [{ Length: > 0 } value] ? value : null;

    protected bool? ActiveQuery() => Query(PanelForm.Active) switch
    {
        "yes" => true,
        "no" => false,
        _ => null,
    };

    /// <summary>The field of the filter for a text.</summary>
    protected PanelField TextFilter(PanelText label) => new(Text, label, PanelFieldKind.Text, Query(Text)) { Longest = LongestFilter };

    /// <summary>The field of the filter for the flag.</summary>
    protected PanelField ActiveFilter() => ChoiceFilter(
        PanelForm.Active, PanelText.State, [new("yes", Say(PanelText.Active)), new("no", Say(PanelText.Inactive))]);

    /// <summary>A field of the filter with a list. Without a choice it filters nothing.</summary>
    protected PanelField ChoiceFilter(string name, PanelText label, IEnumerable<PanelOption> options)
    {
        PanelOption[] all = [new("", Say(PanelText.FilterAll)), .. options];
        // A value that the list does not offer is no filter of this page.
        return new(name, label, PanelFieldKind.Choice, all.Any(option => option.Value == Query(name)) ? Query(name) : null) { Options = all };
    }

    protected RecordList<TRow> ListOf<TRow>(ListPage<TRow> page, params PanelField[] filter)
    {
        var notice = Query(PanelList.Done) is { } done ? NoticeOf(done) : null;
        return new(page.Rows, PanelList.Of(page, Address, filter, MayChange, words.New, notice));
    }

    // The fields of a form

    protected static PanelField NameField(string name, PanelText label, int longest, bool isRequired, Func<string, string?> values) =>
        new(name, label, PanelFieldKind.Text, values(name)) { IsRequired = isRequired, Longest = longest };

    /// <param name="name">The field.</param>
    /// <param name="label">Its words.</param>
    /// <param name="limits">A text that takes both limits.</param>
    /// <param name="from">The smallest number.</param>
    /// <param name="to">The largest number.</param>
    /// <param name="values">Gives the value of a field by its name.</param>
    protected PanelField NumberField(string name, PanelText label, PanelText limits, int from, int to, Func<string, string?> values) =>
        new(name, label, PanelFieldKind.Number, values(name)) { IsRequired = true, Hint = Say(limits, from, to) };

    /// <summary>A field with a list. Its first line chooses nothing, and the server refuses it.</summary>
    protected PanelField ChoiceField(string name, PanelText label, IReadOnlyList<PanelOption> options, Func<string, string?> values) =>
        new(name, label, PanelFieldKind.Choice, values(name))
        {
            IsRequired = true,
            Options = [new("", Say(PanelText.Choose)), .. options],
            Hint = options.Count == 0 ? Say(PanelText.ChoiceEmpty) : null,
        };

    /// <summary>The records that a form or a filter offers, with their places.</summary>
    protected IReadOnlyList<PanelOption> OptionsOf(IEnumerable<RecordChoice> records, PanelText words) =>
    [
        .. records.Select(record => new PanelOption(record.Id.ToString(), record.IsActive
            ? NameWithPlaces(record, words)
            : Say(PanelText.ChoiceInactive, NameWithPlaces(record, words)))),
    ];

    /// <summary>The name keeps its direction, although an option of a list takes no element inside.</summary>
    private string NameWithPlaces(RecordChoice record, PanelText words) => Say(words, $"\u2068{record.Names.In(Language)}\u2069", record.Places);

    protected static PanelField ActiveField(Func<string, string?> values) =>
        new(PanelForm.Active, PanelText.Active, PanelFieldKind.Flag, values(PanelForm.Active));

    // One record

    /// <summary>The empty form with its offers.</summary>
    protected Task<IActionResult> EmptyFormAsync() => EmptyFormAsync(Offer);

    /// <summary>The empty form with other offers.</summary>
    /// <param name="offer">The values by the name of their field.</param>
    /// <param name="query">What the address of the page has behind the usual one, so that the language switch comes back to it.</param>
    protected Task<IActionResult> EmptyFormAsync(IReadOnlyDictionary<string, string?> offer, string query = "") =>
        FormAsync(default, name => offer.GetValueOrDefault(name), rowVersion: null, refusal: null, query);

    /// <summary>The form of a record, or its values as a text for who may not change it.</summary>
    protected async Task<IActionResult> RecordAsync() => await StoredAsync(await FindAsync(Id), refusal: null);

    /// <summary>Creates a record. A refusal brings the form back, with everything that was typed.</summary>
    protected async Task<IActionResult> CreateAsync(Func<TypedForm, Task> add)
    {
        try
        {
            await add(new(Field));
        }
        catch (AppException refusal) when (ComesBack(refusal))
        {
            return await FormAsync(default, Field, rowVersion: null, refusal);
        }

        return Finish(Added);
    }

    /// <summary>
    /// Saves a record, in the version that the form names. After a refusal the page shows what was typed. It
    /// shows what is stored when somebody else changed the record, and when nobody can change it any more.
    /// </summary>
    protected async Task<IActionResult> SaveAsync(Func<Guid, TypedForm, long, Task> save)
    {
        var typed = new TypedForm(Field);
        try
        {
            await save(Id, typed, TypedVersion);
        }
        catch (AppException refusal) when (ComesBack(refusal))
        {
            var record = await FindAsync(Id);
            return refusal.Error == CommonErrors.VersionConflict || !IsOpen(record)
                ? await StoredAsync(record, refusal)
                : await FormAsync(record, Field, TypedVersion, refusal);
        }

        return Finish(Changed);
    }

    /// <summary>Changes the flag alone. A refusal shows the record as it is stored.</summary>
    protected async Task<IActionResult> SwitchAsync(Func<Guid, bool, long, Task> change)
    {
        try
        {
            await change(Id, Field(PanelForm.Active) == PanelField.On, TypedVersion);
        }
        catch (AppException refusal) when (ComesBack(refusal))
        {
            return await StoredAsync(await FindAsync(Id), refusal);
        }

        return Finish(Changed);
    }

    /// <summary>
    /// Asks before a deletion. No page without a map runs a script, so it is a page of its own. For a record that
    /// nobody can change any more it is the page of the record.
    /// </summary>
    protected async Task<IActionResult> AskAsync() =>
        await FindAsync(Id) is var record && IsOpen(record) ? await AskAsync(record, refusal: null) : SeeOther(OwnAddress);

    /// <summary>Deletes a record that nothing uses. A refusal shows the question again, and what uses it.</summary>
    protected async Task<IActionResult> RemoveAsync(Func<Guid, long, Task> remove)
    {
        try
        {
            await remove(Id, TypedVersion);
        }
        catch (AppException refusal) when (ComesBack(refusal))
        {
            var record = await FindAsync(Id);
            return IsOpen(record) ? await AskAsync(record, refusal) : await StoredAsync(record, refusal);
        }

        return Finish(Removed);
    }

    // A step to another state

    /// <summary>
    /// Asks before a step that changes the state of a record, with what the step needs to know. A record whose
    /// state does not allow it shows its own page.
    /// </summary>
    protected async Task<IActionResult> AskStepAsync(RecordStep<TRecord> step) =>
        await FindAsync(Id) is var record && step.IsPossible(record) ? await StepAsync(step, record, step.Offer(record), refusal: null) : SeeOther(OwnAddress);

    /// <summary>Takes the step. A refusal shows the question again, or the record when its state does not allow the step any more.</summary>
    protected async Task<IActionResult> TakeStepAsync(RecordStep<TRecord> step, Func<Guid, long, Task> take)
    {
        try
        {
            await take(Id, TypedVersion);
        }
        catch (AppException refusal) when (ComesBack(refusal))
        {
            var record = await FindAsync(Id);
            return step.IsPossible(record) ? await StepAsync(step, record, Field, refusal) : await StoredAsync(record, refusal);
        }

        return Finish(step.Name);
    }

    protected string Say(PanelText text) => PanelTexts.Read(text, Language);

    protected string Say(PanelText text, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, Say(text), values);

    private const string Added = "added";
    private const string Changed = "changed";
    private const string Removed = "removed";

    /// <summary>A form without a version, or with a wrong one, is as old as a form can be.</summary>
    private long TypedVersion => TypedForm.NumberOf(Field(PanelForm.Version) ?? "") ?? 0;

    private IActionResult Finish(string done) => SeeOther($"{Address}?{PanelList.Done}={done}");

    /// <summary>A refusal that a person can answer on the same page. Every other one has a page of its own.</summary>
    private static bool ComesBack(AppException refusal) =>
        refusal.Error.Status is StatusCodes.Status400BadRequest or StatusCodes.Status409Conflict or StatusCodes.Status422UnprocessableEntity;

    /// <summary>The record as it is stored now, with what was refused: its form, or its values as a text.</summary>
    private async Task<IActionResult> StoredAsync(TRecord record, AppException? refusal)
    {
        var values = ValuesOf(record);
        return MayChange && IsOpen(record)
            ? await FormAsync(record, values.Read, values.RowVersion, refusal)
            : Answer(
                "Record",
                PageOf(words.One, OwnAddress, await ShownAsync(record), refusal) with
                {
                    Map = await MapAsync(values.Read, Id, refusal: null, isForm: false),
                    Links = LinksOf(record),
                    Table = await TableAsync(record),
                },
                refusal);
    }

    private async Task<IActionResult> FormAsync(
        TRecord? record, Func<string, string?> values, long? rowVersion, AppException? refusal, string query = "")
    {
        Guid? id = record is null ? null : Id;
        var page = PageOf(
            record is null ? words.New : words.One,
            record is null ? Address + RecordRoutes.New + query : OwnAddress,
            await FieldsAsync(values, record),
            refusal);
        return Answer(
            "RecordForm",
            page with
            {
                RowVersion = rowVersion,
                DeleteAddress = record is null ? null : OwnAddress + "/delete",
                Map = await MapAsync(values, id, refusal, isForm: true),
                Links = record is null ? [] : LinksOf(record),
                Table = record is null ? null : await TableAsync(record),
            },
            refusal);
    }

    private async Task<IActionResult> StepAsync(RecordStep<TRecord> step, TRecord record, Func<string, string?> values, AppException? refusal)
    {
        var page = PageOf(step.Title, $"{OwnAddress}/{step.Address}", step.Fields(values), refusal);
        var asked = page.Fields.Select(field => field.Name).ToHashSet(StringComparer.Ordinal);
        return Answer(
            "RecordStep",
            page with
            {
                RowVersion = ValuesOf(record).RowVersion,
                // What the step asks for has a field below, and stands there alone.
                Shown = Marked([.. (await ShownAsync(record)).Where(field => !asked.Contains(field.Name))], refusal),
                Question = step.Question,
                Button = step.Button,
                Table = await TableAsync(record),
                Links = [new(OwnAddress, words.One)],
            },
            refusal);
    }

    private async Task<IActionResult> AskAsync(TRecord stored, AppException? refusal)
    {
        var record = ValuesOf(stored);
        var page = PageOf(words.Delete, OwnAddress + "/delete", await ShownAsync(stored), refusal);
        var isInUse = refusal is not null && refusal.Error != CommonErrors.VersionConflict;
        return Answer(
            "RecordDelete",
            page with
            {
                RowVersion = record.RowVersion,
                // Without a number the vehicles are not what stands in the way.
                Refusal = page.Refusal is { } refused
                    ? refused with { IsUsedElsewhere = isInUse && refusal!.InTheWay is null && refusal.Reason is null }
                    : null,
                SwitchOff = isInUse && record.IsActive == true ? new(OwnAddress + "/active", IsActive: true, record.RowVersion) : null,
            },
            refusal);
    }

    private PanelForm PageOf(PanelText title, string address, IReadOnlyList<PanelField> fields, AppException? refusal) => new()
    {
        Title = title,
        Address = address,
        ListAddress = Address,
        ListTitle = words.List,
        Fields = Marked(fields, refusal),
        Refusal = refusal is null ? null : WordsOf(refusal),
    };

    /// <summary>The fields with what is wrong with each of them.</summary>
    private static IReadOnlyList<PanelField> Marked(IReadOnlyList<PanelField> fields, AppException? refusal) => refusal?.Fields is not { } wrong
        ? fields
        : [.. fields.Select(field => wrong.GetValueOrDefault(field.Name) is [var error, ..] ? field with { Error = error.Message } : field)];

    /// <summary>
    /// Conventions section 8 asks more of a stale save than the words of its code: they say what the page
    /// shows now. A wrong field has its own mark, and the words above it say that there is one.
    /// </summary>
    private PanelRefusal WordsOf(AppException refusal) => refusal.Error == CommonErrors.VersionConflict
        ? new(refusal.Error.Title.In(Language), Say(PanelText.NewerValues))
        : new(
            refusal.Error.Title.In(Language),
            refusal.Error.Detail.In(Language),
            refusal.InTheWay,
            Reason: refusal.Reason?.In(Language));

    private ViewResult Answer(string view, PanelForm page, AppException? refusal)
    {
        if (refusal is not null)
        {
            FormShownAgain.Say(HttpContext);
            // Whatever is wrong with a form is 400. Only a state that somebody else can change is 409.
            Response.StatusCode = refusal.Error.Status == StatusCodes.Status409Conflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
        }

        return View(view, page);
    }
}

/// <summary>The titles of the pages of one kind of record.</summary>
/// <param name="List">All of them.</param>
/// <param name="One">One of them.</param>
/// <param name="New">The empty form, and the link to it.</param>
/// <param name="Delete">The question before a deletion.</param>
internal sealed record RecordWords(PanelText List, PanelText One, PanelText New, PanelText Delete);

/// <summary>A step that changes the state of a record, on a page of its own (PLAN-15 section 3.12).</summary>
/// <param name="Address">The end of its address, as in <c>/admin/fare-rules/{id}/publish</c>.</param>
/// <param name="Name">What the list hears after it, for <see cref="RecordPages{TRecord}.NoticeOf"/>.</param>
/// <param name="Title">The title of the page.</param>
/// <param name="Question">What the person agrees to.</param>
/// <param name="Button">The words of the button.</param>
/// <param name="IsPossible">Whether the state of a record allows it now.</param>
/// <param name="Offer">What stands in the fields at first, by the name of a field.</param>
/// <param name="Fields">What the step needs to know.</param>
internal sealed record RecordStep<TRecord>(
    string Address,
    string Name,
    PanelText Title,
    PanelText Question,
    PanelText Button,
    Func<TRecord, bool> IsPossible,
    Func<TRecord, Func<string, string?>> Offer,
    Func<Func<string, string?>, IReadOnlyList<PanelField>> Fields);

/// <summary>A record as its form shows it.</summary>
/// <param name="Values">The values by the name of their field.</param>
/// <param name="RowVersion">Its version.</param>
/// <param name="IsActive">Its flag, or null for a kind without one.</param>
internal sealed record RecordValues(IReadOnlyDictionary<string, string?> Values, long RowVersion, bool? IsActive)
{
    public string? Read(string field) => Values.GetValueOrDefault(field);
}
