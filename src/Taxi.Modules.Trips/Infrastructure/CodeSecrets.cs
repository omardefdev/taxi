using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Taxi.Modules.Trips.Application;

namespace Taxi.Modules.Trips.Infrastructure;

/// <summary>The random numbers that the platform has for secrets.</summary>
internal sealed class RandomDigits : ICodeDigits
{
    public string Draw(int length) => RandomNumberGenerator.GetString("0123456789", length);
}

/// <summary>
/// Encrypts with the key ring of the server, which stands encrypted in <c>identity.panel_keys</c>. The trip is a part of the
/// purpose, so what somebody copies into the row of another trip does not open there.
/// </summary>
internal sealed class CodeSeal(IDataProtectionProvider protection) : ICodeSeal
{
    public string Seal(Guid tripId, string digits) => For(tripId).Protect(digits);

    public string? Open(Guid tripId, string sealedDigits)
    {
        try
        {
            return For(tripId).Unprotect(sealedDigits);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private IDataProtector For(Guid tripId) => protection.CreateProtector("taxi trip code 1", tripId.ToString("N"));
}

/// <summary>
/// The codes that this server opened, so that it opens each of them once. An acceptance compares its draw with all of
/// them, and to open a thousand takes longer than everything else of it. They stand in the memory of the server alone, and
/// one leaves it as soon as its digits have left the table.
/// </summary>
internal sealed class OpenedCodes
{
    private readonly ConcurrentDictionary<Guid, string> _codes = new();

    public bool TryGet(Guid codeId, out string digits) => _codes.TryGetValue(codeId, out digits!);

    public void Keep(Guid codeId, string digits) => _codes[codeId] = digits;

    /// <summary>Forgets every code that is not among these. One that came meanwhile can go too, and is opened again then.</summary>
    public void KeepOnly(IReadOnlySet<Guid> codeIds)
    {
        foreach (var gone in _codes.Keys.Where(id => !codeIds.Contains(id)))
        {
            _codes.TryRemove(gone, out _);
        }
    }
}
