import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_rider/screens/deletion_screen.dart';
import 'package:taxi_rider/screens/profile_screen.dart';
import 'package:taxi_rider/screens/registration_screen.dart';
import 'package:taxi_rider/screens/welcome_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The app of the rider. PLAN-23 replaces its home.
final riderApp = AppParts(
  app: AppKind.rider,
  welcome: (_) => const WelcomeScreen(),
  registration: (_) => const RegistrationScreen(),
  deletion: (_) => const DeletionScreen(),
  home: (_) => const TemporaryHomeScreen(parts: [ProfilePart(), MapPart()]),
  routes: [ProfilePart.route, MapPart.route],
);
