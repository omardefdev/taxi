/// The version of an app: three numbers, for example `1.2.0` (conventions, section 11).
final class AppVersion implements Comparable<AppVersion> {
  const AppVersion(this.major, this.minor, this.patch);

  /// Null when the text is no version.
  static AppVersion? tryParse(String text) {
    final match = _form.firstMatch(text);
    if (match == null) {
      return null;
    }
    int number(int group) => int.parse(match.group(group)!);
    return AppVersion(number(1), number(2), number(3));
  }

  static final _form = RegExp(
    r'^(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})$',
  );

  final int major;
  final int minor;
  final int patch;

  bool operator <(AppVersion other) => compareTo(other) < 0;

  @override
  int compareTo(AppVersion other) => major != other.major
      ? major.compareTo(other.major)
      : minor != other.minor
      ? minor.compareTo(other.minor)
      : patch.compareTo(other.patch);

  @override
  bool operator ==(Object other) =>
      other is AppVersion && compareTo(other) == 0;

  @override
  int get hashCode => Object.hash(major, minor, patch);

  @override
  String toString() => '$major.$minor.$patch';
}
