import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/driver_place.dart';
import 'package:taxi_rider/state/open_trip.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The way of the driver to the next point of the trip, and how long it takes (PLAN-25 section 3.8): to the pickup
/// point after the acceptance, and to the destination in the ride. Null while nobody knows it.
///
/// The place of the trip watches it, and nothing else does: so the app asks only while that place is in sight.
final driverWayProvider =
    NotifierProvider.autoDispose<DriverWayKeeper, DriverWay?>(
      DriverWayKeeper.new,
    );

final class DriverWay {
  const DriverWay({required this.line, required this.seconds});

  /// Empty when the app cannot read it.
  final List<GeoPoint> line;
  final int seconds;
}

/// The last question for a way. The main map holds it, so a rider who leaves the place of the trip and comes back
/// sees what the app knows, and asks no sooner than one who stays.
final wayMemoryProvider = Provider.autoDispose<WayMemory>((ref) {
  final memory = WayMemory();
  ref.onDispose(memory._pause.stop);
  return memory;
});

final class WayMemory {
  final _pause = _Pause();
  _Question? _last;
}

/// From where and for what the app asked, with the answer as soon as there is one.
final class _Question {
  _Question(this.goal, this.from);

  final _Goal goal;
  final GeoPoint from;
  DriverWay? answer;
}

/// Which trip, in which state. The next point follows from it.
typedef _Goal = ({String id, DateTime? acceptedAt, TripState state});

/// The time in which no other question goes out.
final class _Pause {
  Timer? _timer;

  bool get isOver => !(_timer?.isActive ?? false);

  void Function()? onEnd;

  void start(Duration length) {
    stop();
    _timer = Timer(length, () => onEnd?.call());
  }

  void stop() => _timer?.cancel();
}

final class DriverWayKeeper extends Notifier<DriverWay?> {
  /// F-07/BR-5.
  static const _pauseLength = Duration(seconds: 15);

  /// A vehicle that moved less has the same way and the same time.
  static const _leastMove = 50.0;

  late WayMemory _memory;
  _Goal? _goal;
  bool _isInSight = true;

  /// Whether the app is hidden, or was hidden since it read the trip last. It asks nothing then: after its return it
  /// reads first, and asks for the place of now.
  bool _isBehind = false;

  @override
  DriverWay? build() {
    _memory = ref.watch(wayMemoryProvider);
    _goal = ref.watch(openTripProvider.select(_goalOf));
    _isInSight = true;
    _memory._pause.onEnd = _askWhenNeeded;
    ref
      ..onDispose(() => _memory._pause.onEnd = null)
      ..onCancel(() => _isInSight = false)
      ..onResume(() {
        _isInSight = true;
        // Nothing may be read in the moment itself.
        scheduleMicrotask(_askWhenNeeded);
      })
      ..listen(driverPlaceProvider, (_, _) => _askWhenNeeded())
      ..listen(isSignalLostProvider, (_, _) => _askWhenNeeded())
      ..listen(isInFrontProvider, (_, _) => _isBehind = true)
      ..listen(openTripProvider, (_, followed) {
        if (_isBehind &&
            followed.failure == null &&
            ref.read(isInFrontProvider)) {
          _isBehind = false;
          // The place of the driver follows the same reading.
          scheduleMicrotask(_askWhenNeeded);
        }
      });
    _askWhenNeeded();
    final last = _memory._last;
    return last?.goal == _goal ? last?.answer : null;
  }

  static _Goal? _goalOf(FollowedTrip followed) => switch (followed.trip) {
    TripAnswer(
      :final id,
      :final moments,
      state: final state && (TripState.accepted || TripState.inProgress),
    ) =>
      (id: id, acceptedAt: moments.acceptedAt, state: state),
    _ => null,
  };

  void _askWhenNeeded() {
    if (!ref.mounted) {
      return;
    }
    // The state may have changed while the place of the trip was not in sight. Then this is built again soon.
    final goal = _goalOf(ref.read(openTripProvider)) == _goal ? _goal : null;
    final place = ref.read(driverPlaceProvider)?.place;
    if (goal == null ||
        place == null ||
        !_isInSight ||
        _isBehind ||
        !_memory._pause.isOver ||
        ref.read(isSignalLostProvider)) {
      return;
    }
    final last = _memory._last;
    if (last != null &&
        last.goal == goal &&
        metresBetween(last.from, place) <= _leastMove) {
      return;
    }
    _memory._pause.start(_pauseLength);
    _ask(_memory._last = _Question(goal, place)).ignore();
  }

  /// Only the answer to the newest question counts. A failure is no news: the sheet has no time then, and every
  /// button works without one.
  Future<void> _ask(_Question question) async {
    final memory = _memory;
    final trip = ref.read(openTripProvider).trip!;
    final to = question.goal.state == TripState.accepted
        ? trip.pickup
        : trip.dropoff;
    try {
      final RouteFound(:line, :durationSeconds) = await ref
          .read(coreProvider)
          .client
          .findRoute(
            fromLat: question.from.lat,
            fromLng: question.from.lng,
            toLat: to.lat,
            toLng: to.lng,
          );
      question.answer = DriverWay(
        line: readRouteLine(line) ?? const [],
        seconds: durationSeconds,
      );
    } on ApiFailure {
      // The core has written it into the log.
    }
    if (ref.mounted &&
        identical(memory._last, question) &&
        question.goal == _goal) {
      state = question.answer;
    }
  }
}
