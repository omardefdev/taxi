namespace Taxi.Shared.Primitives;

/// <summary>
/// A record that people edit, or whose changes have an order. The database context of the module
/// starts the version at 1 and raises it by one with every update. An update of a record that
/// changed in the meantime fails with <c>common.version_conflict</c>.
/// </summary>
public interface IRowVersioned
{
    /// <summary>0 before the first save. The entity only declares it, with a private setter.</summary>
    long RowVersion { get; }
}
