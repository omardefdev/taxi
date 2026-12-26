namespace Taxi.Shared.Catalog;

/// <summary>
/// The fare of a distance and a duration by one version of a fare rule (F-04). A trip keeps the version of its
/// estimate and asks with it again at its end, so a version that has ended still answers (C-08 BR-7).
/// </summary>
public interface IFares
{
    /// <summary>The fare with its parts, or null for a version that is unknown, a draft or withdrawn.</summary>
    /// <param name="fareRuleId">The version.</param>
    /// <param name="distanceMetres">Zero or more.</param>
    /// <param name="durationSeconds">Zero or more.</param>
    /// <param name="cancellationToken">Ends the question.</param>
    Task<Fare?> FindAsync(Guid fareRuleId, int distanceMetres, int durationSeconds, CancellationToken cancellationToken);
}
