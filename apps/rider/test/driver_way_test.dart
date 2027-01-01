import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_ui/taxi_ui.dart';

import 'played_rider_app.dart';

/// The arrival time, the time that is left and a lost signal (AC-25-l and AC-25-m).
void main() {
  const start = PlayedRiderApp.farAway;

  Future<void> pass(PlayedRiderApp app, int seconds) async {
    await app.tester.pump(Duration(seconds: seconds));
    await app.tester.pumpAndSettle();
  }

  /// The driver is so many metres further.
  Future<void> driveOn(PlayedRiderApp app, PlayedTrip trip, double metres) =>
      app.drive(trip, PlayedRiderApp.beside(start, east: metres));

  void expectAsked(PlayedRiderApp app, GeoPoint from, GeoPoint to) {
    final asked = app.server.of(Operations.findRoute).last.uri.queryParameters;
    expect(asked.values.map(double.parse), [
      from.lat,
      from.lng,
      to.lat,
      to.lng,
    ]);
  }

  /// A route of so many minutes.
  PlayedAnswer routeOf(int minutes) => PlayedAnswer.json(
    RouteFound(
      distanceMetres: 1000,
      durationSeconds: 60 * minutes,
      line: PlayedServer.sampleLine,
    ),
  );

  void expectNoTime(PlayedRiderApp app) {
    for (final words in [
      app.texts.arrivalTime(''),
      app.texts.timeToDestination(''),
    ]) {
      expect(PlayedRiderApp.withText(words.trim()), findsNothing);
    }
  }

  testInBoth('the first question comes with the first place', (app) async {
    await app.rideWith();
    expect(app.routes, 1);
    expectAsked(app, start, PlayedMapApp.startPlace);
    expect(
      find.text(app.texts.arrivalTime(app.texts.minutes(9))),
      findsOneWidget,
    );
  });

  testInBoth('a vehicle that drives makes one question in 15 seconds', (
    app,
  ) async {
    final asked = <DateTime>[];
    app.server.instead[Operations.findRoute] = (_) {
      asked.add(app.server.now);
      return routeOf(4);
    };
    final trip = await app.rideWith();
    for (var second = 1; second <= 60; second++) {
      await app.tester.pump(const Duration(seconds: 1));
      await driveOn(app, trip, 60.0 * second);
    }
    expect(asked.length, greaterThanOrEqualTo(4));
    for (var i = 1; i < asked.length; i++) {
      expect(
        asked[i].difference(asked[i - 1]),
        greaterThanOrEqualTo(const Duration(seconds: 15)),
      );
      expect(
        asked[i].difference(asked[i - 1]),
        lessThan(const Duration(seconds: 17)),
      );
    }
  });

  testInBoth('the pause is over without a new place', (app) async {
    final trip = await app.rideWith();
    await pass(app, 5);
    await driveOn(app, trip, 400);
    expect(app.routes, 1);
    await pass(app, 9);
    expect(app.routes, 1);
    await pass(app, 1);
    expect(app.routes, 2);
    expectAsked(
      app,
      PlayedRiderApp.beside(start, east: 400),
      PlayedMapApp.startPlace,
    );
  });

  testInBoth('a vehicle that stands makes no question', (app) async {
    final trip = await app.rideWith();
    for (var i = 1; i <= 30; i++) {
      await pass(app, 10);
      await driveOn(app, trip, i.isEven ? 0 : 45);
    }
    expect(app.routes, 1);
    await driveOn(app, trip, 55);
    expect(app.routes, 2);
  });

  testInBoth('at the pickup point nobody asks, and the ride has another aim', (
    app,
  ) async {
    final trip = await app.rideWith();
    await pass(app, 20);
    app.trips.arrive(trip);
    for (var i = 1; i <= 6; i++) {
      await pass(app, 10);
      await driveOn(app, trip, 200.0 * i);
      expectNoTime(app);
    }
    expect(app.routes, 1);
    app.server.instead[Operations.findRoute] = (_) => routeOf(12);
    app.trips.start(trip);
    await app.tester.pumpAndSettle();
    expect(app.routes, 2);
    expectAsked(
      app,
      PlayedRiderApp.beside(start, east: 1200),
      PlayedRiderApp.cafe.place,
    );
    expect(
      find.text(app.texts.timeToDestination(app.texts.minutes(12))),
      findsOneWidget,
    );
  });

  testInBoth('a hidden app asks nothing and reads nothing', (app) async {
    final trip = await app.rideWith();
    // A question is due as soon as the pause is over, and then nobody looks.
    await pass(app, 5);
    await driveOn(app, trip, 400);
    await app.leave();
    await pass(app, 20);
    final read = app.readings;
    app.trips.driveTo(trip, PlayedRiderApp.nearby);
    await pass(app, 5);
    expect(app.routes, 1);
    expect(app.readings, read);
    await app.comeBack();
    await pass(app, 2);
    expect(app.readings, greaterThan(read));
    expect(app.routes, 2);
    expectAsked(app, PlayedRiderApp.nearby, PlayedMapApp.startPlace);
  });

  testInBoth('only the place of the trip asks', (app) async {
    final trip = await app.rideWith();
    await app.goBack();
    await pass(app, 20);
    await driveOn(app, trip, 500);
    expect(app.routes, 1);
    await app.tap(app.texts.showTrip);
    expect(app.routes, 2);

    // Who comes back soon asks no sooner, and sees what is known.
    await app.goBack();
    await driveOn(app, trip, 1000);
    await app.tap(app.texts.showTrip);
    expect(app.routes, 2);
    expect(
      find.text(app.texts.arrivalTime(app.texts.minutes(9))),
      findsOneWidget,
    );

    await app.openCancellation();
    await pass(app, 20);
    await driveOn(app, trip, 1500);
    expect(app.routes, 2);
    await app.tap(app.texts.keepTrip);
    expect(app.routes, 3);
  });

  testInBoth('an answer for a place of before never shows', (app) async {
    app.server.instead[Operations.findRoute] = (request) => routeOf(
      request.uri.queryParameters['fromLng'] == '${start.lng}' ? 31 : 17,
    );
    final trip = await app.requestTrip();
    app.server.delay = const Duration(seconds: 20);
    app.trips.accept(trip, at: start);
    await pass(app, 21);
    // The trip was read, and the question for the way is out.
    expect(app.routes, 1);
    expectNoTime(app);
    await pass(app, 14);
    app.server.delay = Duration.zero;
    await driveOn(app, trip, 400);
    await pass(app, 1);
    expect(app.routes, 2);
    final shown = find.text(app.texts.arrivalTime(app.texts.minutes(17)));
    expect(shown, findsOneWidget);
    await pass(app, 10);
    expect(shown, findsOneWidget);
    expect(
      find.text(app.texts.arrivalTime(app.texts.minutes(31))),
      findsNothing,
    );
  });

  testInBoth('an answer for the state of before never shows', (app) async {
    final trip = await app.requestTrip();
    app.server.delay = const Duration(seconds: 10);
    app.trips.accept(trip, at: start);
    await pass(app, 11);
    expect(app.routes, 1);
    app.server.delay = Duration.zero;
    app.trips
      ..arrive(trip)
      ..start(trip);
    await pass(app, 12);
    expect(find.text(app.texts.tripInProgress), findsOneWidget);
    expect(app.routes, 1);
    expectNoTime(app);
  });

  for (final (name, code) in [
    ('a route that nobody finds', ErrorCodes.routeNotFound),
    ('a route service that is away', ErrorCodes.temporarilyUnavailable),
  ]) {
    testInBoth('$name leaves everything else as it is', (app) async {
      app.server.instead[Operations.findRoute] = (request) =>
          request.refuse(code);
      final trip = await app.rideWith();
      await pass(app, 3);
      expect(app.routes, greaterThanOrEqualTo(1));
      expectNoTime(app);
      expect(app.map.line, isEmpty);
      expect(find.byType(Notice), findsNothing);
      expect(app.vehicle, isNotNull);
      for (final button in [
        app.texts.callDriver,
        app.texts.cancelTrip,
        app.texts.help,
      ]) {
        expect(find.text(button), findsOneWidget);
      }
      app.trips
        ..arrive(trip)
        ..start(trip);
      await pass(app, 16);
      expectNoTime(app);
      expect(find.byType(Notice), findsNothing);
      // The planned line of the trip.
      expect(app.map.line, hasLength(3));

      // A later question can have an answer.
      app.server.instead.remove(Operations.findRoute);
      await app.drive(trip, PlayedRiderApp.onRoad);
      await pass(app, 15);
      expect(
        find.text(app.texts.timeToDestination(app.texts.minutes(9))),
        findsOneWidget,
      );
    });
  }

  testInBoth('a failure takes the time of before away', (app) async {
    final trip = await app.rideWith();
    app.server.instead[Operations.findRoute] = (request) =>
        request.refuse(ErrorCodes.routeNotFound);
    await pass(app, 15);
    await driveOn(app, trip, 400);
    expect(app.routes, 2);
    expectNoTime(app);
    expect(app.map.line, isEmpty);
  });

  for (final (name, ahead) in [
    ('right', Duration.zero),
    ('an hour behind', const Duration(hours: 1)),
    ('an hour ahead', const Duration(hours: -1)),
  ]) {
    testInBoth('a lost signal on a phone whose clock is $name', (app) async {
      app.server.clockAhead = ahead;
      final trip = await app.rideWith();
      await pass(app, 2);
      await driveOn(app, trip, 30);
      // The header has whole seconds, so the moment may be one second off.
      Finder since(int seconds) => find.text(
        app.texts.lastPlaceOfDriver(timeText(Duration(seconds: seconds))),
      );
      bool isSince(int seconds) => [
        for (final second in [seconds - 1, seconds, seconds + 1])
          ...since(second).evaluate(),
      ].isNotEmpty;

      await pass(app, 28);
      expect(find.text(app.texts.signalLost), findsNothing);
      final time = find.text(app.texts.arrivalTime(app.texts.minutes(9)));
      expect(time, findsOneWidget);
      await pass(app, 4);
      expect(find.text(app.texts.signalLost), findsOneWidget);
      expect(isSince(32), isTrue);
      expect(time, findsNothing);
      final vehicle = app.vehicle!.place;
      expect(vehicle.lng, PlayedRiderApp.beside(start, east: 30).lng);
      await pass(app, 60);
      expect(isSince(92), isTrue);
      expect(app.vehicle!.place.lng, vehicle.lng);
      for (final button in [
        app.texts.callDriver,
        app.texts.cancelTrip,
        app.texts.help,
      ]) {
        expect(find.text(button), findsOneWidget);
      }
      expect(app.routes, 1);

      await driveOn(app, trip, 900);
      expect(find.text(app.texts.signalLost), findsNothing);
      expect(app.routes, 2);
      expect(time, findsOneWidget);
    });
  }

  testInBoth('a place that is old when it comes asks for no way', (app) async {
    final trip = await app.requestTrip();
    await app.leave();
    app.trips.accept(trip, at: start);
    await pass(app, 50);
    await app.comeBack();
    await pass(app, 2);
    expect(find.text(app.texts.signalLost), findsOneWidget);
    expect(app.vehicle, isNotNull);
    await pass(app, 60);
    expect(app.routes, 0);
  });

  testInBoth('a question that is due waits for a lost signal', (app) async {
    app.server.settings[Settings.signalLostSeconds.key] = '10';
    final trip = await app.rideWith();
    await pass(app, 2);
    await driveOn(app, trip, 400);
    await pass(app, 11);
    expect(find.text(app.texts.signalLost), findsOneWidget);
    await pass(app, 20);
    expect(app.routes, 1);
    await driveOn(app, trip, 800);
    expect(app.routes, 2);
  });

  testInBoth('the setting of the server counts', (app) async {
    app.server.settings[Settings.signalLostSeconds.key] = '120';
    await app.rideWith();
    await pass(app, 115);
    expect(find.text(app.texts.signalLost), findsNothing);
    await pass(app, 10);
    expect(find.text(app.texts.signalLost), findsOneWidget);
  });

  testInBoth('without any place no signal is lost', (app) async {
    await app.rideWith(at: null);
    await pass(app, 90);
    expect(find.text(app.texts.signalLost), findsNothing);
    expect(find.text(app.texts.driverPlaceUnknown), findsOneWidget);
    expect(app.routes, 0);
  });

  testInBoth('the end of the ride ends a lost signal', (app) async {
    final trip = await app.rideTo(TripState.inProgress);
    await pass(app, 40);
    expect(find.text(app.texts.signalLost), findsOneWidget);
    app.trips.end(trip);
    await app.tester.pumpAndSettle();
    expect(find.text(app.texts.signalLost), findsNothing);
  });
}
