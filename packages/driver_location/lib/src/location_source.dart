import 'package:taxi_driver_location/src/location_point.dart';

/// Why the location cannot be measured, although somebody wants it.
enum LocationBlock {
  permissionMissing,

  /// The app may only know the region of the phone.
  onlyApproximate,

  /// The location is switched off for the whole phone.
  switchedOff,
}

/// The texts of the permanent notification of Android.
final class LocationNotice {
  const LocationNotice({required this.title, required this.text});

  final String title;
  final String text;
}

/// Where the locations come from. The rules above it do not know the phone.
abstract interface class LocationSource {
  /// What stands in the way now. Null when nothing does.
  Future<LocationBlock?> check();

  /// Lets the phone ask the person for the precise location.
  Future<void> askPermission();

  /// Opens the settings of the phone where this block ends.
  Future<void> openSettings(LocationBlock block);

  /// The location was switched on or off for the whole phone. [check] says what holds.
  Stream<void> get switches;

  /// One request to the phone, from the first listener until it cancels: the best location that the
  /// phone has, about every [pace]. On Android the foreground service runs for the same time, with
  /// the [notice].
  ///
  /// Android lets the service begin only while the app is in front. After an error the request may go
  /// on or be dead, and it does not say which.
  Stream<LocationPoint> measure({
    required Duration pace,
    required LocationNotice notice,
  });
}
