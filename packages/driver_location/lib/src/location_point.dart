import 'package:taxi_core/taxi_core.dart';

/// What the phone measured at one moment. Nobody changes it or judges it on the phone (PLAN-09
/// section 3.1).
final class LocationPoint {
  const LocationPoint({
    required this.measuredAt,
    required this.latitude,
    required this.longitude,
    this.accuracyMetres,
    this.speedMetresPerSecond,
    this.directionDegrees,
    this.isMock = false,
  });

  /// In UTC. No two points of one driver have the same.
  final DateTime measuredAt;
  final double latitude;
  final double longitude;

  /// Rounded up, so that a point never claims more than the phone knows.
  final int? accuracyMetres;
  final double? speedMetresPerSecond;
  final double? directionDegrees;

  /// Whether the phone calls it a mock location. The server decides what that means.
  final bool isMock;

  /// The point of what a phone reports. A value without a sense is unknown, and without a place on
  /// the earth there is no point.
  static LocationPoint? measured({
    required DateTime at,
    required double latitude,
    required double longitude,
    double? accuracy,
    double? speed,
    double? direction,
    bool isMock = false,
  }) {
    if (!_isWithin(latitude, -90, 90) || !_isWithin(longitude, -180, 180)) {
      return null;
    }
    return LocationPoint(
      measuredAt: at.toUtc(),
      latitude: latitude,
      longitude: longitude,
      accuracyMetres: _isWithin(accuracy, 0, _longest)
          ? accuracy!.ceil()
          : null,
      speedMetresPerSecond: _isWithin(speed, 0, _longest) ? speed : null,
      directionDegrees: _isWithin(direction, 0, 360) ? direction : null,
      isMock: isMock,
    );
  }

  LocationPointBody toBody() => LocationPointBody(
    measuredAt: measuredAt,
    place: GeoPoint(lat: latitude, lng: longitude),
    accuracyMetres: accuracyMetres,
    speedMetresPerSecond: speedMetresPerSecond,
    directionDegrees: directionDegrees,
    isMock: isMock,
  );

  /// The way around the earth in metres. The server takes no larger accuracy than a whole number of
  /// 32 bits, and a phone that reports more than this reports nonsense.
  static const _longest = 40075017;

  /// False for a value that is missing or no number.
  static bool _isWithin(double? value, num from, num to) =>
      value != null && value >= from && value <= to;
}
