using Microsoft.AspNetCore.Builder;
using Taxi.Shared.Requests;

namespace Taxi.Shared.Api;

/// <summary>
/// Who may call an endpoint. Every path under <c>/api/v1</c> needs a session, except the groups
/// <c>/public</c>, <c>/webhooks</c> and <c>/auth</c>. The groups <c>/rider</c> and <c>/driver</c>
/// belong to their kind of account by their name. Another path is open to both kinds until one of
/// these marks says otherwise.
/// </summary>
public static class CallerRules
{
    /// <summary>Only a rider may call it. For a driver the path does not exist.</summary>
    public static TBuilder ForRiders<TBuilder>(this TBuilder endpoints)
        where TBuilder : IEndpointConventionBuilder => endpoints.WithMetadata(new RequiredSession(AccountKind.Rider));

    /// <summary>Only a driver may call it. For a rider the path does not exist.</summary>
    public static TBuilder ForDrivers<TBuilder>(this TBuilder endpoints)
        where TBuilder : IEndpointConventionBuilder => endpoints.WithMetadata(new RequiredSession(AccountKind.Driver));

    /// <summary>Asks for a session on a path of a group that needs none, for both kinds of account.</summary>
    public static TBuilder RequireSession<TBuilder>(this TBuilder endpoints)
        where TBuilder : IEndpointConventionBuilder => endpoints.WithMetadata(new RequiredSession(Kind: null));

    /// <summary>
    /// Lets a rider pass who has not finished the registration. Every other path answers
    /// <c>identity.consent_required</c> until then.
    /// </summary>
    public static TBuilder OpenWhileRegistering<TBuilder>(this TBuilder endpoints)
        where TBuilder : IEndpointConventionBuilder => endpoints.WithMetadata(new OpenWhileRegistering());
}

/// <summary>The mark of an endpoint that needs a session, of one kind of account or of any.</summary>
public sealed record RequiredSession(AccountKind? Kind);

/// <summary>The mark of an endpoint that a rider may call before the registration is done.</summary>
public sealed record OpenWhileRegistering;
