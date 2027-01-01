import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/open_trip.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// Where the driver of the trip is, «موقع السائق» (PLAN-25 section 3.4): the newest place of a reading or of an
/// event. Null without a driver whom the rider may follow, and before the first place.
///
/// It lives in the memory alone. The main map holds it, so that nothing is lost while another screen is open.
final driverPlaceProvider =
    NotifierProvider.autoDispose<DriverPlaceKeeper, DriverPlace?>(
      DriverPlaceKeeper.new,
    );

/// It has no words of its own for a log, because it says where a person is.
final class DriverPlace {
  const DriverPlace(this.place, {required this.at, this.direction});

  final GeoPoint place;

  /// The moment that counts for the place, by the clock of the server.
  final DateTime at;

  /// Where the vehicle looks, in degrees from the north to the east. Null before anything says it.
  final double? direction;
}

final class DriverPlaceKeeper extends Notifier<DriverPlace?> {
  /// A shorter move says nothing about where a vehicle looks: a phone that lies still moves so far.
  static const _leastMove = 10.0;

  /// Whose place it is: the trip, and when its driver took it. Another driver begins anew.
  (String, DateTime?)? _whose;

  /// Where the vehicle was when its direction was known last.
  GeoPoint? _turnedAt;

  @override
  DriverPlace? build() {
    final events = ref.watch(coreProvider).events.listen(_onEvent);
    ref
      ..onDispose(() => events.cancel().ignore())
      ..listen(openTripProvider, (_, _) => _follow());
    _whose = null;
    return _next(null);
  }

  void _follow() => state = _next(state);

  void _onEvent(RealtimeEvent event) {
    if (event.data case DriverLocationUpdated(
      :final place,
      :final directionDegrees,
      :final at,
    )) {
      final known = _next(state);
      state = event.tripId == _whose?.$1
          ? _newer(known, place, at, directionDegrees)
          : known;
    }
  }

  /// What counts after the last reading of the trip, when [known] counted before it.
  DriverPlace? _next(DriverPlace? known) {
    final trip = ref.read(openTripProvider).trip;
    final whose = trip != null && trip.isFollowed
        ? (trip.id, trip.moments.acceptedAt)
        : null;
    var before = known;
    if (whose != _whose) {
      _whose = whose;
      _turnedAt = null;
      before = null;
    }
    return switch (trip?.driverPlace) {
      DriverPlaceAnswer(:final place, :final at) when whose != null => _newer(
        before,
        place,
        at,
        null,
      ),
      _ => before,
    };
  }

  /// An older place never replaces a newer one. The same one may come twice, and only its event says a direction.
  DriverPlace _newer(
    DriverPlace? before,
    GeoPoint place,
    DateTime at,
    double? direction,
  ) {
    if (before != null &&
        (at.isBefore(before.at) ||
            at.isAtSameMomentAs(before.at) && direction == null)) {
      return before;
    }
    final turnedAt = _turnedAt ??= before?.place ?? place;
    final looks =
        direction ??
        (metresBetween(turnedAt, place) > _leastMove
            ? directionBetween(turnedAt, place)
            : null);
    if (looks != null) {
      _turnedAt = place;
    }
    return DriverPlace(place, at: at, direction: looks ?? before?.direction);
  }
}

/// Whether the signal of the driver is lost, «انقطاع إشارة السائق» (PLAN-25 section 3.9): the newest place is
/// older than the setting, in the time of the server. Without any place there is no signal to lose.
final isSignalLostProvider = NotifierProvider.autoDispose<LostSignal, bool>(
  LostSignal.new,
);

final class LostSignal extends Notifier<bool> {
  @override
  bool build() {
    final place = ref.watch(driverPlaceProvider);
    final patience = Duration(
      seconds: ref.watch(settingsProvider).of(Settings.signalLostSeconds),
    );
    final now = ref.watch(serverTimeProvider).now;
    // A phone that slept may have missed the moment.
    ref.watch(isInFrontProvider);
    if (place == null) {
      return false;
    }
    final rest = place.at.add(patience).difference(now);
    if (rest.isNegative) {
      return true;
    }
    // A place that is exactly as old as the setting is not older than it.
    final timer = Timer(
      rest + const Duration(milliseconds: 1),
      () => state = true,
    );
    ref.onDispose(timer.cancel);
    return false;
  }
}
