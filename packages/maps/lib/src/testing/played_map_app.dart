import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/src/taxi_map.dart';
import 'package:taxi_maps/src/testing/played_map.dart';
import 'package:taxi_ui/testing.dart';

/// An app with a map that the test plays. No place that a person sees or chooses there is in the log or
/// in a store (AC-12-t).
base class PlayedMapApp extends PlayedApp {
  PlayedMapApp(super.tester, super.parts);

  final PlayedMap map = PlayedMap();

  /// Where the tests put the pin. Nothing else has these numbers.
  static const startPlace = GeoPoint(lat: 33.527184, lng: 36.291357);
  static const endPlace = GeoPoint(lat: 33.498263, lng: 36.318475);

  @override
  List<String> get secrets => [
    ...super.secrets,
    for (final GeoPoint(:lat, :lng) in const [startPlace, endPlace]) ...[
      '$lat',
      '$lng',
    ],
    PlayedServer.sampleLine,
  ];

  @override
  List<Override> get overrides => [
    ...super.overrides,
    mapLibraryProvider.overrideWithValue(map),
  ];
}
