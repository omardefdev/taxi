using System.Net;
using Taxi.Shared.Staff;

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

    /// <summary>
    /// What tells this request from another one, on a path with <c>RequireIdempotencyKey</c>. On another one it
    /// is a mistake in the code. <see cref="IKeptAnswers"/> takes it.
    /// </summary>
    RepeatableRequest RequireRepeatable();

    /// <summary>
    /// The staff member who sends the request, or null outside the panel and on its pages without a
    /// session.
    /// </summary>
    StaffCaller? Staff { get; }

    /// <summary>The staff member, on a page that needs a session. On another one it is a mistake in the code.</summary>
    StaffCaller RequireStaff();

    /// <summary>
    /// Who acts for the administration: the staff member of the request, or the system when there is
    /// no request. A request without a staff member has no actor, and asking for it is a mistake in the code.
    /// </summary>
    Actor Actor { get; }

    /// <summary>
    /// Where the request comes from, or null when there is no request. An address of IPv4 has the
    /// form of IPv4. Behind a reverse proxy it is right only when the server trusts the proxy.
    /// </summary>
    IPAddress? NetworkAddress { get; }
}
