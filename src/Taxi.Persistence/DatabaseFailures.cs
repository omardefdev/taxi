using Npgsql;

namespace Taxi.Persistence;

/// <summary>Tells a database that is away from a mistake in the code.</summary>
public static class DatabaseFailures
{
    /// <summary>True when the same request may work in a moment.</summary>
    public static bool IsTemporary(Exception failure)
    {
        for (var current = failure; current is not null; current = current.InnerException)
        {
            if (current is NpgsqlException { IsTransient: true })
            {
                return true;
            }
        }

        return false;
    }
}
