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
/// The mark of an address with a version in its name. A browser may keep what it got from there. No page
/// carries it, because a page belongs to one staff member and to one moment.
/// </summary>
public sealed record KeptByBrowser;
