import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/rider_places.dart';
import 'package:taxi_rider/screens/deletion_screen.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_rider/screens/registration_screen.dart';
import 'package:taxi_rider/screens/welcome_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The app of the rider.
final riderApp = AppParts(
  app: AppKind.rider,
  welcome: (_) => const WelcomeScreen(),
  registration: (_) => const RegistrationScreen(),
  deletion: (_) => const DeletionScreen(),
  home: (_) => const MainMapScreen(),
  routes: RiderPlaces.routes,
);
