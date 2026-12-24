namespace Taxi.Shared.Errors;

/// <summary>
/// Collects what is wrong with a request, so that the answer names every field at once. A field
/// is named as in JSON, for example <c>pickup.lat</c>, or as its header.
/// </summary>
public sealed class Validation
{
    private readonly SortedDictionary<string, List<FieldError>> _errors = new(StringComparer.Ordinal);

    /// <summary>What was noted so far, by the name of the field.</summary>
    public IEnumerable<(string Field, FieldError Error)> Errors =>
        _errors.SelectMany(pair => pair.Value, (pair, error) => (pair.Key, error));

    /// <summary>Notes an error of a field and goes on.</summary>
    public Validation Add(string field, FieldError error)
    {
        if (!_errors.TryGetValue(field, out var errors))
        {
            _errors[field] = errors = [];
        }

        errors.Add(error);
        return this;
    }

    /// <summary>Notes the error when the condition does not hold.</summary>
    public Validation Require(bool condition, string field, FieldError error) => condition ? this : Add(field, error);

    /// <summary>Throws <c>common.validation_failed</c> when an error was noted.</summary>
    public void ThrowIfAny()
    {
        if (_errors.Count > 0)
        {
            throw new AppException(
                CommonErrors.ValidationFailed,
                _errors.ToDictionary(pair => pair.Key, IReadOnlyList<FieldError> (pair) => pair.Value, StringComparer.Ordinal));
        }
    }

    /// <summary>The failure of one field.</summary>
    public static AppException Failure(string field, FieldError error) => new(
        CommonErrors.ValidationFailed,
        new Dictionary<string, IReadOnlyList<FieldError>>(StringComparer.Ordinal) { [field] = [error] });
}
