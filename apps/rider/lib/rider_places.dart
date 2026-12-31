import 'package:go_router/go_router.dart';
import 'package:taxi_rider/screens/addresses_screen.dart';
import 'package:taxi_rider/screens/profile_screen.dart';
import 'package:taxi_rider/screens/search_screen.dart';

/// The places of the rider app behind its home. No place has a point, a text or an address in it: what a
/// screen needs of these goes to it in the memory.
abstract final class RiderPlaces {
  static const profile = '/profile';
  static const addresses = '/addresses';
  static const searchPickup = '/search/pickup';
  static const searchDestination = '/search/destination';

  static final List<RouteBase> routes = [
    GoRoute(path: profile, builder: (_, _) => const ProfileScreen()),
    GoRoute(path: addresses, builder: (_, _) => const AddressesScreen()),
    GoRoute(
      path: searchPickup,
      builder: (_, _) => const TripSearchScreen(TripField.pickup),
    ),
    GoRoute(
      path: searchDestination,
      builder: (_, _) => const TripSearchScreen(TripField.destination),
    ),
  ];
}
