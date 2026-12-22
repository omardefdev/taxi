namespace Taxi.Shared.Requests;

/// <summary>The language of the texts that a person reads. It never changes a number or a date.</summary>
public enum Language
{
    /// <summary><c>ar</c>, also when a request names no language that the system has.</summary>
    Arabic,

    /// <summary><c>en</c>.</summary>
    English,
}
