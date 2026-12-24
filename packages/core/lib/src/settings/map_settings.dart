import 'package:flutter/foundation.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/language/app_language.dart';
import 'package:taxi_core/src/server_address.dart';

/// Where the map is and how it opens, as the server says it (PLAN-12 section 3.2). Two of them are
/// equal when they say the same, so a new answer with the same map changes nothing on a screen.
@immutable
final class MapSettings {
  const MapSettings._(this._address, this.firstPlace, this.firstZoom);

  /// Takes the part of an answer or of a kept copy. Null when there is none, and when it is refused:
  /// its address is not whole, or it has no TLS and this is no debug build, or its first view is none.
  static MapSettings? read(AppMap? map, {required bool isDebug}) {
    if (map == null ||
        map.firstPlace.lat.abs() > 90 ||
        map.firstPlace.lng.abs() > 180) {
      return null;
    }
    try {
      return MapSettings._(
        wholeAddress(map.address, isDebug: isDebug),
        map.firstPlace,
        map.firstZoom,
      );
    } on ServerAddressProblem {
      return null;
    }
  }

  final String _address;

  /// The place in the middle of the first view.
  final GeoPoint firstPlace;

  /// The zoom of the first view.
  final double firstZoom;

  /// The style of a language, the only address of the map that an app knows.
  String styleIn(AppLanguage language) =>
      '$_address/style/taxi-${language.code}';

  @override
  bool operator ==(Object other) =>
      other is MapSettings &&
      other._address == _address &&
      other.firstPlace.lat == firstPlace.lat &&
      other.firstPlace.lng == firstPlace.lng &&
      other.firstZoom == firstZoom;

  @override
  int get hashCode =>
      Object.hash(_address, firstPlace.lat, firstPlace.lng, firstZoom);
}
