using System.Net;
using Microsoft.Extensions.Primitives;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Host.Requests;

/// <summary>Reads the language and the app of a request from its headers. One object per request.</summary>
internal sealed class RequestContext : IRequestContext
{
    private Validation _wrongHeaders = new Validation()
        .Add(AppHeaders.App, FieldError.Required)
        .Add(AppHeaders.Version, FieldError.Required)
        .Add(AppHeaders.Platform, FieldError.Required);

    private bool _isRequest;

    /// <summary>Of the headers. For the panel, a later step replaces it.</summary>
    public Language Language { get; set; } = Language.Arabic;

    /// <inheritdoc />
    public AppClient? App { get; private set; }

    /// <inheritdoc />
    public Caller? Caller { get; set; }

    /// <inheritdoc />
    public Caller RequireCaller() => Caller
        ?? throw new InvalidOperationException("This path needs no session, so it has no caller. Mark it with ForRiders, ForDrivers or RequireSession.");

    /// <summary>Set on a path that needs a key, before anything of the endpoint runs.</summary>
    public RepeatableRequest? Repeatable { get; set; }

    /// <inheritdoc />
    public RepeatableRequest RequireRepeatable() => Repeatable
        ?? throw new InvalidOperationException("This path does not ask for a key. Mark it with RequireIdempotencyKey.");

    /// <inheritdoc />
    public StaffCaller? Staff { get; set; }

    /// <inheritdoc />
    public StaffCaller RequireStaff() => Staff
        ?? throw new InvalidOperationException("This page needs no session, so it has no staff member.");

    /// <inheritdoc />
    public Actor Actor => _isRequest ? Actor.Of(RequireStaff()) : Actor.System;

    /// <inheritdoc />
    public IPAddress? NetworkAddress { get; private set; }

    /// <inheritdoc />
    public AppClient RequireApp()
    {
        if (App is null)
        {
            _wrongHeaders.ThrowIfAny();
        }

        return App!;
    }

    /// <summary>Reads the headers. The caller comes later, because it needs the endpoint.</summary>
    public void Read(HttpRequest request)
    {
        _isRequest = true;
        NetworkAddress = request.HttpContext.Connection.RemoteIpAddress is { IsIPv4MappedToIPv6: true } mapped
            ? mapped.MapToIPv4()
            : request.HttpContext.Connection.RemoteIpAddress;
        Language = ReadLanguage(request);

        var validation = new Validation();
        var app = ReadName<AppKind>(request.Headers[AppHeaders.App], AppHeaders.App, AppHeaders.NameOf, validation);
        var platform = ReadName<AppPlatform>(
            request.Headers[AppHeaders.Platform], AppHeaders.Platform, AppHeaders.NameOf, validation);
        var version = ReadVersion(request.Headers[AppHeaders.Version], validation);
        _wrongHeaders = validation;
        App = app is { } knownApp && platform is { } knownPlatform && version is not null
            ? new(knownApp, version, knownPlatform)
            : null;
    }

    /// <summary>The first of the preferred languages that the system has, and Arabic when there is none.</summary>
    private static Language ReadLanguage(HttpRequest request)
    {
        foreach (var wanted in request.GetTypedHeaders().AcceptLanguage
            .Where(language => language.Quality is not 0)
            .OrderByDescending(language => language.Quality ?? 1))
        {
            var primary = wanted.Value.AsSpan();
            var end = primary.IndexOf('-');
            primary = end < 0 ? primary : primary[..end];
            if (primary.Equals(Languages.Arabic, StringComparison.OrdinalIgnoreCase))
            {
                return Language.Arabic;
            }

            if (primary.Equals(Languages.English, StringComparison.OrdinalIgnoreCase))
            {
                return Language.English;
            }
        }

        return Language.Arabic;
    }

    private static T? ReadName<T>(StringValues header, string name, Func<T, string> nameOf, Validation validation)
        where T : struct, Enum
    {
        if (StringValues.IsNullOrEmpty(header))
        {
            validation.Add(name, FieldError.Required);
            return null;
        }

        foreach (var value in Enum.GetValues<T>())
        {
            if (string.Equals(nameOf(value), header.ToString(), StringComparison.Ordinal))
            {
                return value;
            }
        }

        validation.Add(name, FieldError.UnknownValue);
        return null;
    }

    private static AppVersion? ReadVersion(StringValues header, Validation validation)
    {
        if (AppVersion.TryParse(header.ToString(), out var version))
        {
            return version;
        }

        validation.Add(
            AppHeaders.Version, StringValues.IsNullOrEmpty(header) ? FieldError.Required : FieldError.Malformed);
        return null;
    }
}
