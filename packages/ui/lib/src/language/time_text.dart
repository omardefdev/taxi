/// The rest of a time as `1:05`, or `1:00:05` from an hour on, with Western digits in both languages
/// (C-01 BR-4). A part of a second counts as a whole one, so `0:00` is really the end.
String timeText(Duration left) {
  final seconds = left.isNegative
      ? 0
      : (left.inMilliseconds / Duration.millisecondsPerSecond).ceil();
  String two(int number) => '$number'.padLeft(2, '0');
  final minutes = seconds ~/ 60 % 60;
  final hours = seconds ~/ 3600;
  return hours == 0
      ? '$minutes:${two(seconds % 60)}'
      : '$hours:${two(minutes)}:${two(seconds % 60)}';
}
