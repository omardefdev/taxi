namespace Taxi.Persistence;

/// <summary>The schema of a module in the database: the name of the module in lower case.</summary>
public static class ModuleSchema
{
    /// <summary>The schema of a module, for example <c>admin</c> for <c>Admin</c>.</summary>
    public static string Of(string module) => module.ToLowerInvariant();
}
