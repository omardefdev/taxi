import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_rider/screens/trip_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// The request of a trip: one press, one key, one trip, and every refusal (AC-24-i, AC-24-j).
void main() {
  for (final language in AppLanguage.values) {
    group('in ${language.name}', () {
      late PlayedRiderApp app;
      late Texts texts;
      late PlayedTrips trips;

      Future<void> open(WidgetTester tester) async {
        app = PlayedRiderApp(tester);
        preparePhone(app, language);
        await app.chooseBoth();
        texts = app.texts;
        trips = app.server.trips;
      }

      List<PlayedRequest> requests() =>
          app.server.of(Operations.requestTrip).toList();

      String? keyOf(PlayedRequest request) =>
          request.headers['idempotency-key'];

      Future<void> select(WidgetTester tester, PlayedServiceType type) =>
          app.tap(PlayedRiderApp.isolated(type.nameIn(language.code)));

      (String, String) wordsOf(String code) => (
        playedTexts[code]!.titleIn(language.code),
        playedTexts[code]!.detailIn(language.code),
      );

      void expectWords(String code) {
        final (title, detail) = wordsOf(code);
        expect(find.text(title), findsOneWidget);
        expect(find.text(detail), findsOneWidget);
      }

      testWidgets('one press requests one trip, and shows it', (tester) async {
        await open(tester);
        await select(tester, trips.types[1]);
        expect(requests(), isEmpty);
        await app.tap(texts.requestTrip);

        final request = requests().single;
        final estimate =
            trips.secrets[1]; // The second estimate of the one answer.
        expect(request.body, {'estimateId': estimate, 'paymentMethod': 'Cash'});
        expect(
          keyOf(request),
          matches(
            RegExp(
              r'^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$',
            ),
          ),
        );
        expect(trips.all.single.type, trips.types[1]);
        expect(find.byType(TripScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('while it is on its way nothing else goes out', (
        tester,
      ) async {
        await open(tester);
        app.server.hold();
        await tester.tap(find.text(texts.requestTrip));
        await app.wait();
        expect(app.canRequest, isFalse);
        expect(find.text(texts.requestTrip), findsNothing);
        // A second press, another type, another point and a new beginning.
        await tester.tap(find.byType(MainButton), warnIfMissed: false);
        for (final target in [
          find.text(
            PlayedRiderApp.isolated(trips.types[1].nameIn(language.code)),
          ),
          find.text(texts.pickupPoint),
          find.text(texts.startOver),
        ]) {
          await tester.ensureVisible(target);
          await app.wait();
          await tester.tap(target, warnIfMissed: false);
          await app.wait();
        }
        expect(find.byType(MainMapScreen), findsOneWidget);
        expect(find.byTooltip(texts.clearPickup), findsNothing);
        expect(find.byTooltip(texts.clearDestination), findsNothing);
        expect(requests(), hasLength(1));
        app.server.letGo();
        await tester.pumpAndSettle();
        expect(requests(), hasLength(1));
        expect(trips.all.single.type, trips.types.first);
        expect(find.byType(TripScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('a try after no answer has the same key', (tester) async {
        await open(tester);
        app.server.isOnline = false;
        await app.tap(texts.requestTrip);
        expect(find.text(texts.noConnection), findsWidgets);
        expect(requests(), hasLength(1));
        expect(app.canRequest, isTrue);
        // The app tries nothing by itself.
        await tester.pump(const Duration(minutes: 1));
        await tester.pumpAndSettle();
        expect(requests(), hasLength(1));

        app.server.isOnline = true;
        await app.tap(texts.tryAgain);
        final [first, second] = requests();
        expect(keyOf(second), keyOf(first));
        expect(second.body, first.body);
        expect(trips.all, hasLength(1));
        expect(find.byType(TripScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('a request whose answer was lost shows its trip', (
        tester,
      ) async {
        await open(tester);
        // The channel is away too, so nothing else tells of the trip.
        app.phone.channel
          ..isReachable = false
          ..drop();
        app.server.losesAnswerTo.add(Operations.requestTrip);
        await app.tap(texts.requestTrip);
        expect(trips.all, hasLength(1));
        expect(find.byType(TripScreen), findsNothing);

        app.server.losesAnswerTo.clear();
        await app.tap(texts.requestTrip);
        final [first, second] = requests();
        expect(keyOf(second), keyOf(first));
        expect(trips.all, hasLength(1));
        expect(find.byType(TripScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('another choice after a failure has another key', (
        tester,
      ) async {
        await open(tester);
        app.server.isOnline = false;
        await app.tap(texts.requestTrip);
        app.server.isOnline = true;
        await select(tester, trips.types[2]);
        expect(find.text(texts.noConnection), findsNothing);
        await app.tap(texts.requestTrip);
        final [first, second] = requests();
        expect(keyOf(second), isNot(keyOf(first)));
        expect(second.body, isNot(first.body));
        expect(trips.all.single.type, trips.types[2]);
        await app.stop();
      });

      testWidgets('the way back to the first choice has another key too', (
        tester,
      ) async {
        await open(tester);
        app.server.isOnline = false;
        await app.tap(texts.requestTrip);
        app.server.isOnline = true;
        await select(tester, trips.types[2]);
        await select(tester, trips.types[0]);
        await app.tap(texts.requestTrip);
        final [first, second] = requests();
        expect(keyOf(second), isNot(keyOf(first)));
        expect(second.body, first.body);
        await app.stop();
      });

      for (final code in [
        ErrorCodes.estimateExpired,
        ErrorCodes.estimateUsed,
      ]) {
        testWidgets('after $code a new estimate waits for the rider', (
          tester,
        ) async {
          await open(tester);
          await select(tester, trips.types[1]);
          app.server.instead[Operations.requestTrip] = (request) =>
              request.refuse(code);
          await app.tap(texts.requestTrip);
          expect(app.estimates, 2);
          expect(find.text(texts.estimateIsNew), findsOneWidget);
          expect(find.text(texts.estimateIsNewText), findsOneWidget);
          await tester.pump(const Duration(minutes: 1));
          await tester.pumpAndSettle();
          expect(requests(), hasLength(1));
          expect(trips.all, isEmpty);

          app.server.instead.clear();
          await app.tap(texts.requestTrip);
          final [first, second] = requests();
          expect(keyOf(second), isNot(keyOf(first)));
          expect(trips.all.single.type, trips.types[1]);
          await app.stop();
        });
      }

      testWidgets('a type that is gone is gone from the list', (tester) async {
        await open(tester);
        final gone = trips.types.removeAt(0);
        await app.tap(texts.requestTrip);
        expectWords(ErrorCodes.serviceTypeUnavailable);
        expect(app.estimates, 2);
        expect(
          find.text(PlayedRiderApp.isolated(gone.nameIn(language.code))),
          findsNothing,
        );
        expect(requests(), hasLength(1));
        await app.tap(texts.requestTrip);
        expect(trips.all.single.type, trips.types.first);
        await app.stop();
      });

      testWidgets('a pickup point that is outside now has to move', (
        tester,
      ) async {
        await open(tester);
        trips.isServed = (_) => false;
        await app.tap(texts.requestTrip);
        expectWords(ErrorCodes.outsideServiceArea);
        expect(find.text(texts.changePickup), findsOneWidget);
        expect(app.canRequest, isFalse);
        expect(app.map.line, isEmpty);
        expect(app.estimates, 1);
        await app.stop();
      });

      testWidgets('an open trip is found, and the home leads to it', (
        tester,
      ) async {
        await open(tester);
        app.phone.channel
          ..isReachable = false
          ..drop();
        // Another phone of the rider has requested it.
        final trip = app.keepTrip();
        final asked = app.server.of(Operations.listCurrentTrips).length;
        await app.tap(texts.requestTrip);
        expect(
          app.server.of(Operations.listCurrentTrips),
          hasLength(asked + 1),
        );
        expect(trips.all.single, trip);
        // The home has the way. The rider goes it.
        expect(find.byType(TripScreen), findsNothing);
        expect(find.text(texts.openTrip), findsOneWidget);
        expect(find.text(texts.requestTrip), findsNothing);
        await app.tap(texts.showTrip);
        expect(find.byType(TripScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('an open trip that cannot be found keeps its refusal', (
        tester,
      ) async {
        await open(tester);
        app.phone.channel
          ..isReachable = false
          ..drop();
        app.keepTrip();
        app.server.instead[Operations.listCurrentTrips] = (request) =>
            request.refuse('common.unexpected_error');
        await app.tap(texts.requestTrip);
        expectWords(ErrorCodes.activeTripExists);
        app.server.instead.clear();
        await app.tap(texts.tryAgain);
        expect(find.text(texts.openTrip), findsOneWidget);
        expect(trips.all, hasLength(1));
        await app.stop();
      });

      testWidgets('the limit of an hour keeps the button off', (tester) async {
        await open(tester);
        trips.noRequestUntil = app.server.now.add(const Duration(minutes: 4));
        await app.tap(texts.requestTrip);
        expectWords(ErrorCodes.rateLimited);
        expect(find.textContaining(RegExp(r' (4:00|3:59)$')), findsOneWidget);
        expect(app.canRequest, isFalse);

        // Another choice does not get around it.
        await select(tester, trips.types[1]);
        expect(app.canRequest, isFalse);
        expectWords(ErrorCodes.rateLimited);
        await tester.pump(const Duration(minutes: 2));
        await tester.pumpAndSettle();
        expect(app.canRequest, isFalse);
        expect(find.textContaining(RegExp(r' 1:5\d$')), findsOneWidget);

        await tester.pump(const Duration(minutes: 2));
        await tester.pumpAndSettle();
        expect(find.text(wordsOf(ErrorCodes.rateLimited).$1), findsNothing);
        expect(app.canRequest, isTrue);
        expect(requests(), hasLength(1));
        await app.tap(texts.requestTrip);
        expect(trips.all.single.type, trips.types[1]);
        await app.stop();
      });

      testWidgets('another failure has its way to try again', (tester) async {
        await open(tester);
        app.server.instead[Operations.requestTrip] = (request) =>
            request.refuse('common.unexpected_error');
        await app.tap(texts.requestTrip);
        expectWords('common.unexpected_error');
        app.server.instead.clear();
        await app.tap(texts.tryAgain);
        final [first, second] = requests();
        expect(keyOf(second), keyOf(first));
        expect(find.byType(TripScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('nothing goes out with an estimate that has ended', (
        tester,
      ) async {
        await open(tester);
        app.server.isOnline = false;
        await app.tap(texts.requestTrip);
        app.server.isOnline = true;
        await tester.pump(const Duration(minutes: 6));
        await tester.pumpAndSettle();
        expect(find.text(texts.estimateEnded), findsOneWidget);
        expect(find.text(texts.tryAgain), findsNothing);
        expect(app.canRequest, isFalse);
        await tester.tap(find.text(texts.requestTrip), warnIfMissed: false);
        await tester.pumpAndSettle();
        expect(requests(), hasLength(1));
        await app.stop();
      });

      testWidgets('the event before the answer makes no second trip', (
        tester,
      ) async {
        await open(tester);
        trips.tellsFirst = true;
        await app.tap(texts.requestTrip);
        expect(find.byType(TripScreen), findsOneWidget);
        expect(requests(), hasLength(1));
        await app.goBack();
        expect(find.byType(MainMapScreen), findsOneWidget);
        expect(find.text(texts.openTrip), findsOneWidget);
        await app.stop();
      });

      testWidgets('a rider who went elsewhere meanwhile stays there', (
        tester,
      ) async {
        await open(tester);
        app.server.hold();
        await tester.tap(find.text(texts.requestTrip));
        await app.wait();
        await tester.tap(find.byTooltip(texts.savedAddresses));
        await app.wait();
        app.server.letGo();
        await tester.pumpAndSettle();
        expect(trips.all, hasLength(1));
        expect(find.byType(TripScreen), findsNothing);
        await app.goBack();
        expect(find.text(texts.openTrip), findsOneWidget);
        await app.stop();
      });
    });
  }
}
