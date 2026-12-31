import 'package:taxi_own_location/src/own_location_state.dart';

/// Why the phone gives no location.
enum OwnLocationBlock { notAllowed, refusedForGood, switchedOff }

/// The phone, as this member needs it. The rules above it do not know the package.
abstract interface class OwnLocationSource {
  /// What stands in the way now. Null when nothing does. It asks the person nothing.
  Future<OwnLocationBlock?> check();

  /// Lets the phone ask the person for the precise location, and says what stands in the way then. It may
  /// never answer: a person can leave the question open.
  Future<OwnLocationBlock?> ask();

  /// Opens the settings of the phone in which this block ends.
  Future<void> openSettings(OwnLocationBlock block);

  /// The location was switched on or off for the whole phone.
  Stream<void> get switches;

  /// Where the phone is, from the first listener until it cancels.
  Stream<OwnLocationFound> get locations;
}
