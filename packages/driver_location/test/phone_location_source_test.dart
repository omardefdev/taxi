import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:geolocator/geolocator.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';

/// What the app asks of the package, and what it takes from it. The package itself is tried on a
/// device (AC-09-s).
void main() {
  late _PlayedPackage package;
  const source = PhoneLocationSource();
  const notice = LocationNotice(title: 'Title', text: 'Text');

  setUp(() => GeolocatorPlatform.instance = package = _PlayedPackage());
  tearDown(() => debugDefaultTargetPlatformOverride = null);

  Map<String, dynamic> settings() {
    source
        .measure(pace: const Duration(seconds: 5), notice: notice)
        .listen((_) {});
    return package.settings!.toJson();
  }

  test('on Android it asks for the best location and for the service', () {
    debugDefaultTargetPlatformOverride = TargetPlatform.android;
    final asked = settings();

    expect(package.settings, isA<AndroidSettings>());
    expect(asked['accuracy'], LocationAccuracy.best.index);
    expect(asked['distanceFilter'], 0);
    expect(asked['timeInterval'], 5000);
    expect(asked['timeLimit'], isNull);
    expect(asked['forceLocationManager'], isFalse);
    expect(asked['foregroundNotificationConfig'], {
      'notificationTitle': 'Title',
      'notificationText': 'Text',
      'notificationChannelName': 'Title',
      'notificationIcon': {'name': 'ic_notification', 'defType': 'drawable'},
      'enableWakeLock': true,
      'enableWifiLock': false,
      'setOngoing': true,
      'color': null,
    });
  });

  test('on iOS it asks for the location also in the background', () {
    debugDefaultTargetPlatformOverride = TargetPlatform.iOS;
    final asked = settings();

    expect(package.settings, isA<AppleSettings>());
    expect(asked['accuracy'], LocationAccuracy.bestForNavigation.index);
    expect(asked['distanceFilter'], 0);
    // The four points of PLAN-09 section 3.14.
    expect(asked['allowBackgroundLocationUpdates'], isTrue);
    expect(asked['pauseLocationUpdatesAutomatically'], isFalse);
    expect(asked['showBackgroundLocationIndicator'], isTrue);
    expect(asked['activityType'], ActivityType.automotiveNavigation.index);
  });

  group('a measurement', () {
    Future<List<LocationPoint>> pointsOf(List<Position> positions) async {
      final points = <LocationPoint>[];
      final listening = source
          .measure(pace: const Duration(seconds: 5), notice: notice)
          .listen(points.add);
      positions.forEach(package.positions.add);
      await pumpEventQueue();
      await listening.cancel();
      return points;
    }

    test('becomes a point with what the phone knows', () async {
      final [point] = await pointsOf([
        _position(accuracy: 6.2, speed: 8.5, heading: 271, isMocked: true),
      ]);
      expect(point.measuredAt, DateTime.utc(2027, 1, 10, 9));
      expect(point.latitude, 33.5);
      expect(point.longitude, 36.25);
      expect(point.accuracyMetres, 7);
      expect(point.speedMetresPerSecond, 8.5);
      expect(point.directionDegrees, 271);
      expect(point.isMock, isTrue);
    });

    test('has a gap where the phone measured nothing', () async {
      final [point] = await pointsOf([
        // The package fills the gaps with zeros, and says beside them that they are none.
        _position(accuracy: null, speed: null, heading: null),
      ]);
      expect(point.accuracyMetres, isNull);
      expect(point.speedMetresPerSecond, isNull);
      expect(point.directionDegrees, isNull);
      expect(point.isMock, isFalse);
    });

    test('without a sense has a gap as well, or is no point', () async {
      final points = await pointsOf([
        _position(accuracy: double.nan, speed: -1, heading: 361),
        _position(latitude: double.nan),
        _position(latitude: 91),
        _position(accuracy: double.infinity, speed: 0, heading: 0),
      ]);
      expect(points, hasLength(2));
      expect(points.first.accuracyMetres, isNull);
      expect(points.first.speedMetresPerSecond, isNull);
      expect(points.first.directionDegrees, isNull);
      expect(points.last.accuracyMetres, isNull);
      expect(points.last.speedMetresPerSecond, 0);
      expect(points.last.directionDegrees, 0);
    });
  });

  test('it says what stands in the way, the permission first', () async {
    package.isOn = false;
    for (final missing in [
      LocationPermission.denied,
      LocationPermission.deniedForever,
      LocationPermission.unableToDetermine,
    ]) {
      package.permission = missing;
      expect(await source.check(), LocationBlock.permissionMissing);
    }
    package
      ..permission = LocationPermission.whileInUse
      ..accuracy = LocationAccuracyStatus.reduced;
    expect(await source.check(), LocationBlock.onlyApproximate);
    package.accuracy = LocationAccuracyStatus.precise;
    expect(await source.check(), LocationBlock.switchedOff);
    package.isOn = true;
    expect(await source.check(), isNull);
  });

  test('it opens the settings where the block ends', () async {
    for (final block in LocationBlock.values) {
      await source.openSettings(block);
    }
    expect(package.opened, ['app', 'app', 'location']);
  });

  test('a question that is there already is no failure', () async {
    package.failure = const PermissionRequestInProgressException('busy');
    await source.askPermission();
  });

  test(
    'it tells when the location is switched, and survives an error',
    () async {
      var switches = 0;
      final listening = source.switches.listen((_) => switches++);
      package.services
        ..add(ServiceStatus.disabled)
        ..addError(StateError('no receiver'))
        ..add(ServiceStatus.enabled);
      await pumpEventQueue();
      expect(switches, 2);
      await listening.cancel();
    },
  );
}

Position _position({
  double latitude = 33.5,
  double? accuracy = 5,
  double? speed = 5,
  double? heading = 5,
  bool isMocked = false,
}) => Position(
  latitude: latitude,
  longitude: 36.25,
  timestamp: DateTime.utc(2027, 1, 10, 9),
  accuracy: accuracy ?? 0,
  hasAccuracy: accuracy != null,
  speed: speed ?? 0,
  hasSpeed: speed != null,
  heading: heading ?? 0,
  hasHeading: heading != null,
  isMocked: isMocked,
  altitude: 0,
  altitudeAccuracy: 0,
  headingAccuracy: 0,
  speedAccuracy: 0,
);

/// The package of the location without a phone below it.
final class _PlayedPackage extends GeolocatorPlatform {
  LocationPermission permission = LocationPermission.whileInUse;
  LocationAccuracyStatus accuracy = LocationAccuracyStatus.precise;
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
  Future<LocationAccuracyStatus> getLocationAccuracy() async {
    // As on Android.
    if (permission != LocationPermission.whileInUse) {
      throw PlatformException(code: 'PERMISSION_DENIED');
    }
    return accuracy;
  }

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
