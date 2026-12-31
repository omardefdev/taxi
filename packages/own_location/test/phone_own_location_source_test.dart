import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:geolocator/geolocator.dart';
import 'package:taxi_own_location/taxi_own_location.dart';

/// What the app asks of the package, and what it takes from it. No device has tried the package in this
/// app yet: the guide says what is still to see on one.
void main() {
  late _PlayedPackage package;
  const source = PhoneOwnLocationSource();

  setUp(() => GeolocatorPlatform.instance = package = _PlayedPackage());
  tearDown(() => debugDefaultTargetPlatformOverride = null);

  Map<String, dynamic> settings() {
    source.locations.listen((_) {});
    return package.settings!.toJson();
  }

  test('on Android it asks Android itself, and for no service', () {
    debugDefaultTargetPlatformOverride = TargetPlatform.android;
    final asked = settings();

    expect(package.settings, isA<AndroidSettings>());
    expect(asked['accuracy'], LocationAccuracy.best.index);
    expect(asked['distanceFilter'], 0);
    expect(asked['timeInterval'], 5000);
    expect(asked['timeLimit'], isNull);
    // The app has no part of Google Play services.
    expect(asked['forceLocationManager'], isTrue);
    // With one the package starts a service in the foreground.
    expect(asked['foregroundNotificationConfig'], isNull);
  });

  test('on iOS it asks for no location in the background', () {
    debugDefaultTargetPlatformOverride = TargetPlatform.iOS;
    final asked = settings();

    expect(package.settings, isA<AppleSettings>());
    expect(asked['accuracy'], LocationAccuracy.best.index);
    expect(asked['allowBackgroundLocationUpdates'], isFalse);
    expect(asked['showBackgroundLocationIndicator'], isFalse);
  });

  test('a measurement becomes a place with six decimals', () async {
    final found = <OwnLocationFound>[];
    final listening = source.locations.listen(found.add);
    [
      _position(latitude: 33.51234567, accuracy: 6.2),
      // The package fills a gap with a zero, and says beside it that it is none.
      _position(accuracy: null),
      _position(accuracy: -1),
      // Without a sense it is no place.
      _position(latitude: double.nan),
      _position(latitude: 91),
    ].forEach(package.positions.add);
    await pumpEventQueue();
    await listening.cancel();

    expect(found, hasLength(3));
    expect(found.first.place.lat, 33.512346);
    expect(found.first.place.lng, 36.25);
    expect(found.first.accuracyMetres, 6.2);
    expect(found.first.isPrecise, isTrue);
    for (final unknown in found.skip(1)) {
      expect(unknown.accuracyMetres, isNull);
      expect(unknown.isPrecise, isFalse);
    }
    expect(package.positions.hasListener, isFalse);
  });

  test('it says what stands in the way, the permission first', () async {
    package.isOn = false;
    for (final (permission, block) in [
      (LocationPermission.denied, OwnLocationBlock.notAllowed),
      (LocationPermission.unableToDetermine, OwnLocationBlock.notAllowed),
      (LocationPermission.deniedForever, OwnLocationBlock.refusedForGood),
      (LocationPermission.whileInUse, OwnLocationBlock.switchedOff),
      (LocationPermission.always, OwnLocationBlock.switchedOff),
    ]) {
      package.permission = permission;
      expect(await source.check(), block);
      expect(await source.ask(), block);
    }
    package.isOn = true;
    expect(await source.check(), isNull);
    expect(await source.ask(), isNull);
  });

  test('a question that is there already is no failure', () async {
    package
      ..permission = LocationPermission.denied
      ..failure = const PermissionRequestInProgressException('busy');
    expect(await source.ask(), OwnLocationBlock.notAllowed);
  });

  test('it opens the settings where the block ends', () async {
    for (final block in OwnLocationBlock.values) {
      await source.openSettings(block);
    }
    expect(package.opened, ['app', 'app', 'location']);
  });

  test('it tells of the switch of the phone, and survives an error', () async {
    var switches = 0;
    final listening = source.switches.listen((_) => switches++);
    package.services
      ..add(ServiceStatus.disabled)
      ..addError(StateError('no receiver'))
      ..add(ServiceStatus.enabled);
    await pumpEventQueue();
    expect(switches, 2);
    await listening.cancel();
  });
}

Position _position({double latitude = 33.5, double? accuracy = 5}) => Position(
  latitude: latitude,
  longitude: 36.25,
  timestamp: DateTime.utc(2027, 1, 10, 9),
  accuracy: accuracy ?? 0,
  hasAccuracy: accuracy != null,
  speed: 0,
  hasSpeed: false,
  heading: 0,
  hasHeading: false,
  isMocked: false,
  altitude: 0,
  altitudeAccuracy: 0,
  headingAccuracy: 0,
  speedAccuracy: 0,
);

/// The package of the location without a phone below it.
final class _PlayedPackage extends GeolocatorPlatform {
  LocationPermission permission = LocationPermission.whileInUse;
  bool isOn = true;
  Exception? failure;
  LocationSettings? settings;
  final opened = <String>[];
  final positions = StreamController<Position>.broadcast();
  final services = StreamController<ServiceStatus>.broadcast();

  @override
  Future<LocationPermission> checkPermission() async => permission;

  @override
  Future<LocationPermission> requestPermission() async =>
      failure == null ? permission : throw failure!;

  @override
  Future<bool> isLocationServiceEnabled() async => isOn;

  @override
  Stream<Position> getPositionStream({LocationSettings? locationSettings}) {
    settings = locationSettings;
    return positions.stream;
  }

  @override
  Stream<ServiceStatus> getServiceStatusStream() => services.stream;

  @override
  Future<bool> openAppSettings() async {
    opened.add('app');
    return true;
  }

  @override
  Future<bool> openLocationSettings() async {
    opened.add('location');
    return true;
  }
}
