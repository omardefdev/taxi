import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_rider/rider_app.dart';
import 'package:taxi_ui/testing.dart';

/// The app of the rider on a phone that the test plays, with its map.
final class PlayedRiderApp extends PlayedMapApp {
  PlayedRiderApp(WidgetTester tester) : super(tester, riderApp);
}

/// Every screen of the app of the rider in the states that look different.
final List<PlayedScreen> riderScreens = [
  ...playedScreens(riderApp.app),
  ...playedMapScreens,
];
