import 'package:taxi_core/taxi_core.dart';

/// What the app knows of the location of the phone, and what stands in its way (PLAN-23 section 3.7).
///
/// None of these classes has words of its own: a text of a state would bring a place into a log.
sealed class OwnLocationState {
  const OwnLocationState();
}

/// The app has not looked yet, or nobody listens.
final class OwnLocationUnknown extends OwnLocationState {
  const OwnLocationUnknown();
}

/// The app may not read the location, and the phone can ask the person for it. Nobody was asked yet, or
/// the person refused: Android does not tell the two apart.
final class OwnLocationNotAllowed extends OwnLocationState {
  const OwnLocationNotAllowed();
}

/// The person refused, and the phone asks no more. Only the settings of the phone change that.
final class OwnLocationRefused extends OwnLocationState {
  const OwnLocationRefused();
}

/// The app may read the location, and it is switched off for the whole phone.
final class OwnLocationSwitchedOff extends OwnLocationState {
  const OwnLocationSwitchedOff();
}

/// Nothing stands in the way, and no location has come yet.
final class OwnLocationAwaited extends OwnLocationState {
  const OwnLocationAwaited();
}

/// The phone said where it is.
final class OwnLocationFound extends OwnLocationState {
  const OwnLocationFound(this.place, {required this.accuracyMetres});

  /// A location that is less accurate says about where the person is, and not where to be picked up.
  static const preciseMetres = 100.0;

  final GeoPoint place;

  /// The radius around the [place] in which the phone probably is. Null when it does not say.
  final double? accuracyMetres;

  bool get isPrecise => (accuracyMetres ?? double.infinity) <= preciseMetres;
}
