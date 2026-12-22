namespace Taxi.Shared.Requests;

/// <summary>What a request says about itself. A module receives it by injection, once per request.</summary>
public interface IRequestContext
{
    /// <summary>The language of the texts in the answer, and of nothing else.</summary>
    Language Language { get; }

    /// <summary>The app, or null when the request does not name one. On the paths of the apps it is never null.</summary>
    AppClient? App { get; }

    /// <summary>
    /// Who sends the request, or null on a path that needs no session. A token that such a path
    /// receives is not looked at.
    /// </summary>
    Caller? Caller { get; }

    /// <summary>The app. Fails with <c>common.validation_failed</c>, which names each missing or wrong header.</summary>
    AppClient RequireApp();

    /// <summary>The caller, on a path that needs a session. On another one it is a mistake in the code.</summary>
    Caller RequireCaller();
}
