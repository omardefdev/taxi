import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver/location/location_part.dart';
import 'package:taxi_driver/location/location_providers.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The app of the driver. It never offers a registration (F-01 BR-9). PLAN-27 replaces its home.
final driverApp = AppParts(
  app: AppKind.driver,
  home: (_) => const TemporaryHomeScreen(parts: [LocationPart(), MapPart()]),
  routes: [MapPart.route],
  services: [locationSendingProvider],
);
