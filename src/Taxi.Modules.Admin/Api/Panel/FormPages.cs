using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// The base of the pages with a form that the server can refuse: the words, the version that the form names, and the
/// same page again with what is wrong. <see cref="RecordPages{TRecord}"/> adds what a record of a list has.
/// </summary>
internal abstract class FormPages(IRequestContext request) : PanelPages
{
    protected Actor Actor => request.Actor;

    protected Language Language => request.Language;

    protected CancellationToken Cancellation => HttpContext.RequestAborted;

    /// <summary>One value of the address, or null.</summary>
    protected string? Query(string name) => Request.Query[name] is [{ Length: > 0 } value] ? value : null;

    protected string Say(PanelText text) => PanelTexts.Read(text, Language);

    protected string Say(PanelText text, params object[] values) =>
        string.Format(CultureInfo.InvariantCulture, Say(text), values);

    /// <summary>A form without a version, or with a wrong one, is as old as a form can be.</summary>
    protected long TypedVersion => TypedForm.NumberOf(Field(PanelForm.Version) ?? "") ?? 0;

    /// <summary>A refusal that a person can answer on the same page. Every other one has a page of its own.</summary>
    protected static bool ComesBack(AppException refusal) =>
        refusal.Error.Status is StatusCodes.Status400BadRequest or StatusCodes.Status409Conflict or StatusCodes.Status422UnprocessableEntity;

    /// <summary>The fields with what is wrong with each of them.</summary>
    protected static IReadOnlyList<PanelField> Marked(IReadOnlyList<PanelField> fields, AppException? refusal) => refusal?.Fields is not { } wrong
        ? fields
        : [.. fields.Select(field => wrong.GetValueOrDefault(field.Name) is [var error, ..] ? field with { Error = error.Message } : field)];

    /// <summary>
    /// Conventions section 8 asks more of a stale save than the words of its code: they say what the page
    /// shows now. A wrong field has its own mark, and the words above it say that there is one.
    /// </summary>
    protected PanelRefusal WordsOf(AppException refusal) => refusal.Error == CommonErrors.VersionConflict
        ? new(refusal.Error.Title.In(Language), Say(PanelText.NewerValues))
        : new(
            refusal.Error.Title.In(Language),
            refusal.Error.Detail.In(Language),
            refusal.InTheWay,
            Reason: refusal.Reason?.In(Language));

    protected ViewResult Answer(string view, PanelForm page, AppException? refusal)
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
