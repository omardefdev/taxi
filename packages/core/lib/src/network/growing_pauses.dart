import 'dart:math';

/// The pauses between the attempts of what an app repeats by itself: the realtime channel, and the
/// batches of the locations (D-145).
final class GrowingPauses {
  /// Each one is shortened by up to a half, so that the phones do not all come back in the same
  /// second after the server was away.
  static const steps = [
    Duration(seconds: 1),
    Duration(seconds: 2),
    Duration(seconds: 4),
    Duration(seconds: 8),
    Duration(seconds: 16),
    Duration(seconds: 30),
  ];

  final _random = Random();
  int _failures = 0;

  /// The pause after one more failure.
  Duration next() =>
      steps[min(_failures++, steps.length - 1)] *
      (1 - _random.nextDouble() / 2);

  /// It worked, so the next failure is the first one again.
  void reset() => _failures = 0;
}
