import 'dart:math';

import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// A chosen place, «المكان المختار»: a point with what the app knows of it (PLAN-23 section 3.13). It lives in
/// the memory alone. It has no words of its own for a log, because it says where a person is or lives.
sealed class ChosenPlace {
  const ChosenPlace(this.point);

  final GeoPoint point;

  String titleIn(Texts texts);

  /// The second line, or null.
  String? detailIn(Texts texts) => null;
}

/// A place of the map: a result of the search, or the point under a pin.
final class PlaceOnMap extends ChosenPlace {
  const PlaceOnMap(
    super.point, {
    this.name,
    this.detail,
    this.isUnderPin = false,
  });

  PlaceOnMap.found(PlaceFound found)
    : name = found.name,
      detail = found.description,
      isUnderPin = false,
      super(found.place);

  /// Null is a point without a name.
  final String? name;
  final String? detail;

  /// Whether the app asked for the name of the point, and asks again when the language changes.
  final bool isUnderPin;

  @override
  String titleIn(Texts texts) => name ?? texts.pointOnMap;

  @override
  String? detailIn(Texts texts) => name == null ? null : detail;
}

/// A saved address of the rider.
final class PlaceOfAddress extends ChosenPlace {
  PlaceOfAddress(SavedAddressAnswer address)
    : type = address.type,
      description = address.description,
      super(address.place);

  final AddressType type;
  final String description;

  @override
  String titleIn(Texts texts) => addressTitle(texts, type, description);

  @override
  String? detailIn(Texts texts) => addressDetail(texts, type, description);
}

/// Where the phone was when the rider chose it.
final class PlaceOfPhone extends ChosenPlace {
  const PlaceOfPhone(super.point);

  @override
  String titleIn(Texts texts) => texts.ownLocation;
}

/// The home and the work are called so. Any other address has the word of its rider.
String addressTitle(Texts texts, AddressType type, String description) =>
    type == AddressType.other && description.isNotEmpty
    ? description
    : typeName(texts, type);

String? addressDetail(Texts texts, AddressType type, String description) =>
    description.isEmpty
    ? null
    : type == AddressType.other
    ? typeName(texts, type)
    : description;

String typeName(Texts texts, AddressType type) => switch (type) {
  AddressType.home => texts.homeAddress,
  AddressType.work => texts.workAddress,
  AddressType.other || AddressType.unknown => texts.otherAddress,
};

/// Whether two points are the same for a person: less than five metres apart. A map that was sent to a point
/// tells its middle in numbers that differ a little.
bool isSamePoint(GeoPoint one, GeoPoint other) => metresBetween(one, other) < 5;

/// The straight distance of two points of one city.
double metresBetween(GeoPoint one, GeoPoint other) {
  final (north, east) = _step(one, other);
  return sqrt(north * north + east * east);
}

/// How far a point is from the straight way between two other ones.
double metresFromWay(GeoPoint place, GeoPoint from, GeoPoint to) {
  final (north, east) = _step(from, to);
  final (placeNorth, placeEast) = _step(from, place);
  final length = north * north + east * east;
  final part = length == 0
      ? 0.0
      : ((placeNorth * north + placeEast * east) / length).clamp(0.0, 1.0);
  final (awayNorth, awayEast) = (
    placeNorth - part * north,
    placeEast - part * east,
  );
  return sqrt(awayNorth * awayNorth + awayEast * awayEast);
}

/// The direction from one point to another one, in degrees from the north to the east.
double directionBetween(GeoPoint from, GeoPoint to) {
  final (north, east) = _step(from, to);
  return atan2(east, north) * 180 / pi % 360;
}

/// How many metres one goes to the north and to the east.
(double north, double east) _step(GeoPoint from, GeoPoint to) {
  const metresOfDegree = 111320;
  return (
    (to.lat - from.lat) * metresOfDegree,
    (to.lng - from.lng) * metresOfDegree * cos(from.lat * pi / 180),
  );
}
