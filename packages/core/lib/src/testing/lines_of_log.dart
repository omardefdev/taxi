import 'dart:async';

import 'package:flutter/foundation.dart';

/// Collects every line that goes to the log of the phone, until [stop].
final class LinesOfLog {
  LinesOfLog() : _before = debugPrint {
    debugPrint = (message, {wrapWidth}) => lines.add(message ?? '');
  }

  final DebugPrintCallback _before;
  final List<String> lines = [];

  void stop() => debugPrint = _before;

  /// Runs [body] and also collects what it writes with `print`, as a package may do.
  Future<void> during(Future<void> Function() body) => runZoned(
    body,
    zoneSpecification: ZoneSpecification(
      print: (_, _, _, line) => lines.add(line),
    ),
  );
}
