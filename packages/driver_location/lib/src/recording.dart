import 'dart:math';

import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver_location/src/location_point.dart';

enum SendingMode { outsideTrip, inTrip }

/// How often a point is recorded. The settings hold from the start of the sending to its end.
final class Paces {
  Paces(AppSettings settings)
    : inTrip = Duration(seconds: settings.of(Settings.inTripSeconds)),
      moving = Duration(seconds: settings.of(Settings.idleMovingSeconds)),
      standing = Duration(seconds: settings.of(Settings.idleStandingSeconds));

  final Duration inTrip;
  final Duration moving;
  final Duration standing;

  /// What the one request asks the phone for, because it cannot change with the mode (PLAN-09
  /// section 3.6): the pace of a trip, unless a setting asks for a quicker one outside of it.
  Duration get ofRequest => inTrip < moving ? inTrip : moving;
}

/// Decides which measurements of the one request become points (PLAN-09 section 3.6).
final class Recording {
  Recording(this._paces);

  /// A vehicle that is slower than this stands. It is the pace of a person who walks slowly, and
  /// more than what a standing phone reports by mistake.
  static const slowest = 1.0;

  /// Without a speed the place decides: a vehicle that is this far from its last point has moved,
  /// unless the phone knows its place less well than that.
  static const nearby = 50.0;

  final Paces _paces;
  LocationPoint? _last;

  /// When the last point was due. It can differ a little from the time of the point, and counting
  /// from it keeps the number of points right although no phone measures to the second.
  DateTime? _due;

  /// Whether this measurement becomes a point.
  bool takes(LocationPoint measured, SendingMode mode) {
    final pace = _paceOf(measured, mode);
    final due = _due?.add(pace);
    final isEarly =
        due != null && measured.measuredAt.isBefore(due.subtract(_leeway));
    // A time long before the last one means that somebody set the clock of the phone back.
    final isClockSetBack =
        _due != null && measured.measuredAt.isBefore(_due!.subtract(pace));
    if (isEarly && !isClockSetBack) {
      return false;
    }
    // After a silence it counts from here.
    final isInStep =
        due != null &&
        !isClockSetBack &&
        measured.measuredAt.difference(due) <= _paces.ofRequest;
    _due = isInStep ? due : measured.measuredAt;
    _last = measured;
    return true;
  }

  Duration get _leeway => _paces.ofRequest ~/ 2;

  Duration _paceOf(LocationPoint measured, SendingMode mode) => switch (mode) {
    SendingMode.inTrip => _paces.inTrip,
    SendingMode.outsideTrip =>
      _isMoving(measured) ? _paces.moving : _paces.standing,
  };

  bool _isMoving(LocationPoint measured) {
    if (measured.speedMetresPerSecond case final speed?) {
      return speed >= slowest;
    }
    final last = _last;
    return last != null &&
        _metresBetween(last, measured) >
            max(nearby, (measured.accuracyMetres ?? 0).toDouble());
  }

  /// Good enough for places that are near each other.
  static double _metresBetween(LocationPoint one, LocationPoint other) {
    const metresPerDegree = 111320;
    final north = (other.latitude - one.latitude) * metresPerDegree;
    final east =
        (other.longitude - one.longitude) *
        metresPerDegree *
        cos(one.latitude * pi / 180);
    return sqrt(north * north + east * east);
  }
}
