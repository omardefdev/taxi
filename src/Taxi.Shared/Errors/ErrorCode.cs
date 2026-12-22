namespace Taxi.Shared.Errors;

/// <summary>
/// One row of the table in docs/spec/02-conventions.md section 5. A module declares its codes as
/// public static read-only fields and throws <see cref="AppException"/>. The host writes the answer.
/// </summary>
/// <param name="code"><c>&lt;module&gt;.&lt;reason&gt;</c> in snake_case. It never changes.</param>
/// <param name="status">The HTTP status of the table.</param>
/// <param name="title">What kind of error it is.</param>
/// <param name="detail">What the person can do. It holds no data of the request.</param>
public sealed class ErrorCode(string code, int status, LocalizedText title, LocalizedText detail)
{
    public string Code { get; } = code;

    public int Status { get; } = status;

    public LocalizedText Title { get; } = title;

    public LocalizedText Detail { get; } = detail;

    /// <inheritdoc />
    public override string ToString() => Code;
}
