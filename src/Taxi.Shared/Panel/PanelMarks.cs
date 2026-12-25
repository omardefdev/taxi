using Microsoft.AspNetCore.Http;

namespace Taxi.Shared.Panel;

/// <summary>
/// The mark of a page with a map. It gets a wider content policy than the other pages: scripts of this
/// server, the map service, and the pictures inside the files of the map library. No other page may
/// carry it. The library itself carries it too, because a browser asks the file of a worker for the
/// policy of that worker.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ShowsMapAttribute : Attribute;

/// <summary>
/// The mark of an answer, and not of an address: a page shows its own form again, because the server refused
/// what was in it. Such an answer is no page of a failure, so a form with a map keeps the policy of its map
/// although its status is 400 or 409.
/// </summary>
public sealed class FormShownAgain
{
    private static readonly FormShownAgain Mark = new();

    private FormShownAgain()
    {
    }

    /// <summary>A page says it about the answer that it is going to write.</summary>
    public static void Say(HttpContext context) => context.Features.Set(Mark);

    /// <summary>The page of a failure takes the word back, because it is written in the place of that answer.</summary>
    public static void TakeBack(HttpContext context) => context.Features.Set<FormShownAgain>(null);

    public static bool IsSaid(HttpContext context) => context.Features.Get<FormShownAgain>() is not null;
}

/// <summary>
/// The mark of an address with a version in its name. A browser may keep what it got from there. No page
/// carries it, because a page belongs to one staff member and to one moment.
/// </summary>
public sealed record KeptByBrowser;
