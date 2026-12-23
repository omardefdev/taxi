using Taxi.Shared.Requests;

namespace Taxi.Shared.Identity;

/// <summary>Finds the account of a rider or a driver for whoever knows only the phone number.</summary>
public interface IAccountSearch
{
    /// <summary>Returns null when nobody has the number, and fails with <c>common.validation_failed</c> when it is none.</summary>
    Task<Guid?> FindAsync(AccountKind kind, string? phone, CancellationToken cancellationToken);
}
