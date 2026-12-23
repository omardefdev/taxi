import 'dart:async';

import 'package:clock/clock.dart';
import 'package:flutter/widgets.dart';

/// Builds its child again every second, with the time that is left until [until]. After that it is
/// zero, and nothing runs any more.
class Countdown extends StatefulWidget {
  const Countdown({required this.until, required this.builder, super.key});

  final DateTime until;
  final Widget Function(BuildContext context, Duration left) builder;

  @override
  State<Countdown> createState() => _CountdownState();
}

class _CountdownState extends State<Countdown> {
  Timer? _next;

  Duration get _left {
    final left = widget.until.difference(clock.now());
    return left.isNegative ? Duration.zero : left;
  }

  @override
  void dispose() {
    _next?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final left = _left;
    _next?.cancel();
    if (left > Duration.zero) {
      // Exactly when the shown second is over, so that the time neither stands nor jumps.
      final rest = left.inMicroseconds % Duration.microsecondsPerSecond;
      _next = Timer(
        rest == 0 ? const Duration(seconds: 1) : Duration(microseconds: rest),
        () => setState(() {}),
      );
    }
    return widget.builder(context, left);
  }
}
