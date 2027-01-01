import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/rider_places.dart';
import 'package:taxi_rider/screens/addresses_screen.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_rider/screens/profile_screen.dart';
import 'package:taxi_rider/screens/registration_screen.dart';
import 'package:taxi_rider/screens/search_screen.dart';
import 'package:taxi_rider/screens/trip_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// The ways from the home, and who reaches none of them (AC-23-t, AC-24-r).
void main() {
  PlayedRiderApp play(WidgetTester tester) {
    final app = PlayedRiderApp(tester);
    preparePhone(app, AppLanguage.arabic);
    return app;
  }

  Future<void> goTo(WidgetTester tester, String place) async {
    GoRouter.of(tester.element(find.byType(Scaffold).first)).go(place);
    await tester.pumpAndSettle();
  }

  const places = {
    RiderPlaces.profile: ProfileScreen,
    RiderPlaces.addresses: AddressesScreen,
    RiderPlaces.searchPickup: TripSearchScreen,
    RiderPlaces.searchDestination: TripSearchScreen,
    RiderPlaces.trip: TripScreen,
  };

  void expectNothingBehindIt() {
    for (final screen in {MainMapScreen, ...places.values}) {
      expect(find.byType(screen, skipOffstage: false), findsNothing);
    }
  }

  testWidgets('the home has a way to each of them, and back', (tester) async {
    expect(
      RiderPlaces.routes.map((route) => (route as GoRoute).path),
      places.keys,
    );
    final app = play(tester);
    await app.enter();
    for (final (way, screen) in <(Finder Function(), Type)>[
      (() => find.byTooltip(app.texts.profile), ProfileScreen),
      (() => find.byTooltip(app.texts.savedAddresses), AddressesScreen),
      (() => find.text(app.texts.pickupPoint), TripSearchScreen),
      (() => find.text(app.texts.whereTo), TripSearchScreen),
    ]) {
      expect(find.byType(MainMapScreen), findsOneWidget);
      await tester.tap(way());
      await tester.pumpAndSettle();
      expect(find.byType(screen), findsOneWidget);
      await tester.tap(find.byType(BackButton));
      await app.rest();
    }
    expect(find.byType(MainMapScreen), findsOneWidget);
    await app.stop();
  });

  testWidgets('without a trip the place of the trip is the home', (
    tester,
  ) async {
    final app = play(tester);
    await app.enter();
    await goTo(tester, RiderPlaces.trip);
    expect(find.byType(TripScreen), findsNothing);
    expect(find.byType(MainMapScreen), findsOneWidget);
    await app.stop();
  });

  testWidgets('with a trip there is a way to it, and back', (tester) async {
    final app = play(tester);
    app.keepTrip();
    await app.enter();
    for (final goBack in <Future<void> Function()>[
      () => app.tapSign('رجوع'),
      app.goBack,
    ]) {
      await app.tap(app.texts.showTrip);
      expect(find.byType(TripScreen), findsOneWidget);
      await goBack();
      expect(find.byType(TripScreen), findsNothing);
      expect(find.byType(MainMapScreen), findsOneWidget);
    }
    await app.stop();
  });

  testWidgets('who is registering reaches none of them', (tester) async {
    final app = play(tester);
    await app.continueRegistration(name: null);
    for (final place in ['/home', ...places.keys]) {
      await goTo(tester, place);
      expect(find.byType(RegistrationScreen), findsOneWidget);
      expectNothingBehindIt();
    }
    await app.stop();
  });

  testWidgets('who is blocked reaches none of them', (tester) async {
    final app = play(tester);
    await app.beBlocked();
    for (final place in ['/home', ...places.keys]) {
      await goTo(tester, place);
      expect(find.text(app.texts.deleteAccount), findsOneWidget);
      expectNothingBehindIt();
    }
    await app.stop();
  });

  testWidgets('who has signed out reaches none of them', (tester) async {
    final app = play(tester);
    await app.enter();
    await app.openProfile();
    await app.tap(app.texts.signOut);
    for (final place in ['/home', ...places.keys]) {
      await goTo(tester, place);
      expect(find.byType(PhoneField), findsOneWidget);
      expectNothingBehindIt();
    }
    await app.stop();
  });
}
