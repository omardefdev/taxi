import 'dart:math';

import 'package:taxi_core/src/client/taxi_client.dart' show GeoPoint;

/// The planned line of a trip, for a trial that drives along it. It reads the text that the server
/// gives, an encoded polyline with six decimals.
final class DrivenLine {
  DrivenLine(String text) : corners = _read(text) {
    for (final corner in corners.skip(1)) {
      _metres.add(
        _metres.last + metresBetween(corners[_metres.length - 1], corner),
      );
    }
  }

  final List<GeoPoint> corners;

  /// The way from the beginning to each corner.
  final _metres = <double>[0];

  double get metres => _metres.last;

  /// The place after this part of the way, from 0 to 1.
  GeoPoint placeAfter(double part) {
    final goal = part.clamp(0, 1) * metres;
    final next = max(1, _metres.indexWhere((metres) => metres >= goal));
    final (from, to) = (corners[next - 1], corners[next]);
    final step = _metres[next] - _metres[next - 1];
    final rest = step == 0 ? 0.0 : (goal - _metres[next - 1]) / step;
    return GeoPoint(
      lat: _rounded(from.lat + (to.lat - from.lat) * rest),
      lng: _rounded(from.lng + (to.lng - from.lng) * rest),
    );
  }

  /// The straight line between two places, on the ball on which the server measures too.
  static double metresBetween(GeoPoint from, GeoPoint to) {
    double half(double degrees) => pow(sin(degrees * pi / 360), 2).toDouble();
    final angle =
        half(to.lat - from.lat) +
        cos(from.lat * pi / 180) *
            cos(to.lat * pi / 180) *
            half(to.lng - from.lng);
    return 2 * 6371008.8 * asin(sqrt(angle));
  }

  static double _rounded(double degrees) => (degrees * 1e6).round() / 1e6;

  static List<GeoPoint> _read(String text) {
    final numbers = <int>[];
    var (number, shift) = (0, 0);
    for (final letter in text.codeUnits) {
      final bits = letter - 63;
      number |= (bits & 31) << shift;
      shift += 5;
      if (bits < 32) {
        numbers.add(number.isOdd ? ~(number >> 1) : number >> 1);
        (number, shift) = (0, 0);
      }
    }
    var (lat, lng) = (0, 0);
    return [
      for (var i = 0; i + 1 < numbers.length; i += 2)
        GeoPoint(
          lat: (lat += numbers[i]) / 1e6,
          lng: (lng += numbers[i + 1]) / 1e6,
        ),
    ];
  }
}
