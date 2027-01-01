import 'package:clock/clock.dart';
import 'package:flutter/foundation.dart';

/// The time of the server («وقت الخادم», PLAN-24 section 3.1), as the answers of the server tell it. A
/// moment that the server named is compared with this time, and never with the clock of the phone alone:
/// that one can be wrong by an hour.
@immutable
final class ServerTime {
  const ServerTime(this.ahead);

  /// Before the first answer the phone is believed.
  static const unknown = ServerTime(Duration.zero);

  /// How far the clock of the server is ahead of the clock of the phone. Right to a few seconds.
  final Duration ahead;

  DateTime get now => clock.now().add(ahead);

  /// What the clock of the phone shows at a [moment] of the server.
  DateTime onPhone(DateTime moment) => moment.subtract(ahead);

  @override
  bool operator ==(Object other) => other is ServerTime && other.ahead == ahead;

  @override
  int get hashCode => ahead.hashCode;
}

/// Measures the [ServerTime] by the header `Date` of the answers.
final class ServerTimeMeter {
  /// The header has whole seconds, and the server writes a new one once a second.
  static const coarseness = Duration(seconds: 2);

  final _current = ValueNotifier(ServerTime.unknown);
  bool _isMeasured = false;
  bool _isClosed = false;

  ValueListenable<ServerTime> get current => _current;

  /// Learns from the newest answer. One that agrees with the time that is known changes nothing, so a
  /// counter on a screen does not jump to and fro by the seconds that an answer travels.
  void learnFrom(AnswerTime answer) {
    final date = readHttpDate(answer.date);
    if (date == null || _isClosed) {
      return;
    }
    final ahead = _current.value.ahead;
    final isKnown =
        _isMeasured &&
        answer.askedAt.add(ahead).isBefore(date.add(coarseness)) &&
        !answer.arrivedAt.add(ahead).isBefore(date);
    if (!isKnown) {
      _isMeasured = true;
      _current.value = ServerTime(date.difference(answer.arrivedAt));
    }
  }

  void close() {
    _isClosed = true;
    _current.dispose();
  }
}

/// When the phone asked and had the answer, by its own clock, and when the server answered, by its header.
final class AnswerTime {
  const AnswerTime(this.date, {required this.askedAt, required this.arrivedAt});

  final String? date;
  final DateTime askedAt;
  final DateTime arrivedAt;
}

const _months = [
  ...['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun'],
  ...['Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'],
];
const _days = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
final _form = RegExp(
  r'^([A-Z][a-z]{2}), (\d{2}) ([A-Z][a-z]{2}) (\d{4}) (\d{2}):(\d{2}):(\d{2}) GMT$',
);

/// Reads the header `Date`, for example `Fri, 01 Jan 2027 09:05:00 GMT`. Null for every other form: HTTP
/// knows two older ones, which no server writes.
DateTime? readHttpDate(String? text) {
  final found = _form.firstMatch(text ?? '');
  if (found == null) {
    return null;
  }
  final [day, month, year, hour, minute, second] = [
    int.parse(found[2]!),
    _months.indexOf(found[3]!) + 1,
    for (final part in [4, 5, 6, 7]) int.parse(found[part]!),
  ];
  final date = DateTime.utc(year, month, day, hour, minute, second);
  // Dart turns a 31 February into a day of March, and a month that does not exist into another year.
  return writeHttpDate(date) == text ? date : null;
}

/// Writes a moment as the header `Date` has it.
String writeHttpDate(DateTime moment) {
  final date = moment.toUtc();
  String two(int number) => '$number'.padLeft(2, '0');
  return '${_days[date.weekday - 1]}, ${two(date.day)} ${_months[date.month - 1]} '
      '${'${date.year}'.padLeft(4, '0')} '
      '${two(date.hour)}:${two(date.minute)}:${two(date.second)} GMT';
}
