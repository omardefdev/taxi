using System.Buffers.Text;
using Taxi.Shared.Errors;

namespace Taxi.Shared.Api;

/// <summary>
/// The part of a list that an app asks for (docs/spec/02-conventions.md section 4): so many items, the newest first,
/// after the last one that it has. A list for it is ordered by its identifiers, which are UUID v7 and grow with the time.
/// So an item that is added between two questions moves nothing.
/// </summary>
/// <param name="Limit">The most items of the answer.</param>
/// <param name="After">The last item of the part before, or null for the first part.</param>
public sealed record CursorRequest(int Limit, Guid? After)
{
    public const int DefaultLimit = 20;

    public const int MostLimit = 100;

    /// <summary>
    /// Reads the two values of the address. Fails with <c>common.validation_failed</c>, which names <c>limit</c>,
    /// <c>cursor</c> or both.
    /// </summary>
    public static CursorRequest Read(int? limit, string? cursor)
    {
        var after = Decode(cursor);
        new Validation()
            .Require(limit is null or (>= 1 and <= MostLimit), "limit", FieldError.OutOfRange(1, MostLimit))
            .Require(string.IsNullOrEmpty(cursor) || after is not null, "cursor", FieldError.Malformed)
            .ThrowIfAny();
        return new(limit ?? DefaultLimit, after);
    }

    /// <summary>The part of a question that read one item more than its limit, to see whether there is another part.</summary>
    /// <param name="read">At most <see cref="Limit"/> items and one more.</param>
    /// <param name="idOf">The identifier by which the list is ordered.</param>
    public CursorPage<T> PageOf<T>(IReadOnlyList<T> read, Func<T, Guid> idOf) => read.Count > Limit
        ? new([.. read.Take(Limit)], Encode(idOf(read[Limit - 1])))
        : new(read, null);

    /// <summary>What an app sends to get the part after an item. It does not look into it.</summary>
    public static string Encode(Guid last) => Base64Url.EncodeToString(last.ToByteArray(bigEndian: true));

    private static Guid? Decode(string? cursor)
    {
        // 16 bytes are 22 signs. The last one has four bits that say nothing, so only the form of Encode counts.
        Span<byte> bytes = stackalloc byte[16];
        return cursor is { Length: 22 } && Base64Url.IsValid(cursor)
            && Base64Url.TryDecodeFromChars(cursor, bytes, out var count) && count == 16
            && new Guid(bytes, bigEndian: true) is var last && Encode(last) == cursor
                ? last
                : null;
    }
}

/// <summary>One part of a list.</summary>
/// <param name="Items">The items, the newest first.</param>
/// <param name="NextCursor">What brings the next part, or null at the end of the list.</param>
public sealed record CursorPage<T>(IReadOnlyList<T> Items, string? NextCursor);
