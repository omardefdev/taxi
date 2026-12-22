using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Api;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Api;

// The bodies are no records: a record would write a code or a token into every log line that names it.

internal sealed class RequestCodeBody
{
    /// <summary>In the form +963944123456, or as people write it: 0944123456.</summary>
    [Required]
    public string Phone { get; init; } = "";
}

internal sealed class VerifyCodeBody
{
    [Required]
    public string Phone { get; init; } = "";

    [Required]
    public string Code { get; init; } = "";

    /// <summary>What the app calls itself on this device. It creates the value once.</summary>
    [Required]
    public Guid DeviceId { get; init; }
}

internal sealed class RefreshTokensBody
{
    [Required]
    public string RefreshToken { get; init; } = "";

    /// <summary>The same as at the sign-in.</summary>
    [Required]
    public Guid DeviceId { get; init; }
}

/// <summary>The paths with which a session begins, goes on and ends (F-01 section 7).</summary>
internal static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapApi().MapGroup(ApiRoutes.Auth);

        auth.MapPost("/otp/request", async (
                RequestCodeBody body, IRequestContext request, CodeRequests codes, CancellationToken cancellationToken) =>
                TypedResults.Ok(await codes.SendAsync(
                    AccountKinds.Of(request.RequireApp().App), body.Phone, request.Language, cancellationToken)))
            .WithName("RequestCode")
            .WithSummary("Sends a verification code by SMS. The rider app speaks of riders, and the driver app of drivers.");

        auth.MapPost("/otp/verify", async (
                VerifyCodeBody body, IRequestContext request, SignIn signIn, CancellationToken cancellationToken) =>
                TypedResults.Ok(await signIn.VerifyAsync(
                    request.RequireApp(), body.Phone, body.Code, body.DeviceId, request.Language, cancellationToken)))
            .WithName("VerifyCode")
            .WithSummary("Opens a session on this device with the code of the SMS. A new number in the rider app gets an account.");

        auth.MapPost("/token/refresh", async (
                RefreshTokensBody body, IRequestContext request, Sessions sessions, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sessions.RefreshAsync(
                    request.RequireApp(), body.RefreshToken, body.DeviceId, cancellationToken)))
            .WithName("RefreshTokens")
            .WithSummary("Replaces both tokens. An old refresh token ends the session, except a repetition within 60 seconds.");

        auth.MapPost("/sign-out", async (IRequestContext request, Sessions sessions, CancellationToken cancellationToken) =>
            {
                await sessions.SignOutAsync(request.RequireCaller(), cancellationToken);
                return TypedResults.NoContent();
            })
            .RequireSession()
            .OpenWhileRegistering()
            .WithName("SignOut")
            .WithSummary("Ends this session. The other devices stay signed in.");
    }
}
