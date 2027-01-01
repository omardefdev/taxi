import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_rider/screens/trip_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// The open trip that the app follows, and the home with the way to it (AC-24-q).
void main() {
  for (final language in AppLanguage.values) {
    group('in ${language.name}', () {
      late PlayedRiderApp app;
      late PlayedTrips trips;

      PlayedRiderApp play(WidgetTester tester) {
        app = PlayedRiderApp(tester);
        preparePhone(app, language);
        trips = app.server.trips;
        return app;
      }

      int asked() => app.server.of(Operations.listCurrentTrips).length;

      void expectLink(String title, String state) {
        expect(find.text(title), findsOneWidget);
        expect(find.text(state), findsOneWidget);
        expect(find.text(app.texts.showTrip), findsOneWidget);
        expect(find.byType(MapPin), findsNothing);
        expect(find.text(app.texts.pickupPoint), findsNothing);
        expect(find.text(app.texts.whereTo), findsNothing);
        expect(find.text(app.texts.requestTrip), findsNothing);
        expect(find.byTooltip(app.texts.profile), findsOneWidget);
        expect(find.byTooltip(app.texts.savedAddresses), findsOneWidget);
      }

      void expectHome() {
        expect(find.text(app.texts.openTrip), findsNothing);
        expect(find.text(app.texts.lastTrip), findsNothing);
        expect(find.byType(MapPin), findsOneWidget);
        expect(find.text(app.texts.whereTo), findsOneWidget);
      }

      testWidgets('a start with an open trip shows the way to it', (
        tester,
      ) async {
        await play(tester).enter();
        app.keepTrip();
        app.server.hold();
        await app.start();
        // The home waits for nothing.
        expectHome();
        await app.movePinTo(PlayedMapApp.startPlace);
        expect(find.text(app.texts.pointOnMap), findsNothing);
        app.server.letGo();
        await app.rest();
        expectLink(app.texts.openTrip, app.texts.tripSearching);
        // The app goes there by nobody's word but the rider's.
        expect(find.byType(TripScreen), findsNothing);
        await app.tap(app.texts.showTrip);
        expect(find.byType(TripScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('a start without one asks once', (tester) async {
        await play(tester).enter();
        await tester.pump(const Duration(minutes: 3));
        await tester.pumpAndSettle();
        expect(asked(), 1);
        expectHome();
        await app.start();
        expect(asked(), 2);
        await app.stop();
      });

      testWidgets('a channel that is back after a loss finds a trip', (
        tester,
      ) async {
        await play(tester).enter();
        app.phone.channel
          ..isReachable = false
          ..drop();
        await tester.pump(const Duration(seconds: 3));
        app.keepTrip();
        expect(asked(), 1);
        app.phone.channel.isReachable = true;
        await tester.pump(const Duration(minutes: 1));
        await app.rest();
        expect(asked(), 2);
        expectLink(app.texts.openTrip, app.texts.tripSearching);

        // While the app follows a trip the live value reads it, and nobody asks for the list.
        await app.leaveAndComeBack();
        await tester.pump(const Duration(seconds: 5));
        await app.rest();
        expect(asked(), 2);
        await app.stop();
      });

      testWidgets('an app that comes back to the front finds a trip', (
        tester,
      ) async {
        await play(tester).enter();
        await app.leave();
        app.keepTrip();
        await tester.pump(const Duration(minutes: 1));
        expect(asked(), 1);
        await app.comeBack();
        await tester.pump(const Duration(seconds: 5));
        await app.rest();
        expect(asked(), 2);
        expectLink(app.texts.openTrip, app.texts.tripSearching);
        await app.stop();
      });

      testWidgets('an event finds a trip that the app does not follow', (
        tester,
      ) async {
        await play(tester).enter();
        final trip = app.keepTrip();
        trips.accept(trip);
        await app.rest();
        expect(asked(), 2);
        expectLink(app.texts.openTrip, app.texts.tripAccepted);
        // An event for the trip that it follows asks for no list.
        trips.arrive(trip);
        await app.rest();
        expect(asked(), 2);
        expectLink(app.texts.openTrip, app.texts.tripArrived);
        await app.stop();
      });

      testWidgets('the link says each state, and an end that nobody saw', (
        tester,
      ) async {
        play(tester);
        final trip = app.keepTrip();
        await app.enter();
        final texts = app.texts;
        expectLink(texts.openTrip, texts.tripSearching);
        for (final (move, title, state) in [
          (trips.accept, texts.openTrip, texts.tripAccepted),
          (trips.giveBack, texts.openTrip, texts.tripSearching),
          (trips.accept, texts.openTrip, texts.tripAccepted),
          (trips.arrive, texts.openTrip, texts.tripArrived),
          (trips.start, texts.openTrip, texts.tripInProgress),
          (trips.end, texts.openTrip, texts.tripAwaitingPayment),
          (trips.complete, texts.lastTrip, texts.tripCompleted),
        ]) {
          move(trip);
          await app.rest();
          expectLink(title, state);
        }
        expect(asked(), 1);

        // The rider looks at the end, and then it is gone. Letting it go asks for another one.
        await app.tap(texts.showTrip);
        expect(find.text(texts.tripCompleted), findsOneWidget);
        await app.goBack();
        expectHome();
        expect(asked(), 2);
        await app.stop();
      });

      testWidgets('a search without a driver says so on the home too', (
        tester,
      ) async {
        play(tester);
        final trip = app.keepTrip();
        await app.enter();
        trips.endSearch(trip);
        await app.rest();
        expectLink(app.texts.lastTrip, app.texts.noDriverFound);
        await app.stop();
      });

      testWidgets('the home after a trip is the home of before', (
        tester,
      ) async {
        play(tester).knowPlaces();
        final trip = app.keepTrip();
        await app.enter();
        // The map works on, and sets no pickup point.
        final named = app.server.of(Operations.findAddress).length;
        await app.movePinTo(PlayedMapApp.endPlace);
        expect(app.server.of(Operations.findAddress), hasLength(named));
        trips.cancelByStaff(trip);
        await app.rest();
        await app.tap(app.texts.showTrip);
        await app.goBack();
        expectHome();
        // The pin stands where the map was, with its name.
        expect(app.map.camera!.place.lat, PlayedMapApp.endPlace.lat);
        expect(
          find.text(PlayedRiderApp.isolated(PlayedRiderApp.street.name!)),
          findsOneWidget,
        );
        await app.stop();
      });

      testWidgets('a newer trip takes the place of one that ended', (
        tester,
      ) async {
        play(tester);
        final first = app.keepTrip();
        await app.enter();
        await app.tap(app.texts.showTrip);
        trips.endSearch(first);
        await tester.pumpAndSettle();
        final second = app.keepTrip();
        trips.accept(second);
        await tester.pumpAndSettle();
        expect(find.byType(TripScreen), findsOneWidget);
        expect(find.text(app.texts.tripAccepted), findsOneWidget);
        expect(
          find.text(
            app.texts.tripNumber(
              DirectionOfText.leftToRight('${second.number}'),
            ),
          ),
          findsOneWidget,
        );
        await app.stop();
      });

      testWidgets('a list that cannot be read leaves the home as it is', (
        tester,
      ) async {
        play(tester).server.instead[Operations.listCurrentTrips] = (request) =>
            request.refuse('common.unexpected_error');
        await app.enter();
        expectHome();
        expect(find.byType(FailureNotice), findsNothing);
        await app.stop();
      });

      testWidgets('a sign-out leaves nothing of a trip', (tester) async {
        await play(tester).requestTrip();
        await app.goBack();
        await app.openProfile();
        await app.tap(app.texts.signOut);
        // Another rider signs in on the same phone.
        trips.all.clear();
        await app.signIn();
        await app.rest();
        expect(find.byType(MainMapScreen), findsOneWidget);
        expectHome();
        await app.stop();
      });
    });
  }
}
