import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_rider/components/map_with_sheet.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_rider/screens/trip_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// The place of the trip: the wait for a driver (S-R-08), its two ends, and the words about a trip that has a
/// driver (AC-24-k to AC-24-p).
void main() {
  const start = PlayedMapApp.startPlace;
  final cafe = PlayedRiderApp.cafe.place;

  for (final language in AppLanguage.values) {
    group('in ${language.name}', () {
      late PlayedRiderApp app;
      late Texts texts;
      late PlayedTrips trips;
      late PlayedTrip trip;

      PlayedRiderApp play(WidgetTester tester) {
        app = PlayedRiderApp(tester);
        preparePhone(app, language);
        trips = app.server.trips;
        return app;
      }

      /// Requests a trip and stands at its place.
      Future<void> open(WidgetTester tester) async {
        trip = await play(tester).requestTrip();
        texts = app.texts;
      }

      String timeOf(int seconds) =>
          texts.searchTime(timeText(Duration(seconds: seconds)));

      List<String> facts() => [
        texts.serviceType(
          PlayedRiderApp.isolated(trip.type.nameIn(language.code)),
        ),
        texts.estimatedFare(amountText(texts, trip.type.fare)),
        texts.tripNumber(DirectionOfText.leftToRight('${trip.number}')),
      ];

      int readings() => app.server.of(Operations.getTrip).length;

      testWidgets('the wait shows the trip and nothing of the search itself', (
        tester,
      ) async {
        await open(tester);
        expect(app.words, [
          ...app.words.where((text) => text.contains('©')),
          texts.tripSearching,
          timeOf(0),
          ...facts().take(2),
          texts.paymentInCash,
          facts().last,
          texts.cancelRequest,
        ]);
        expect(app.map.markers!['start']!.place.lat, start.lat);
        expect(app.map.markers!['end']!.place.lat, cafe.lat);
        expect(app.map.line, hasLength(3));
        final TaxiMap(:covered) = tester.widget(find.byType(TaxiMap));
        final visible = covered.deflateSize(
          tester.getSize(find.byType(TaxiMap)),
        );
        final whole = MapView.whole([start, ...app.map.line!, cafe])
            .cameraFor(visible);
        expect(app.map.camera!.place.lat, moreOrLessEquals(whole.place.lat));
        expect(
          app.map.camera!.zoom,
          moreOrLessEquals(whole.zoom!, epsilon: 0.5),
        );
        await app.stop();
      });

      for (final (name, ahead) in [
        ('right', Duration.zero),
        ('an hour behind', const Duration(hours: 1)),
        ('an hour ahead', const Duration(hours: -1)),
      ]) {
        testWidgets('the time of the search runs on a phone whose clock is '
            '$name', (tester) async {
          play(tester).server.clockAhead = ahead;
          trip = await app.requestTrip();
          texts = app.texts;
          // The header has whole seconds, so the time may be one second off.
          int shown() {
            for (var second = 0; second < 200; second++) {
              if (find.text(timeOf(second)).evaluate().isNotEmpty) {
                return second;
              }
            }
            fail('No time of the search is on the screen');
          }

          final first = shown();
          expect(first, lessThanOrEqualTo(1));
          for (var second = 1; second <= 70; second++) {
            await tester.pump(const Duration(seconds: 1));
            expect(shown(), first + second);
          }
          await app.stop();
        });
      }

      testWidgets('the sign of the search moves', (tester) async {
        await open(tester);
        List<IconData?> sign() => [
          for (final icon in tester.widgetList<Icon>(find.byType(Icon)))
            if (icon.icon == Icons.circle || icon.icon == Icons.circle_outlined)
              icon.icon,
        ];
        final before = sign();
        expect(before, hasLength(3));
        await tester.pump(const Duration(seconds: 1));
        expect(sign(), isNot(before));
        await app.stop();
      });

      testWidgets('an event changes the state', (tester) async {
        await open(tester);
        final before = readings();
        trips.accept(trip);
        await tester.pumpAndSettle();
        expect(find.text(texts.tripAccepted), findsOneWidget);
        expect(find.text(texts.tripSearching), findsNothing);
        expect(readings(), before + 1);
        await app.stop();
      });

      testWidgets('without the channel the app reads by itself, and says so', (
        tester,
      ) async {
        await open(tester);
        app.phone.channel
          ..isReachable = false
          ..drop();
        await tester.pump(const Duration(seconds: 6));
        await tester.pumpAndSettle();
        expect(find.text(texts.connectionLost), findsOneWidget);
        expect(find.text(texts.tripSearching), findsOneWidget);
        trips.accept(trip);
        // No longer than `cfg.app.poll_interval_s` (N-08).
        await tester.pump(const Duration(seconds: 5));
        await tester.pumpAndSettle();
        expect(find.text(texts.tripAccepted), findsOneWidget);
        app.phone.channel.isReachable = true;
        await tester.pump(const Duration(minutes: 1));
        await tester.pumpAndSettle();
        expect(find.text(texts.connectionLost), findsNothing);
        await app.stop();
      });

      testWidgets('a reading that failed leaves the trip as it was', (
        tester,
      ) async {
        await open(tester);
        app.server.isOnline = false;
        app.phone.channel
          ..isReachable = false
          ..drop();
        await tester.pump(const Duration(seconds: 20));
        await tester.pumpAndSettle();
        // One notice, and not two about the same.
        expect(find.text(texts.noConnection), findsOneWidget);
        expect(find.text(texts.connectionLost), findsNothing);
        expect(find.text(texts.tripSearching), findsOneWidget);
        expect(find.text(facts().last), findsOneWidget);
        app.server.isOnline = true;
        trips.accept(trip);
        await tester.pump(const Duration(seconds: 20));
        await tester.pumpAndSettle();
        expect(find.text(texts.noConnection), findsNothing);
        expect(find.text(texts.tripAccepted), findsOneWidget);
        await app.stop();
      });

      testWidgets('an older reading changes nothing', (tester) async {
        await open(tester);
        final old = trip.toAnswer(language.code);
        trips.accept(trip);
        await tester.pumpAndSettle();
        app.server.instead[Operations.getTrip] = (_) => PlayedAnswer.json(old);
        await app.leaveAndComeBack();
        await tester.pump(const Duration(seconds: 2));
        await tester.pumpAndSettle();
        expect(find.text(texts.tripAccepted), findsOneWidget);
        expect(find.text(texts.tripSearching), findsNothing);
        // Another language reads the trip from the beginning.
        final before = readings();
        final change = app.core.account.chooseLanguage(
          AppLanguage.values.firstWhere((other) => other != language),
        );
        await tester.pumpAndSettle();
        await change;
        texts = app.texts;
        expect(readings(), greaterThan(before));
        expect(find.text(texts.tripAccepted), findsOneWidget);
        expect(find.text(texts.tripSearching), findsNothing);
        await app.stop();
      });

      testWidgets('a hidden app that comes back shows the trip as it is', (
        tester,
      ) async {
        await open(tester);
        await app.leave();
        trips.accept(trip);
        await tester.pump(const Duration(minutes: 1));
        await app.comeBack();
        await tester.pump(const Duration(seconds: 2));
        await tester.pumpAndSettle();
        expect(find.text(texts.tripAccepted), findsOneWidget);
        await app.stop();
      });

      testWidgets('another language has its words, and the time goes on', (
        tester,
      ) async {
        await open(tester);
        await tester.pump(const Duration(seconds: 30));
        final other = language == AppLanguage.arabic
            ? AppLanguage.english
            : AppLanguage.arabic;
        final change = app.core.account.chooseLanguage(other);
        await tester.pumpAndSettle();
        await change;
        texts = app.texts;
        expect(
          find.text(
            texts.serviceType(
              PlayedRiderApp.isolated(trip.type.nameIn(other.code)),
            ),
          ),
          findsOneWidget,
        );
        expect(find.textContaining('0:3'), findsOneWidget);
        await app.stop();
      });

      testWidgets('a search after a driver gave the trip back says so', (
        tester,
      ) async {
        await open(tester);
        expect(find.text(texts.searchingAgain), findsNothing);
        await tester.pump(const Duration(seconds: 40));
        trips.accept(trip);
        await tester.pump(const Duration(seconds: 10));
        trips.giveBack(trip);
        await tester.pumpAndSettle();
        expect(find.text(texts.tripSearching), findsOneWidget);
        expect(find.text(texts.searchingAgain), findsOneWidget);
        expect(find.textContaining(RegExp(r' 0:0[01]$')), findsOneWidget);

        // The trip itself tells it, so the app knows it after a start too.
        await app.start();
        await app.tap(texts.showTrip);
        expect(find.text(texts.searchingAgain), findsOneWidget);
        await app.stop();
      });

      testWidgets('a first search is never told as a new one', (tester) async {
        for (final ahead in const [
          Duration.zero,
          Duration(hours: 1),
          Duration(hours: -1),
        ]) {
          play(tester).server.clockAhead = ahead;
          trip = await app.requestTrip();
          texts = app.texts;
          for (var i = 0; i < 4; i++) {
            expect(find.text(texts.tripSearching), findsOneWidget);
            expect(find.text(texts.searchingAgain), findsNothing);
            await tester.pump(const Duration(seconds: 50));
          }
          await app.start();
          await app.tap(texts.showTrip);
          expect(find.text(texts.searchingAgain), findsNothing);
          await app.stop();
        }
      });

      testWidgets('the question before a cancellation, with a no', (
        tester,
      ) async {
        await open(tester);
        await app.tap(texts.cancelRequest);
        expect(find.text(texts.cancelRequestText), findsOneWidget);
        await app.tap(texts.keepSearching);
        expect(app.server.of(Operations.cancelTrip), isEmpty);
        expect(find.text(texts.tripSearching), findsOneWidget);
        await app.stop();
      });

      Future<void> cancel(WidgetTester tester) async {
        await app.tap(texts.cancelRequest);
        await tester.tap(
          find.widgetWithText(FilledButton, texts.cancelRequest),
        );
        await tester.pumpAndSettle();
      }

      testWidgets('a cancellation leads home, with both points', (
        tester,
      ) async {
        await open(tester);
        final estimates = app.estimates;
        await cancel(tester);
        final request = app.server.of(Operations.cancelTrip).single;
        expect(request.uri.path, endsWith('/trips/${trip.id}/cancel'));
        expect(request.body, {'reason': 'rider_changed_mind'});
        expect(trip.state, TripState.cancelled);
        await app.rest();
        expect(find.byType(TripScreen), findsNothing);
        expect(find.byType(MainMapScreen), findsOneWidget);
        expect(find.text(texts.openTrip), findsNothing);
        expect(find.text(texts.lastTrip), findsNothing);
        expect(
          find.text(PlayedRiderApp.isolated(PlayedRiderApp.cafe.name)),
          findsOneWidget,
        );
        expect(
          find.text(PlayedRiderApp.isolated(PlayedRiderApp.street.name!)),
          findsOneWidget,
        );
        // A new estimate, and nothing that is requested by itself.
        expect(app.estimates, estimates + 1);
        expect(app.canRequest, isTrue);
        expect(app.server.of(Operations.requestTrip), hasLength(1));
        await app.stop();
      });

      testWidgets('a cancellation that came too late shows the trip as it is', (
        tester,
      ) async {
        await open(tester);
        app.server.instead[Operations.cancelTrip] = (request) {
          trips.accept(trip);
          return request.refuse(ErrorCodes.invalidTransition);
        };
        await cancel(tester);
        expect(find.byType(TripScreen), findsOneWidget);
        expect(find.text(texts.tripAccepted), findsOneWidget);
        expect(find.text(texts.cancelRequest), findsNothing);
        await app.stop();
      });

      testWidgets('without the channel the app reads the trip right after such '
          'a refusal', (tester) async {
        await open(tester);
        app.phone.channel
          ..isReachable = false
          ..drop();
        await tester.pumpAndSettle();
        app.server.instead[Operations.cancelTrip] = (request) {
          trips.accept(trip);
          return request.refuse(ErrorCodes.invalidTransition);
        };
        final before = readings();
        await cancel(tester);
        expect(readings(), before + 1);
        expect(find.text(texts.tripAccepted), findsOneWidget);
        await app.stop();
      });

      testWidgets('a driver who comes before the yes ends the cancellation', (
        tester,
      ) async {
        await open(tester);
        await app.tap(texts.cancelRequest);
        trips.accept(trip);
        await tester.pumpAndSettle();
        await tester.tap(
          find.widgetWithText(FilledButton, texts.cancelRequest),
        );
        await tester.pumpAndSettle();
        expect(app.server.of(Operations.cancelTrip), isEmpty);
        expect(find.text(texts.tripAccepted), findsOneWidget);
        await app.stop();
      });

      testWidgets('without an answer the trip stays as it was', (tester) async {
        await open(tester);
        app.server.isOnline = false;
        await cancel(tester);
        expect(find.byType(TripScreen), findsOneWidget);
        expect(find.text(texts.noConnection), findsOneWidget);
        expect(find.text(texts.tripSearching), findsOneWidget);
        expect(find.text(texts.tripCancelled), findsNothing);
        app.server.isOnline = true;
        await app.tap(texts.tryAgain);
        await app.rest();
        expect(trip.state, TripState.cancelled);
        expect(find.byType(MainMapScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('no driver found has a way to a new request', (tester) async {
        play(tester);
        await app.chooseBoth();
        texts = app.texts;
        await app.tap(
          PlayedRiderApp.isolated(trips.types[1].nameIn(language.code)),
        );
        await app.tap(texts.requestTrip);
        trip = trips.all.single;
        final names = app.server.of(Operations.findAddress).length;
        trips.endSearch(trip);
        await tester.pumpAndSettle();
        expect(find.text(texts.noDriverFound), findsOneWidget);
        expect(find.text(texts.tripSearching), findsNothing);
        expect(find.text(texts.cancelRequest), findsNothing);

        await app.tap(texts.requestAgain);
        await app.rest();
        expect(find.byType(MainMapScreen), findsOneWidget);
        // The memory has the names of both places.
        expect(app.server.of(Operations.findAddress), hasLength(names));
        expect(
          find.text(PlayedRiderApp.isolated(PlayedRiderApp.cafe.name)),
          findsOneWidget,
        );
        expect(
          tester
              .widget<RadioGroup<String>>(find.byType(RadioGroup<String>))
              .groupValue,
          trips.types[1].id,
        );
        expect(app.server.of(Operations.requestTrip), hasLength(1));
        await app.tap(texts.requestTrip);
        expect(trips.all, hasLength(2));
        expect(trips.all.last.type, trips.types[1]);
        expect(find.byType(TripScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('a new request after a start of the app, without the type of '
          'before', (tester) async {
        play(tester).knowPlaces();
        trip = app.keepTrip();
        await app.enter();
        texts = app.texts;
        await app.tap(texts.showTrip);
        trips.endSearch(trip);
        trips.types.removeAt(0);
        await tester.pumpAndSettle();
        await app.tap(texts.requestAgain);
        await app.rest();
        // The server names both places, as it names the point under a pin.
        expect(
          find.text(PlayedRiderApp.isolated(PlayedRiderApp.street.name!)),
          findsNWidgets(2),
        );
        expect(app.server.of(Operations.estimateFares).single.body, {
          'pickup': {'lat': start.lat, 'lng': start.lng},
          'dropoff': {'lat': cafe.lat, 'lng': cafe.lng},
        });
        expect(
          tester
              .widget<RadioGroup<String>>(find.byType(RadioGroup<String>))
              .groupValue,
          trips.types.first.id,
        );
        expect(app.server.of(Operations.requestTrip), isEmpty);
        await app.stop();
      });

      testWidgets('a new request after a start of the app selects the type of '
          'before', (tester) async {
        trip = play(tester).keepTrip(type: trips.types.last);
        await app.enter();
        texts = app.texts;
        await app.tap(texts.showTrip);
        trips.endSearch(trip);
        await tester.pumpAndSettle();
        await app.tap(texts.requestAgain);
        await app.rest();
        expect(
          tester
              .widget<RadioGroup<String>>(find.byType(RadioGroup<String>))
              .groupValue,
          trips.types.last.id,
        );
        await app.stop();
      });

      for (final way in ['the button', 'the sign', 'the phone']) {
        testWidgets('no driver found lets the trip go by $way', (tester) async {
          await open(tester);
          trips.endSearch(trip);
          await tester.pumpAndSettle();
          switch (way) {
            case 'the button':
              await app.tap(texts.backToMap);
            case 'the sign':
              await app.tapSign(
                MaterialLocalizations.of(
                  tester.element(find.byType(MapButton).first),
                ).backButtonTooltip,
              );
            case _:
              await app.goBack();
          }
          await app.rest();
          expect(find.byType(MainMapScreen), findsOneWidget);
          expect(find.text(texts.lastTrip), findsNothing);
          expect(app.canRequest, isTrue);
          await app.stop();
        });
      }

      /// What PLAN-25 builds, and nothing of it is here yet.
      void expectNothingOfTheDriver() {
        expect(find.text(texts.cancelRequest), findsNothing);
        expect(app.map.markers!.keys, unorderedEquals(['start', 'end']));
      }

      testWidgets('a trip that has a driver says its state', (tester) async {
        await open(tester);
        for (final (move, words) in [
          (trips.accept, texts.tripAccepted),
          (trips.arrive, texts.tripArrived),
          (trips.start, texts.tripInProgress),
          (trips.end, texts.tripAwaitingPayment),
        ]) {
          move(trip);
          await tester.pumpAndSettle();
          expect(app.words, [
            ...app.words.where((text) => text.contains('©')),
            words,
            ...facts(),
          ]);
          expect(find.byType(FilledButton), findsNothing);
          expect(find.byType(OutlinedButton), findsNothing);
          expectNothingOfTheDriver();
        }
        trips.complete(trip);
        await tester.pumpAndSettle();
        expect(app.words, [
          ...app.words.where((text) => text.contains('©')),
          texts.tripCompleted,
          texts.backToMap,
        ]);
        expectNothingOfTheDriver();
        await app.tap(texts.backToMap);
        await app.rest();
        expect(find.byType(MainMapScreen), findsOneWidget);
        expect(find.text(texts.lastTrip), findsNothing);
        await app.stop();
      });

      for (final (name, by) in [
        ('the administration', TripActorKind.staff),
        ('another phone of the rider', TripActorKind.rider),
      ]) {
        testWidgets('a trip that $name cancelled says so', (tester) async {
          await open(tester);
          trips.accept(trip);
          await tester.pumpAndSettle();
          by == TripActorKind.staff
              ? trips.cancelByStaff(trip)
              : trips.cancelElsewhere(trip);
          await tester.pumpAndSettle();
          expect(app.words, [
            ...app.words.where((text) => text.contains('©')),
            by == TripActorKind.staff
                ? texts.tripCancelledByStaff
                : texts.tripCancelled,
            texts.backToMap,
          ]);
          expectNothingOfTheDriver();
          await app.stop();
        });
      }
    });
  }
}
