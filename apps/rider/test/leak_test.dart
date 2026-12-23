import 'package:taxi_rider/rider_app.dart';
import 'package:taxi_ui/testing.dart';

void main() => testLeaks(
  (tester) => PlayedApp(tester, riderApp),
  playedScreens(riderApp.app),
);
