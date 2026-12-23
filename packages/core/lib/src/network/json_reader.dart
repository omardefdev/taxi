/// JSON that has another form than the description says. It names the place and never the value,
/// because the value may be a token.
final class JsonMismatch implements Exception {
  const JsonMismatch(this.place);

  /// For example `SignedIn.tokens.accessToken`.
  final String place;

  @override
  String toString() => 'JsonMismatch at $place';
}

/// Reads the value at [place], or throws a [JsonMismatch].
typedef JsonReader<T> = T Function(Object? json, String place);

/// The properties of an object. An unknown property is ignored (conventions, section 1).
final class JsonObject {
  factory JsonObject(Object? json, String place) => switch (json) {
    final Map<String, Object?> properties => JsonObject._(properties, place),
    _ => throw JsonMismatch(place),
  };

  const JsonObject._(this._properties, this._place);

  final Map<String, Object?> _properties;
  final String _place;

  /// A property that is always there.
  T required<T extends Object>(String name, JsonReader<T> read) =>
      read(_properties[name], '$_place.$name');

  /// A property that is always there, and may be null.
  T? nullable<T extends Object>(String name, JsonReader<T> read) =>
      _properties.containsKey(name)
      ? optional(name, read)
      : throw JsonMismatch('$_place.$name');

  /// A property that may be missing.
  T? optional<T extends Object>(String name, JsonReader<T> read) =>
      switch (_properties[name]) {
        null => null,
        final value => read(value, '$_place.$name'),
      };
}

/// The answer has no body.
void readNothing(Object? json) {}

/// Whatever is there, for a reader who learns its form from somewhere else.
Object readAnything(Object? json, [String place = 'anything']) =>
    json ?? (throw JsonMismatch(place));

String readText(Object? json, [String place = 'text']) =>
    json is String ? json : throw JsonMismatch(place);

bool readFlag(Object? json, [String place = 'flag']) =>
    json is bool ? json : throw JsonMismatch(place);

int readInteger(Object? json, [String place = 'integer']) =>
    json is int ? json : throw JsonMismatch(place);

double readNumber(Object? json, [String place = 'number']) =>
    json is num ? json.toDouble() : throw JsonMismatch(place);

/// A time in UTC (conventions, section 4).
DateTime readTime(Object? json, [String place = 'time']) =>
    (json is String ? DateTime.tryParse(json)?.toUtc() : null) ??
    (throw JsonMismatch(place));

List<T> Function(Object? json, [String place]) readList<T>(
  JsonReader<T> read,
) =>
    (json, [place = 'list']) => json is List<Object?>
    ? [for (final (index, item) in json.indexed) read(item, '$place[$index]')]
    : throw JsonMismatch(place);

Map<String, T> Function(Object? json, [String place]) readMap<T>(
  JsonReader<T> read,
) =>
    (json, [place = 'map']) => json is Map<String, Object?>
    ? {
        for (final MapEntry(:key, :value) in json.entries)
          key: read(value, '$place.$key'),
      }
    : throw JsonMismatch(place);
