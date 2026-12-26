using System.Globalization;
using Microsoft.AspNetCore.Http;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>What every page knows as <c>Panel</c>: its language, its texts, and who is signed in. One per request.</summary>
internal sealed class PanelView(IRequestContext request, IHttpContextAccessor http)
{
    /// <summary>A page sets its title in its first lines. It is the heading as well.</summary>
    public string Title { get; set; } = "";

    public Language Language => request.Language;

    public string LanguageCode => Languages.CodeOf(Language);

    public string Direction => Language == Language.Arabic ? "rtl" : "ltr";

    /// <summary>What the language switch offers.</summary>
    public string OtherLanguageCode => Languages.CodeOf(Language == Language.Arabic ? Language.English : Language.Arabic);

    /// <summary>In its own language, so that somebody who cannot read the page finds it.</summary>
    public string OtherLanguageName => Language == Language.Arabic ? "English" : "العربية";

    public StaffCaller? Staff => request.Staff;

    /// <summary>Where the language switch comes back to. The address of a page, because an action cannot be opened.</summary>
    public string ReturnTo
    {
        get
        {
            var address = http.HttpContext!.Request;
            return field ?? address.Path.ToUriComponent() + address.QueryString.ToUriComponent();
        }
        set;
    }

    public string this[PanelText text] => PanelTexts.Read(text, Language);

    /// <summary>An area with as many decimals as the smallest zone needs, at most three.</summary>
    public static string SquareKilometres(double squareMetres) => (squareMetres / 1_000_000).ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>
    /// An amount as a page shows it and a form takes it: a whole one without decimals, another one with two. It
    /// has no sign between thousands, which a form would refuse.
    /// </summary>
    public static string Write(decimal amount) =>
        amount.ToString(amount == decimal.Truncate(amount) ? "0" : "0.00", CultureInfo.InvariantCulture);

    /// <summary>An amount with its code.</summary>
    public static string Write(Money amount) => $"{Write(amount.Amount)} {amount.Currency}";

    /// <summary>A text of another module in the language of the page.</summary>
    public string this[LocalizedText text] => text.In(Language);

    /// <summary>A text with values in it. A number has Western digits in both languages.</summary>
    public string Say(PanelText text, params object[] values) => string.Format(CultureInfo.InvariantCulture, this[text], values);
}

/// <summary>What the page of a failure shows. The trace is missing when there is nothing to look up.</summary>
internal sealed record PanelFailure(LocalizedText Title, LocalizedText Detail, string? TraceId);
