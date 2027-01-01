import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// S-R-07 on the home: the service types with their estimated fares, the end of an estimate, and what stands in
/// its way (AC-24-c, AC-24-e to AC-24-h).
void main() {
  const start = PlayedMapApp.startPlace;
  const other = PlayedMapApp.endPlace;
  final cafe = PlayedRiderApp.cafe.place;

  const finalFare = 'الأجرة النهائية';

  /// No other word stands for the estimated fare (F-04/BR-9).
  const otherWords = [
    'تقديرية',
    'التكلفة',
    'الأجرة',
    'الثمن',
    'المتوقع',
    'price',
    'cost',
    'expected',
  ];

  for (final language in AppLanguage.values) {
    group('in ${language.name}', () {
      late PlayedRiderApp app;
      late Texts texts;

      Future<void> open(WidgetTester tester) async {
        app = PlayedRiderApp(tester);
        preparePhone(app, language);
        await app.chooseBoth();
        texts = app.texts;
      }

      String nameOf(PlayedServiceType type) =>
          PlayedRiderApp.isolated(type.nameIn(language.code));

      String fareOf(PlayedServiceType type) =>
          texts.estimatedFare(amountText(texts, type.fare));

      String selected(WidgetTester tester) => tester
          .widget<RadioGroup<String>>(find.byType(RadioGroup<String>))
          .groupValue!;

      /// Takes another destination with the pin.
      Future<void> moveDestination(
        WidgetTester tester, {
        GeoPoint to = other,
      }) async {
        final row = find.text(texts.destination);
        await tester.ensureVisible(row);
        // An answer may be on its way, and the sign of it never comes to rest.
        await app.wait();
        await tester.tap(row);
        await app.wait();
        await app.tap(texts.chooseOnMap);
        await app.movePinTo(to);
        await tester.tap(find.text(texts.takePoint));
        await app.wait();
      }

      void expectNoEstimate() {
        expect(app.canRequest, isFalse);
        expect(find.byType(RadioGroup<String>), findsNothing);
        expect(app.map.line, isEmpty);
        expect(app.map.markers!.keys, containsAll(['start', 'end']));
        expect(app.server.of(Operations.requestTrip), isEmpty);
      }

      testWidgets('the sheet shows what the rider can request', (tester) async {
        await open(tester);
        final asked = app.server.of(Operations.estimateFares).single;
        expect(asked.body, {
          'pickup': {'lat': start.lat, 'lng': start.lng},
          'dropoff': {'lat': cafe.lat, 'lng': cafe.lng},
        });
        final types = app.server.trips.types;
        final words = app.words;
        // The order of the answer, and the first one is selected.
        final places = [for (final type in types) words.indexOf(nameOf(type))];
        expect(places, isNot(contains(-1)));
        expect(places, [...places]..sort());
        expect(selected(tester), types.first.id);
        for (final type in types) {
          expect(words, contains(texts.passengers(type.capacity)));
          expect(words, contains(fareOf(type)));
        }
        expect(
          words,
          contains(
            texts.plannedRoute(
              distanceText(texts, app.server.route!.distanceMetres),
              durationText(texts, app.server.route!.durationSeconds),
            ),
          ),
        );
        expect(words, contains(texts.paymentInCash));
        expect(words, contains(texts.finalFareText));
        for (final word in otherWords) {
          for (final text in words) {
            // The final fare has a name of its own in the glossary (D-625).
            final rest = text.replaceAll(finalFare, '').toLowerCase();
            expect(rest, isNot(contains(word)));
          }
        }

        // The route between both markers.
        expect(app.map.line, hasLength(3));
        expect(app.map.markers!.keys, containsAll(['start', 'end']));
        expect(app.canRequest, isTrue);

        // The button has the amount of the selected type above it.
        expect(find.text(fareOf(types.first)), findsNWidgets(2));
        await app.tap(nameOf(types[1]));
        expect(selected(tester), types[1].id);
        expect(find.text(fareOf(types[1])), findsNWidgets(2));
        expect(find.text(fareOf(types.first)), findsOneWidget);
        expect(app.estimates, 1);
        await app.stop();
      });

      testWidgets('the button stays in sight on a small phone', (tester) async {
        tester.view
          ..physicalSize = const Size(360, 640)
          ..devicePixelRatio = 1;
        tester.platformDispatcher.textScaleFactorTestValue = 1.3;
        addTearDown(tester.view.reset);
        addTearDown(tester.platformDispatcher.clearAllTestValues);
        await open(tester);

        final button = find.byType(MainButton);
        final before = tester.getRect(button);
        expect(before.bottom, lessThanOrEqualTo(640));
        expect(app.map.covered.bottom, lessThanOrEqualTo(0.6 * 640));
        await tester.ensureVisible(find.text(texts.finalFareText));
        await tester.pumpAndSettle();
        expect(tester.getRect(button), before);
        expect(
          tester.getRect(find.text(texts.finalFareText)).bottom,
          lessThanOrEqualTo(before.top),
        );
        // A new notice is seen at once, wherever the sheet was.
        await tester.pump(const Duration(minutes: 6));
        await tester.pumpAndSettle();
        expect(
          tester.getRect(find.text(texts.estimateEnded)).top,
          greaterThan(640 - app.map.covered.bottom),
        );
        await app.stop();
      });

      testWidgets('only the answer for the points of now counts', (
        tester,
      ) async {
        await open(tester);
        final types = app.server.trips.types;
        final old = types.first;
        // The answer for these points is a slow one, and it has one type alone.
        types.removeRange(1, 3);
        app.server.delay = const Duration(minutes: 1);
        await moveDestination(tester);
        expectNoEstimate();
        app.server.delay = Duration.zero;
        types[0] = const PlayedServiceType(
          'a0000000-0000-4000-8000-000000000009',
          arabic: 'تجريبي جديد',
          english: 'Sample new',
          capacity: 2,
          fare: Money(amount: '900.00', currency: 'SYP'),
        );
        await moveDestination(tester, to: PlayedRiderApp.park.place);
        await tester.pumpAndSettle();
        final shown = types.single;
        expect(find.text(nameOf(shown)), findsOneWidget);
        // The slow answer comes now, and has the type of before.
        types[0] = old;
        await tester.pump(const Duration(minutes: 1));
        await tester.pumpAndSettle();
        expect(app.estimates, 3);
        expect(find.text(nameOf(shown)), findsOneWidget);
        expect(find.text(nameOf(old)), findsNothing);
        await app.stop();
      });

      testWidgets('the selected type stays while an answer has it', (
        tester,
      ) async {
        await open(tester);
        final types = app.server.trips.types;
        await app.tap(nameOf(types[1]));
        await moveDestination(tester);
        await tester.pumpAndSettle();
        expect(selected(tester), types[1].id);
        types.removeAt(1);
        await moveDestination(tester, to: PlayedRiderApp.park.place);
        await tester.pumpAndSettle();
        expect(selected(tester), types.first.id);
        expect(app.estimates, 3);
        await app.stop();
      });

      testWidgets('another language asks again', (tester) async {
        await open(tester);
        await app.tap(nameOf(app.server.trips.types[1]));
        await app.openProfile();
        await app.switchLanguage();
        await app.goBack();
        expect(app.estimates, 2);
        final now = app.core.language.value.code;
        expect(app.server.of(Operations.estimateFares).last.language, now);
        for (final type in app.server.trips.types) {
          expect(
            find.text(PlayedRiderApp.isolated(type.nameIn(now))),
            findsOneWidget,
          );
        }
        expect(selected(tester), app.server.trips.types[1].id);
        await app.stop();
      });

      for (final (name, ahead) in [
        ('right', Duration.zero),
        ('an hour behind', const Duration(hours: 1)),
        ('an hour ahead', const Duration(hours: -1)),
      ]) {
        testWidgets(
          'an estimate ends in time on a phone whose clock is $name',
          (tester) async {
            app = PlayedRiderApp(tester);
            preparePhone(app, language);
            app.server.clockAhead = ahead;
            await app.chooseBoth();
            texts = app.texts;
            final first = app.server.trips.types.first;
            await tester.pump(
              app.server.trips.lifeOfEstimate - const Duration(seconds: 5),
            );
            expect(app.canRequest, isTrue);
            expect(find.text(texts.estimateEnded), findsNothing);

            await tester.pump(const Duration(seconds: 7));
            await tester.pumpAndSettle();
            expect(find.text(texts.estimateEnded), findsOneWidget);
            expect(app.canRequest, isFalse);
            expect(find.text(fareOf(first)), findsNothing);
            // The app asks nothing by itself, and a tap on a type selects none.
            await tester.pump(const Duration(hours: 1));
            await tester.pumpAndSettle();
            expect(app.estimates, 1);
            expect(app.server.of(Operations.requestTrip), isEmpty);

            await app.tap(texts.newEstimate);
            expect(app.estimates, 2);
            expect(app.canRequest, isTrue);
            expect(find.text(fareOf(first)), findsNWidgets(2));
            expect(app.server.of(Operations.requestTrip), isEmpty);
            await app.stop();
          },
        );
      }

      testWidgets('the estimate after a change of the clock ends in time', (
        tester,
      ) async {
        await open(tester);
        app.server.clockAhead = const Duration(hours: -2);
        await moveDestination(tester);
        await tester.pump(
          app.server.trips.lifeOfEstimate - const Duration(seconds: 5),
        );
        expect(app.canRequest, isTrue);
        await tester.pump(const Duration(seconds: 7));
        await tester.pumpAndSettle();
        expect(find.text(texts.estimateEnded), findsOneWidget);
        expect(app.canRequest, isFalse);
        await app.stop();
      });

      testWidgets('outside the service area the pickup point has to move', (
        tester,
      ) async {
        app = PlayedRiderApp(tester);
        preparePhone(app, language);
        app.server.trips.isServed = (pickup) => pickup.lat != start.lat;
        await app.chooseBoth();
        texts = app.texts;
        final refusal = playedTexts[ErrorCodes.outsideServiceArea]!;
        expect(find.text(refusal.titleIn(language.code)), findsOneWidget);
        expect(find.text(refusal.detailIn(language.code)), findsOneWidget);
        expect(find.text(texts.otherPickupText), findsOneWidget);
        expect(find.text(texts.tryAgain), findsNothing);
        expectNoEstimate();

        await app.tap(texts.changePickup);
        await app.tap(texts.chooseOnMap);
        await app.movePinTo(other);
        await app.tap(texts.takePoint);
        await app.goBack();
        expect(app.estimates, 2);
        expect(app.canRequest, isTrue);
        await app.stop();
      });

      testWidgets('without a service type the pickup point has to move', (
        tester,
      ) async {
        app = PlayedRiderApp(tester);
        preparePhone(app, language);
        app.server.trips.types.clear();
        await app.chooseBoth();
        expect(find.text(app.texts.noServiceType), findsOneWidget);
        expect(find.text(app.texts.changePickup), findsOneWidget);
        expect(app.canRequest, isFalse);
        expect(find.byType(RadioGroup<String>), findsNothing);
        await app.stop();
      });

      testWidgets('without a road a point has to move', (tester) async {
        await open(tester);
        final route = app.server.route;
        app.server.route = null;
        await moveDestination(tester);
        await tester.pumpAndSettle();
        final refusal = playedTexts[ErrorCodes.routeNotFound]!;
        expect(find.text(refusal.titleIn(language.code)), findsOneWidget);
        expect(find.text(texts.otherPointText), findsOneWidget);
        expect(find.text(texts.tryAgain), findsNothing);
        expectNoEstimate();
        app.server.route = route;
        await moveDestination(tester, to: PlayedRiderApp.park.place);
        await tester.pumpAndSettle();
        expect(app.canRequest, isTrue);
        await app.stop();
      });

      testWidgets('two points that are too near say so', (tester) async {
        await open(tester);
        await moveDestination(tester, to: start);
        await tester.pumpAndSettle();
        expect(
          find.text(switch (language) {
            AppLanguage.arabic =>
              'يجب أن تبعد نقطة الوصول عن نقطة الانطلاق 50 متراً على الأقل.',
            AppLanguage.english => 'The destination must be at least 50 metres from the pickup point.',
          }),
          findsOneWidget,
        );
        expect(find.text(texts.otherPointText), findsOneWidget);
        expectNoEstimate();
        await app.stop();
      });

      testWidgets('a limit counts down, and nothing is asked before its end', (
        tester,
      ) async {
        await open(tester);
        app.server.trips.noEstimateUntil = app.server.now.add(
          const Duration(minutes: 3),
        );
        await moveDestination(tester);
        expect(find.textContaining('2:5'), findsOneWidget);
        expectNoEstimate();
        final asked = app.estimates;
        await tester.pump(const Duration(seconds: 60));
        await tester.pump();
        // Other points do not get around it, and the time goes on.
        await moveDestination(tester, to: PlayedRiderApp.park.place);
        await tester.pumpAndSettle();
        expect(app.estimates, asked);
        expect(find.textContaining('1:5'), findsOneWidget);
        expect(find.text(texts.tryAgain), findsNothing);
        await tester.pump(const Duration(minutes: 2));
        await tester.pumpAndSettle();
        expect(app.estimates, asked);
        await app.tap(texts.tryAgain);
        expect(app.estimates, asked + 1);
        expect(app.canRequest, isTrue);
        await app.stop();
      });

      testWidgets('a limit holds in another language too', (tester) async {
        await open(tester);
        app.server.trips.noEstimateUntil = app.server.now.add(
          const Duration(minutes: 3),
        );
        await moveDestination(tester);
        await tester.pumpAndSettle();
        final asked = app.estimates;
        await app.openProfile();
        await app.switchLanguage();
        await app.goBack();
        expect(app.estimates, asked);
        final earlier = playedTexts[ErrorCodes.rateLimited]!;
        expect(find.text(earlier.titleIn(language.code)), findsNothing);
        // The time went on meanwhile.
        expect(find.textContaining(RegExp(r' 2:\d\d$')), findsOneWidget);
        await tester.pump(const Duration(minutes: 3));
        await tester.pumpAndSettle();
        await app.tap(app.texts.tryAgain);
        expect(app.canRequest, isTrue);
        await app.stop();
      });

      testWidgets('a failure has its way to try again', (tester) async {
        await open(tester);
        final trips = app.server.trips;
        for (final (go, comeBack, words)
            in <(void Function(), void Function(), String)>[
              (
                () => trips.isRouteServiceAway = true,
                () => trips.isRouteServiceAway = false,
                playedTexts[ErrorCodes.temporarilyUnavailable]!.titleIn(
                  language.code,
                ),
              ),
              (
                () => app.server.isOnline = false,
                () => app.server.isOnline = true,
                texts.noConnection,
              ),
              (
                () =>
                    app.server.instead[Operations.estimateFares] = (request) =>
                        request.refuse('common.unexpected_error'),
                () => app.server.instead.clear(),
                playedTexts['common.unexpected_error']!.titleIn(language.code),
              ),
            ]) {
          go();
          await tester.pump(const Duration(minutes: 6));
          await app.tap(texts.newEstimate);
          expect(find.text(words), findsWidgets);
          expectNoEstimate();
          final asked = app.estimates;
          comeBack();
          await app.tap(texts.tryAgain);
          expect(app.estimates, asked + 1);
          expect(find.text(words), findsNothing);
          expect(app.canRequest, isTrue);
        }
        await app.stop();
      });
    });
  }

  testWidgets('the view of the route leaves the rider alone', (tester) async {
    final app = PlayedRiderApp(tester);
    preparePhone(app, AppLanguage.arabic);
    await app.chooseBoth();
    await app.rest();
    final TaxiMap(:covered) = tester.widget(find.byType(TaxiMap));
    final visible = covered.deflateSize(tester.getSize(find.byType(TaxiMap)));
    final whole = MapView.whole([start, ...app.map.line!, cafe]);
    expect(app.map.camera!.place.lat, whole.cameraFor(visible).place.lat);

    app.map.restOver(other);
    await tester.pump(const Duration(minutes: 6));
    await app.tap(app.texts.newEstimate);
    await app.rest();
    expect(app.map.camera!.place, same(other));
    await app.stop();
  });
}
