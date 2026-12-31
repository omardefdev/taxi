import 'package:flutter/foundation.dart';
import 'package:taxi_core/taxi_core.dart';

/// What a marker stands for (PLAN-12 section 3.4).
enum MarkerKind {
  start,
  end,
  vehicle,
  place,

  /// Where the phone is (PLAN-23 section 3.8). The map asks for no location: a screen gives it.
  own,
}

/// One marker. Two with the same [id] are the same marker in two moments.
@immutable
final class MapMarker {
  /// A marker of any other kind than a vehicle.
  const MapMarker({required this.id, required this.place, required this.kind})
    : direction = 0,
      assert(kind != MarkerKind.vehicle);

  /// A vehicle that looks into [direction], in degrees from the north to the east.
  const MapMarker.vehicle({
    required this.id,
    required this.place,
    required this.direction,
  }) : kind = MarkerKind.vehicle;

  final String id;
  final GeoPoint place;
  final MarkerKind kind;
  final double direction;

  @override
  bool operator ==(Object other) =>
      other is MapMarker &&
      other.id == id &&
      other.kind == kind &&
      other.direction == direction &&
      other.place.lat == place.lat &&
      other.place.lng == place.lng;

  @override
  int get hashCode => Object.hash(id, kind, direction, place.lat, place.lng);
}
