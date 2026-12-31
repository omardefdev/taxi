import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_ui/taxi_ui.dart';

import 'support.dart';

/// AC-12-g, AC-12-h and AC-12-i: the package with a map that the test plays.
void main() {
  const here = GeoPoint(lat: 33.51, lng: 36.28);
  const there = GeoPoint(lat: 33.53, lng: 36.32);
  const start = MapMarker(id: 'start', place: here, kind: MarkerKind.start);
  const end = MapMarker(id: 'end', place: there, kind: MarkerKind.end);

  MapMarker vehicle(double direction, [GeoPoint place = here]) =>
      MapMarker.vehicle(id: 'car-7', place: place, direction: direction);

  final notice = find.widgetWithText(Notice, 'تعذّر عرض الخريطة');
  final tryAgain = find.text('إعادة المحاولة');

  group('the style', () {
    testWidgets('has the language of the app and the first view', (
      tester,
    ) async {
      for (final language in AppLanguage.values) {
        final app = await openMap(tester, Wanted(), language: language);

        expect(
          app.map.start!.style,
          'https://map.taxi.test/style/taxi-${language.code}',
        );
        expect(app.map.start!.place.lat, 33.5);
        expect(app.map.start!.place.lng, 36.3);
        expect(app.map.start!.zoom, 11);
        expect(app.map.start!.canTurn, isFalse);
        await app.stop();
      }
    });

    testWidgets('may open at a view of the screen', (tester) async {
      final wanted = Wanted()..opening = const MapView.place(there, zoom: 15);
      final app = await openMap(tester, wanted);

      expect(app.map.start!.place, same(there));
      expect(app.map.start!.zoom, 15);
      await app.stop();
    });

    testWidgets('a new language brings the other one, with everything again', (
      tester,
    ) async {
      final wanted = Wanted()
        ..markers = [start, end]
        ..line = [here, there]
        ..covered = const EdgeInsetsDirectional.only(bottom: 200);
      final app = await openMap(tester, wanted);
      expect(app.map.style, endsWith('taxi-ar'));
      app.map.asked.clear();

      await app.switchLanguage();

      expect(app.map.areas, 1);
      expect(app.map.style, endsWith('taxi-en'));
      expect(app.map.asked, [
        'style',
        for (final kind in MarkerKind.values) 'picture ${kind.name}',
        'layers',
        'line',
        'markers',
        'cover',
      ]);
      expect(app.map.line, [here, there]);
      expect(app.map.markers!.values, [start, end]);
      await app.stop();
    });

    testWidgets('nothing is asked of a map before its style is there', (
      tester,
    ) async {
      final wanted = Wanted()..markers = [start];
      final app = await openMap(
        tester,
        wanted,
        before: (app) => app.map.isReachable = false,
      );
      wanted.controller.show(const MapView.place(there, zoom: 14));
      await change(tester, () => wanted.markers = [start, end]);
      expect(app.map.asked, isEmpty);

      app.map
        ..isReachable = true
        ..arrive();
      await pumpALittle(tester);
      expect(app.map.markers!.keys, ['start', 'end']);
      expect(app.map.camera!.place, same(there));
      expect(app.map.camera!.zoom, 14);
      // The view comes last, when everything is there.
      expect(app.map.asked.last, 'move');
      await app.stop();
    });
  });

  testWidgets('a view that comes at the end of a frame needs no other reason '
      'for the next one', (tester) async {
    final wanted = Wanted();
    final app = await openMap(tester, wanted);
    app.map.asked.clear();
    WidgetsBinding.instance
      ..addPostFrameCallback(
        (_) => wanted.controller.show(const MapView.place(there, zoom: 14)),
      )
      ..scheduleFrame();
    await tester.pumpAndSettle();
    expect(app.map.asked, ['move']);
    expect(app.map.camera!.place, same(there));
    await app.stop();
  });

  group('the markers', () {
    testWidgets('are shown, changed and emptied, and one that stays is not '
        'made again', (tester) async {
      final wanted = Wanted()..markers = [start, vehicle(90)];
      final app = await openMap(tester, wanted);
      expect(app.map.markers!.keys, ['start', 'car-7']);
      expect(app.map.markers!['car-7']!.direction, 90);
      expect(app.map.pictures, {
        for (final kind in MarkerKind.values) kind.name,
      });
      app.map.asked.clear();

      await change(tester, () => wanted.markers = [start, vehicle(135, there)]);
      expect(app.map.markers!['car-7']!.direction, 135);
      expect(app.map.markers!['car-7']!.place, same(there));
      await change(
        tester,
        () => wanted.markers = [start, end, vehicle(135, there)],
      );
      // The same set in a new list is no change.
      await change(
        tester,
        () => wanted.markers = [start, end, vehicle(135, there)],
      );
      // One step each, in which no marker leaves and comes back.
      expect(app.map.asked, List.filled(2, 'change of the markers'));
      expect(app.map.made, {'start': 1, 'car-7': 1, 'end': 1});

      await change(tester, () => wanted.markers = const []);
      expect(app.map.markers, isEmpty);
      // They stand above everything.
      expect(app.map.layersNow.last, 'markers');
      await app.stop();
    });
  });

  group('the line', () {
    testWidgets('lies below the first name of the style, and changes', (
      tester,
    ) async {
      final wanted = Wanted();
      final app = await openMap(tester, wanted);
      expect(app.map.line, isEmpty);
      expect(app.map.layersNow, [
        'land',
        'road',
        'border-country',
        'line',
        'name-other-place',
        'name-city',
        'markers',
      ]);
      app.map.asked.clear();

      final places = readRouteLine(PlayedServer.sampleLine)!;
      await change(tester, () => wanted.line = places);
      expect(app.map.line, same(places));
      // The same places once more are no change.
      await change(tester, () => wanted.line = [...places]);
      expect(app.map.asked, ['change of the line']);
      await change(tester, () => wanted.line = const []);
      expect(app.map.line, isEmpty);
      await app.stop();
    });
  });

  group('the pin and the view', () {
    testWidgets('the place under the pin comes at each rest', (tester) async {
      final wanted = Wanted()..hasPin = true;
      final app = await openMap(tester, wanted);

      expect(wanted.rests.single.lat, 33.5);
      app.map
        ..restOver(here)
        ..restOver(there);
      expect(wanted.rests.skip(1), [here, there]);

      final area = tester.getRect(find.byType(TaxiMap));
      final pin = tester.getRect(find.byType(MapPin));
      expect(pin.bottomCenter, area.center);
      await app.stop();
    });

    testWidgets('a covered part moves the middle and the credit', (
      tester,
    ) async {
      final wanted = Wanted()
        ..hasPin = true
        ..covered = const EdgeInsetsDirectional.only(start: 40, bottom: 300);
      final app = await openMap(tester, wanted);

      // The start is on the right side in Arabic.
      expect(app.map.covered, const EdgeInsets.fromLTRB(0, 0, 40, 300));
      final area = tester.getRect(find.byType(TaxiMap));
      expect(
        tester.getRect(find.byType(MapPin)).bottomCenter,
        app.map.covered.deflateRect(area).center,
      );
      expect(
        tester.getRect(find.text(mapCredit)).bottom,
        lessThanOrEqualTo(area.bottom - 300),
      );

      app.map.asked.clear();
      await change(tester, () => wanted.covered = EdgeInsetsDirectional.zero);
      expect(app.map.asked, ['cover']);
      expect(app.map.covered, EdgeInsets.zero);
      await app.stop();
    });

    testWidgets('it moves to a place, and to the whole of a line', (
      tester,
    ) async {
      final wanted = Wanted();
      final app = await openMap(tester, wanted);

      wanted.controller.show(const MapView.place(there));
      await pumpALittle(tester);
      expect(app.map.camera!.place, same(there));
      expect(app.map.camera!.zoom, 11);
      expect(app.map.isAnimated, isTrue);

      const line = MapView.whole([here, there]);
      wanted.controller.show(line);
      await pumpALittle(tester);
      final size = tester.getSize(find.byType(TaxiMap));
      final whole = app.map.camera!;
      expect(whole.zoom, line.cameraFor(size).zoom);

      // With less space the same line needs a smaller zoom.
      await change(
        tester,
        () => wanted.covered = const EdgeInsetsDirectional.only(start: 200),
      );
      wanted.controller.show(line);
      await pumpALittle(tester);
      expect(
        app.map.camera!.zoom,
        line.cameraFor(Size(size.width - 200, size.height)).zoom,
      );
      expect(app.map.camera!.zoom, lessThan(whole.zoom!));
      await app.stop();
    });

    testWidgets('it does not fly for a person who wants no movement', (
      tester,
    ) async {
      tester.platformDispatcher.accessibilityFeaturesTestValue =
          const FakeAccessibilityFeatures(disableAnimations: true);
      addTearDown(tester.platformDispatcher.clearAllTestValues);
      final wanted = Wanted();
      final app = await openMap(tester, wanted);
      wanted.controller.show(const MapView.place(there));
      await pumpALittle(tester);

      expect(app.map.camera!.place, same(there));
      expect(app.map.isAnimated, isFalse);
      await app.stop();
    });
  });

  group('the states', () {
    testWidgets('a map that does not arrive is not available, and a new try '
        'brings it', (tester) async {
      final app = await openMap(
        tester,
        Wanted(),
        before: (app) => app.map.isReachable = false,
      );
      expect(find.byType(LinearProgressIndicator), findsOneWidget);
      expect(notice, findsNothing);

      await tester.pump(MapKeeper.patience);
      expect(find.byType(LinearProgressIndicator), findsNothing);
      expect(notice, findsOneWidget);
      expect(find.text(mapCredit), findsOneWidget);
      // Most of the area stays free for what has arrived.
      expect(
        tester.getSize(notice).height,
        lessThan(tester.getSize(find.byType(TaxiMap)).height / 3),
      );

      // The next try has its own time.
      await tester.tap(tryAgain);
      await pumpALittle(tester);
      expect(notice, findsNothing);
      expect(find.byType(LinearProgressIndicator), findsOneWidget);
      await tester.pump(MapKeeper.patience);
      expect(notice, findsOneWidget);

      app.map.isReachable = true;
      await tester.tap(tryAgain);
      await tester.pumpAndSettle();
      expect(notice, findsNothing);
      expect(find.byType(LinearProgressIndicator), findsNothing);
      expect(app.map.style, isNotNull);
      expect(app.map.areas, 1);
      await app.stop();
    });

    testWidgets('a map that comes late is shown all the same', (tester) async {
      final app = await openMap(
        tester,
        Wanted(),
        before: (app) => app.map.isReachable = false,
      );
      // The style comes and the tiles do not.
      app.map.loadOnlyStyle();
      await tester.pump(MapKeeper.patience);
      expect(notice, findsOneWidget);

      app.map.mapDrawnNow();
      await tester.pumpAndSettle();
      expect(notice, findsNothing);
      // Later losses are the ones of single tiles, and the map stays.
      await tester.pump(MapKeeper.patience * 2);
      expect(notice, findsNothing);
      await app.stop();
    });

    testWidgets('a map that says that it failed is not available', (
      tester,
    ) async {
      final wanted = Wanted()..markers = [start];
      final app = await openMap(tester, wanted);
      app.map.fail();
      await tester.pumpAndSettle();
      expect(notice, findsOneWidget);

      await tester.tap(tryAgain);
      await tester.pumpAndSettle();
      expect(notice, findsNothing);
      expect(app.map.markers!.keys, ['start']);
      await app.stop();
    });

    testWidgets('an area that was never made is made again', (tester) async {
      final app = await openMap(
        tester,
        Wanted(),
        before: (app) => app.map.canBeMade = false,
      );
      await tester.pump(MapKeeper.patience);
      expect(notice, findsOneWidget);

      app.map.canBeMade = true;
      await tester.tap(tryAgain);
      await tester.pumpAndSettle();
      expect(notice, findsNothing);
      expect(app.map.areas, 2);
      expect(app.map.style, isNotNull);
      await app.stop();
    });

    testWidgets('settings without a map have none until they bring one', (
      tester,
    ) async {
      final wanted = Wanted();
      late final AppMap? answer;
      final app = await openMap(
        tester,
        wanted,
        before: (app) {
          answer = app.server.map;
          app.server.map = null;
        },
      );
      expect(notice, findsOneWidget);
      expect(find.text(mapCredit), findsOneWidget);
      expect(app.map.areas, 0);
      wanted.controller.show(const MapView.place(there));
      await tester.pump();

      app.server.map = answer;
      await tester.tap(tryAgain);
      await tester.pumpAndSettle();
      expect(notice, findsNothing);
      expect(app.map.camera!.place, same(there));
      await app.stop();
    });

    testWidgets('every state has the credit in both languages', (tester) async {
      for (final language in AppLanguage.values) {
        final app = await openMap(
          tester,
          Wanted(),
          language: language,
          before: (app) => app.map.isReachable = false,
        );
        final words = switch (language) {
          AppLanguage.arabic => 'تعذّر عرض الخريطة',
          AppLanguage.english => 'The map cannot be shown',
        };

        void expectCredit() {
          expect(find.text(mapCredit).hitTestable(), findsOneWidget);
          expect(
            Directionality.of(tester.element(find.byType(TaxiMap))),
            language.textDirection,
          );
        }

        expectCredit();
        await tester.pump(MapKeeper.patience);
        expect(find.text(words), findsOneWidget);
        expectCredit();
        app.map
          ..isReachable = true
          ..arrive();
        await tester.pumpAndSettle();
        expect(find.text(words), findsNothing);
        expectCredit();
        await app.stop();
      }
    });

    testWidgets('a map that is gone says nothing more', (tester) async {
      final wanted = Wanted();
      final app = await openMap(tester, wanted);
      final rests = wanted.rests.length;
      await app.stop();

      app.map
        ..restOver(there)
        ..fail();
      expect(wanted.rests, hasLength(rests));
    });
  });
}
