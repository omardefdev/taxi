import 'package:flutter/foundation.dart';
import 'package:geolocator/geolocator.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_own_location/src/own_location_source.dart';
import 'package:taxi_own_location/src/own_location_state.dart';

/// The location of the phone. The one file of this member that names the package of the location (APP-1).
final class PhoneOwnLocationSource implements OwnLocationSource {
  const PhoneOwnLocationSource();

  /// About so often the phone measures while a screen listens.
  static const pace = Duration(seconds: 5);

  GeolocatorPlatform get _phone => GeolocatorPlatform.instance;

  @override
  Future<OwnLocationBlock?> check() async =>
      await _blockOf(await _phone.checkPermission());

  @override
  Future<OwnLocationBlock?> ask() async {
    try {
      return await _blockOf(await _phone.requestPermission());
    } on Exception {
      // The question stands there already, or the screen is gone.
      return check();
    }
  }

  @override
  Future<void> openSettings(OwnLocationBlock block) => switch (block) {
    OwnLocationBlock.notAllowed ||
    OwnLocationBlock.refusedForGood => _phone.openAppSettings(),
    OwnLocationBlock.switchedOff => _phone.openLocationSettings(),
  };

  @override
  Stream<void> get switches => _phone
      .getServiceStatusStream()
      .map<void>((_) {})
      // A phone that cannot say it is asked again when the app comes to the front.
      .handleError((_) {});

  @override
  Stream<OwnLocationFound> get locations => _phone
      .getPositionStream(locationSettings: _settings)
      .where(
        (position) =>
            position.latitude.abs() <= 90 && position.longitude.abs() <= 180,
      )
      .map(
        (position) => OwnLocationFound(
          GeoPoint(
            lat: _rounded(position.latitude),
            lng: _rounded(position.longitude),
          ),
          accuracyMetres: position.hasAccuracy && position.accuracy >= 0
              ? position.accuracy
              : null,
        ),
      );

  Future<OwnLocationBlock?> _blockOf(LocationPermission permission) async =>
      switch (permission) {
        LocationPermission.always || LocationPermission.whileInUse =>
          await _phone.isLocationServiceEnabled()
              ? null
              : OwnLocationBlock.switchedOff,
        LocationPermission.deniedForever => OwnLocationBlock.refusedForGood,
        LocationPermission.denied ||
        LocationPermission.unableToDetermine => OwnLocationBlock.notAllowed,
      };

  /// Six decimals, as everywhere in the interface.
  static double _rounded(double degrees) =>
      double.parse(degrees.toStringAsFixed(6));

  static LocationSettings get _settings => switch (defaultTargetPlatform) {
    // Nobody has built it or tried it on iOS yet. The guide says what the project needs.
    TargetPlatform.iOS => AppleSettings(
      accuracy: LocationAccuracy.best,
      allowBackgroundLocationUpdates: false,
    ),
    // The rider app holds no part of Google Play services, so it asks Android itself. Without the texts
    // of a notification the package starts no service in the foreground.
    _ => AndroidSettings(
      accuracy: LocationAccuracy.best,
      intervalDuration: pace,
      forceLocationManager: true,
    ),
  };
}
