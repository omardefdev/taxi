import 'dart:async';

import 'package:clock/clock.dart';
import 'package:flutter/widgets.dart';

/// Builds its child again every second, with the whole seconds that have passed since [since]. It is the other
/// direction of `Countdown`.
class RunningTime extends StatefulWidget {
  const RunningTime({required this.since, required this.builder, super.key});

  /// By the clock of the phone. A moment of the server comes from `ServerTime.onPhone`.
  final DateTime since;
  final Widget Function(BuildContext context, Duration passed) builder;

  @override
  State<RunningTime> createState() => _RunningTimeState();
}

class _RunningTimeState extends State<RunningTime> {
  Timer? _next;

  @override
  void dispose() {
    _next?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final passed = clock.now().difference(widget.since);
    final shown = passed.isNegative ? Duration.zero : passed;
    _next?.cancel();
    // Exactly when the next second begins, so that the time neither stands nor jumps.
    _next = Timer(
      Duration(seconds: 1) -
          Duration(
            microseconds:
                passed.inMicroseconds % Duration.microsecondsPerSecond,
          ),
      () => setState(() {}),
    );
    return widget.builder(context, Duration(seconds: shown.inSeconds));
  }
}
