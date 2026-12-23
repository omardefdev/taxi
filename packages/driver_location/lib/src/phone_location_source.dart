import 'package:flutter/foundation.dart';
import 'package:geolocator/geolocator.dart';
import 'package:taxi_driver_location/src/location_point.dart';
import 'package:taxi_driver_location/src/location_source.dart';

/// The location of the phone. The one class that names the package of the location (APP-1).
final class PhoneLocationSource implements LocationSource {
  const PhoneLocationSource();

  /// The picture of the notification, in `res/drawable` of the driver app.
  static const icon = 'ic_notification';

  /// A build for a trial can ask the location manager of Android in place of Google Play services,
  /// as the package does by itself on a phone without them. A release never reads it.
  static const managerValue = 'taxi.location_manager';
  static const _asksManager =
      kDebugMode && bool.fromEnvironment(managerValue, defaultValue: false);

  GeolocatorPlatform get _phone => GeolocatorPlatform.instance;

  @override
  Future<LocationBlock?> check() async {
    final isAllowed = switch (await _phone.checkPermission()) {
      LocationPermission.always || LocationPermission.whileInUse => true,
      LocationPermission.denied ||
      LocationPermission.deniedForever ||
      LocationPermission.unableToDetermine => false,
    };
    if (!isAllowed) {
      return LocationBlock.permissionMissing;
    }
    if (await _phone.getLocationAccuracy() == LocationAccuracyStatus.reduced) {
      return LocationBlock.onlyApproximate;
    }
    return await _phone.isLocationServiceEnabled()
        ? null
        : LocationBlock.switchedOff;
  }

  @override
  Future<void> askPermission() async {
    try {
      await _phone.requestPermission();
    } on Exception {
      // The question stands there already, or the screen is gone. What holds then says [check].
    }
  }

  @override
  Future<void> openSettings(LocationBlock block) => switch (block) {
    LocationBlock.permissionMissing ||
    LocationBlock.onlyApproximate => _phone.openAppSettings(),
    LocationBlock.switchedOff => _phone.openLocationSettings(),
  };

  @override
  Stream<void> get switches => _phone
      .getServiceStatusStream()
      .map<void>((_) {})
      // A phone that cannot say it is asked at the next start and when the app comes to the front.
      .handleError((_) {});

  @override
  Stream<LocationPoint> measure({
    required Duration pace,
    required LocationNotice notice,
  }) => _phone
      .getPositionStream(locationSettings: _settings(pace, notice))
      .map(_point)
      .where((point) => point != null)
      .cast();

  static LocationPoint? _point(Position position) => LocationPoint.measured(
    at: position.timestamp,
    latitude: position.latitude,
    longitude: position.longitude,
    // Android says apart from the value whether it measured it at all.
    accuracy: position.hasAccuracy ? position.accuracy : null,
    speed: position.hasSpeed ? position.speed : null,
    direction: position.hasHeading ? position.heading : null,
    isMock: position.isMocked,
  );

  static LocationSettings _settings(Duration pace, LocationNotice notice) =>
      switch (defaultTargetPlatform) {
        // Nobody has built it or tried it on iOS yet. The guide says what the project needs.
        TargetPlatform.iOS => AppleSettings(
          accuracy: LocationAccuracy.bestForNavigation,
          activityType: ActivityType.automotiveNavigation,
          allowBackgroundLocationUpdates: true,
          pauseLocationUpdatesAutomatically: false,
          showBackgroundLocationIndicator: true,
        ),
        _ => AndroidSettings(
          accuracy: LocationAccuracy.best,
          intervalDuration: pace,
          forceLocationManager: _asksManager,
          foregroundNotificationConfig: ForegroundNotificationConfig(
            notificationTitle: notice.title,
            notificationText: notice.text,
            notificationChannelName: notice.title,
            notificationIcon: const AndroidResource(name: icon),
            enableWakeLock: true,
            setOngoing: true,
          ),
        ),
      };
}
