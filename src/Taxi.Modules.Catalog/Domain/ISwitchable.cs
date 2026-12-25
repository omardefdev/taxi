namespace Taxi.Modules.Catalog.Domain;

/// <summary>A record with the flag <c>active</c>.</summary>
internal interface ISwitchable
{
    bool IsActive { get; set; }

    /// <summary>The flag as the audit log writes it.</summary>
    static (string Field, string? Value) ValueOf(ISwitchable record) => ("active", record.IsActive ? "true" : "false");
}
