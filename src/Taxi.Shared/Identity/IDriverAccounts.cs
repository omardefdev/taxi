using Taxi.Shared.Requests;

namespace Taxi.Shared.Identity;

/// <summary>The accounts of the drivers. Only staff create one (D-073), so no path of an app leads here.</summary>
public interface IDriverAccounts
{
    /// <summary>
    /// Creates an active driver, who can sign in at once, and returns the identifier. Fails with
    /// <c>common.validation_failed</c> or <c>identity.driver_exists</c>.
    /// </summary>
    Task<Guid> CreateAsync(string? phone, string? name, Language language, CancellationToken cancellationToken);
}
