using Taxi.Shared.Requests;

namespace Taxi.Shared.Identity;

/// <summary>
/// What the other party of a trip may see of a person: the first name, and never the whole name or a number (RL-4, RL-8).
/// Write none of them into a log, an event or the text of an error.
/// </summary>
public interface IFirstNames
{
    /// <summary>
    /// The first names of accounts of one kind. An account that nobody knows, and a rider who has not said a name, is not
    /// in the answer.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> FindAsync(
        AccountKind kind, IReadOnlyCollection<Guid> accounts, CancellationToken cancellationToken);
}
