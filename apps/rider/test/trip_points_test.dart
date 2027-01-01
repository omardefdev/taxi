import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// The trip points: how the rider comes to them, and what the home shows of both (AC-23-r). With both of them
/// the map shows the route of the estimate too (PLAN-24 section 3.3).
void main() {
  const start = PlayedMapApp.startPlace;
  const cafe = PlayedRiderApp.cafe;
  final cafeName = PlayedRiderApp.isolated(cafe.name);

  late PlayedRiderApp app;

  Future<void> open(WidgetTester tester, AppLanguage language) async {
    app = PlayedRiderApp(tester);
    preparePhone(app, language);
    app
      ..knowPlaces()
      ..keepAddress(AddressType.home, description: PlayedRiderApp.description);
    app.location.block = null;
    await app.enter();
    await app.findHere();
  }

  /// The four ways to a point, from the screen of the search, and how the home calls the point then.
  Map<String, (GeoPoint, String, Future<void> Function(String label))> ways() =>
      {
        'the search': (
          cafe.place,
          cafe.name,
          (label) async {
            await app.search(label);
            await app.tap(cafeName);
          },
        ),
        'the pin': (
          PlayedMapApp.endPlace,
          PlayedRiderApp.street.name!,
          (label) async {
            await app.tap(app.texts.chooseOnMap);
            await app.movePinTo(PlayedMapApp.endPlace);
            await app.tap(app.texts.takePoint);
          },
        ),
        'a saved address': (
          PlayedRiderApp.house,
          app.texts.homeAddress,
          (label) => app.tap(PlayedRiderApp.isolated(app.texts.homeAddress)),
        ),
        'the own location': (
          PlayedRiderApp.here,
          app.texts.ownLocation,
          (label) => app.tap(app.texts.ownLocation),
        ),
      };

  void expectWhole(WidgetTester tester, GeoPoint one, GeoPoint two) {
    final TaxiMap(:covered) = tester.widget(find.byType(TaxiMap));
    final visible = covered.deflateSize(tester.getSize(find.byType(TaxiMap)));
    final whole = MapView.whole([one, ...app.map.line!, two])
        .cameraFor(visible);
    expect(app.map.camera!.place.lat, whole.place.lat);
    expect(app.map.camera!.place.lng, whole.place.lng);
    expect(app.map.camera!.zoom, moreOrLessEquals(whole.zoom!, epsilon: 0.5));
  }

  for (final language in AppLanguage.values) {
    for (final way in [
      'the search',
      'the pin',
      'a saved address',
      'the own location',
    ]) {
      testWidgets('the destination comes by $way in ${language.name}', (
        tester,
      ) async {
        await open(tester, language);
        await app.movePinTo(start);
        final (place, name, go) = ways()[way]!;
        await app.tap(app.texts.whereTo);
        await go(app.texts.destination);

        expect(app.map.markers!['end']!.place.lat, place.lat);
        expect(app.map.markers!['start']!.place.lat, start.lat);
        expect(find.text(PlayedRiderApp.isolated(name)), findsWidgets);
        expect(find.byType(MapPin), findsNothing);
        await app.rest();
        expectWhole(tester, start, place);
        await app.stop();
      });

      testWidgets('the pickup point comes by $way in ${language.name}', (
        tester,
      ) async {
        await open(tester, language);
        final (place, name, go) = ways()[way]!;
        await tester.tap(find.text(app.texts.pickupPoint));
        await tester.pumpAndSettle();
        await go(app.texts.pickupPoint);
        // The search goes on with the destination.
        expect(
          tester
              .widget<TextField>(app.field(app.texts.pickupPoint))
              .controller!
              .text,
          name,
        );
        await tester.tap(find.byType(BackButton));
        await app.rest();
        expect(find.text(PlayedRiderApp.isolated(name)), findsOneWidget);
        expect(app.map.camera!.place.lat, place.lat);
        expect(find.byType(MapPin), findsOneWidget);
        await app.stop();
      });
    }

    testWidgets('both points stay free of the sheet until the rider moves the '
        'map in ${language.name}', (tester) async {
      // So high that the sheet does not reach its limit.
      tester.view
        ..physicalSize = const Size(400, 1400)
        ..devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      await open(tester, language);
      await app.movePinTo(start);
      await app.tap(app.texts.whereTo);
      await app.search(app.texts.destination);
      // Without a route the sheet is low, and a new notice makes it higher.
      app.server.trips.isRouteServiceAway = true;
      await app.tap(cafeName);
      await app.rest();
      final low = app.map.covered.bottom;
      expectWhole(tester, start, cafe.place);

      // The service types make the sheet higher, and the route comes onto the map.
      app.server.trips.isRouteServiceAway = false;
      await app.tap(app.texts.tryAgain);
      await app.rest();
      expect(app.map.covered.bottom, greaterThan(low));
      expect(app.map.line, isNotEmpty);
      expectWhole(tester, start, cafe.place);

      app.map.restOver(PlayedMapApp.endPlace);
      app.server.trips.isRouteServiceAway = true;
      await tester.pump(const Duration(minutes: 6));
      await app.tap(app.texts.newEstimate);
      await app.rest();
      expect(app.map.covered.bottom, low);
      expect(app.map.camera!.place, same(PlayedMapApp.endPlace));
      await app.stop();
    });

    testWidgets(
      'both can be changed, cleared and begun anew in ${language.name}',
      (tester) async {
        await open(tester, language);
        await app.movePinTo(start);
        await app.tap(app.texts.whereTo);
        await app.search(app.texts.destination);
        await app.tap(cafeName);

        // Another destination.
        await tester.tap(find.text(app.texts.destination));
        await tester.pumpAndSettle();
        await app.tap(PlayedRiderApp.isolated(app.texts.homeAddress));
        expect(app.map.markers!['end']!.place.lat, PlayedRiderApp.house.lat);
        await app.rest();
        expectWhole(tester, start, PlayedRiderApp.house);

        // Without its pickup point the pin stands where it was.
        await app.tapSign(app.texts.clearPickup);
        await app.rest();
        expect(find.byType(MapPin), findsOneWidget);
        expect(app.map.markers!.keys, isNot(contains('start')));
        expect(app.map.camera!.place.lat, start.lat);
        expect(find.text(app.texts.whereTo), findsNothing);
        await app.movePinTo(PlayedMapApp.endPlace);
        await app.tap(app.texts.startFromHere);
        expect(app.map.markers!['start']!.place.lat, PlayedMapApp.endPlace.lat);

        // Without its destination the pickup point goes on.
        await app.tapSign(app.texts.clearDestination);
        await app.rest();
        expect(find.text(app.texts.whereTo), findsOneWidget);
        expect(app.map.camera!.place.lat, PlayedMapApp.endPlace.lat);

        await app.tap(app.texts.whereTo);
        await app.tap(PlayedRiderApp.isolated(app.texts.homeAddress));
        await app.tap(app.texts.startOver);
        await app.rest();
        expect(app.map.markers!.keys, ['own']);
        expect(find.text(app.texts.whereTo), findsOneWidget);
        expect(find.byType(MapPin), findsOneWidget);
        await app.stop();
      },
    );
  }

  testWidgets('the same place can be both', (tester) async {
    await open(tester, AppLanguage.arabic);
    await app.movePinTo(cafe.place);
    await app.tap(app.texts.whereTo);
    await app.search(app.texts.destination);
    await app.tap(cafeName);
    expect(app.map.markers!.keys, containsAll(['start', 'end']));
    await app.rest();
    expectWhole(tester, cafe.place, cafe.place);
    await app.stop();
  });

  testWidgets(
    'with one point the home shows nothing that belongs to a request',
    (tester) async {
      await open(tester, AppLanguage.arabic);
      await app.movePinTo(start);
      expect(app.map.line, isEmpty);
      expect(find.text(app.texts.requestTrip), findsNothing);
      expect(app.estimates, 0);
      await app.tap(app.texts.whereTo);
      await app.search(app.texts.destination);
      await app.tap(cafeName);
      await app.tapSign(app.texts.clearPickup);
      await app.rest();
      expect(app.map.line, isEmpty);
      expect(find.text(app.texts.requestTrip), findsNothing);
      expect(app.server.of(Operations.findRoute), isEmpty);
      await app.stop();
    },
  );

  testWidgets('another language gives both points their names again', (
    tester,
  ) async {
    await open(tester, AppLanguage.arabic);
    app.server.nameOf = (point, language) =>
        AddressFound(name: 'name ${point.lat} in $language', complete: true);
    // The secrets of the test have the places.
    await app.movePinTo(start);
    await app.tap(app.texts.whereTo);
    await app.tap(app.texts.chooseOnMap);
    await app.movePinTo(PlayedMapApp.endPlace);
    await app.tap(app.texts.takePoint);
    await app.openProfile();
    await app.switchLanguage();
    await tester.tap(find.byType(BackButton));
    await app.rest();
    for (final point in [start, PlayedMapApp.endPlace]) {
      expect(
        find.text(PlayedRiderApp.isolated('name ${point.lat} in en')),
        findsOneWidget,
      );
    }
    await app.stop();
  });

  testWidgets('a sign-out leaves none of them', (tester) async {
    await open(tester, AppLanguage.arabic);
    await app.movePinTo(start);
    await app.tap(app.texts.whereTo);
    await app.search(app.texts.destination);
    await app.tap(cafeName);
    await app.openProfile();
    await app.tap(app.texts.signOut);
    await app.signIn();
    await app.rest();
    expect(find.text(cafeName), findsNothing);
    expect(find.text(app.texts.whereTo), findsOneWidget);
    expect(app.map.markers!.keys, isNot(contains('end')));
    await app.stop();
  });
}
