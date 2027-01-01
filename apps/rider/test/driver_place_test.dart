import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_rider/screens/trip_screen.dart';

import 'played_rider_app.dart';

/// What an event means for the trip that the app follows, and the place of the driver (AC-25-f and AC-25-g).
void main() {
  const start = PlayedRiderApp.farAway;

  void expectAt(PlayedRiderApp app, GeoPoint place) {
    expect(app.vehicle!.place.lat, place.lat);
    expect(app.vehicle!.place.lng, place.lng);
  }

  testInBoth('twenty places make no reading', (app) async {
    final trip = await app.rideWith();
    final before = app.readings;
    for (var step = 1; step <= 20; step++) {
      await app.tester.pump(const Duration(seconds: 2));
      final place = PlayedRiderApp.beside(start, east: 15.0 * step);
      await app.drive(trip, place, direction: 90);
      expectAt(app, place);
    }
    expect(app.readings, before);
  });

  testInBoth('a change of the state and a new code make one reading each', (
    app,
  ) async {
    final trip = await app.rideWith();
    var before = app.readings;
    app.trips.renewCode(trip);
    await app.tester.pumpAndSettle();
    expect(app.readings, before + 1);
    before = app.readings;
    app.trips.arrive(trip);
    await app.tester.pumpAndSettle();
    expect(app.readings, before + 1);
  });

  testInBoth('a notification reads nothing', (app) async {
    final trip = await app.rideWith();
    final (trips, lists) = (
      app.readings,
      app.server.of(Operations.listCurrentTrips).length,
    );
    app.phone.channel.send(
      NotificationCreated(
        notificationId: '00000000-0000-4000-8000-000000000099',
        kind: 'trip_accepted_rider',
        tripId: trip.id,
      ).toJson(),
      type: 'NotificationCreated',
      tripId: trip.id,
    );
    await app.tester.pumpAndSettle();
    expect(app.readings, trips);
    expect(app.server.of(Operations.listCurrentTrips), hasLength(lists));
  });

  testInBoth('a place of another trip is not the one of this driver', (
    app,
  ) async {
    await app.rideWith();
    app.phone.channel.send(
      DriverLocationUpdated(
        place: PlayedRiderApp.nearby,
        directionDegrees: 10,
        at: app.server.now.add(const Duration(seconds: 1)),
      ).toJson(),
      type: 'DriverLocationUpdated',
      tripId: '00000000-0000-4000-8000-000000000098',
    );
    await app.tester.pumpAndSettle();
    expectAt(app, start);
  });

  testInBoth('the newest place counts, of a reading or of an event', (
    app,
  ) async {
    final trip = await app.rideWith();
    expectAt(app, start);
    await app.tester.pump(const Duration(seconds: 2));

    // A reading has a newer one than every event.
    final read = PlayedRiderApp.beside(start, east: 200);
    app.trips.driveTo(trip, read, isTold: false);
    app.trips.renewCode(trip);
    await app.tester.pumpAndSettle();
    expectAt(app, read);

    // An event has a newer one than the reading that comes after it.
    final old = trip.driverPlace!;
    await app.tester.pump(const Duration(seconds: 2));
    final told = PlayedRiderApp.beside(start, east: 400);
    await app.drive(trip, told);
    expectAt(app, told);
    app.server.instead[Operations.getTrip] = (request) => PlayedAnswer.json({
      ...trip.toAnswer(request.language!).toJson(),
      'driverPlace': old.toJson(),
    });
    final before = app.readings;
    app.trips.renewCode(trip);
    await app.tester.pumpAndSettle();
    expect(app.readings, before + 1);
    expectAt(app, told);

    // One that was late on its way.
    app.trips.driveTo(
      trip,
      PlayedRiderApp.beside(start, east: 300),
      at: app.server.now.subtract(const Duration(seconds: 1)),
    );
    await app.tester.pumpAndSettle();
    expectAt(app, told);
  });

  testInBoth('there is a place only while the rider may follow the driver', (
    app,
  ) async {
    final trip = await app.requestTrip();
    void send(GeoPoint place) => app.phone.channel.send(
      DriverLocationUpdated(
        place: place,
        directionDegrees: 10,
        at: app.server.now,
      ).toJson(),
      type: 'DriverLocationUpdated',
      tripId: trip.id,
    );
    send(PlayedRiderApp.nearby);
    await app.tester.pumpAndSettle();
    expect(app.vehicle, isNull);

    app.trips.accept(trip);
    await app.tester.pumpAndSettle();
    // The one of before the acceptance is not known.
    expect(app.vehicle, isNull);
    expect(find.text(app.texts.driverPlaceUnknown), findsOneWidget);
    for (final move in [(_) {}, app.trips.arrive, app.trips.start]) {
      move(trip);
      await app.drive(trip, PlayedRiderApp.nearby);
      expectAt(app, PlayedRiderApp.nearby);
      expect(find.text(app.texts.driverPlaceUnknown), findsNothing);
    }
    for (final move in [app.trips.end, app.trips.complete]) {
      move(trip);
      await app.tester.pumpAndSettle();
      send(PlayedRiderApp.onRoad);
      await app.tester.pumpAndSettle();
      expect(app.vehicle, isNull);
      expect(app.map.markers!.keys, unorderedEquals(['start', 'end']));
    }
  });

  testInBoth('the vehicle looks where the event says', (app) async {
    final trip = await app.rideWith();
    await app.tester.pump(const Duration(seconds: 2));
    await app.drive(
      trip,
      PlayedRiderApp.beside(start, east: 300),
      direction: 211.5,
    );
    expect(app.vehicle!.kind, MarkerKind.vehicle);
    expect(app.vehicle!.direction, 211.5);
  });

  testInBoth('without a direction the vehicle looks where it moved last', (
    app,
  ) async {
    final trip = await app.rideWith();
    // Nothing says where it looks.
    expect(app.vehicle!.kind, MarkerKind.place);
    Future<void> to({double north = 0, double east = 0}) async {
      await app.tester.pump(const Duration(seconds: 2));
      await app.drive(
        trip,
        PlayedRiderApp.beside(start, north: north, east: east),
      );
    }

    void expectLooks(double direction) {
      expect(app.vehicle!.kind, MarkerKind.vehicle);
      expect(app.vehicle!.direction, moreOrLessEquals(direction, epsilon: 1));
    }

    await to(east: 8);
    expect(app.vehicle!.kind, MarkerKind.place);
    // Short moves into one direction are a move too.
    await to(east: 16);
    expectLooks(90);
    await to(north: 7, east: 16);
    expectLooks(90);
    await to(north: 40, east: 16);
    expectLooks(0);
    await to(north: 40, east: -50);
    expectLooks(270);
    await to(north: -40, east: -50);
    expectLooks(180);
  });

  testInBoth('another driver begins without the place of the one before', (
    app,
  ) async {
    final trip = await app.rideWith();
    await app.tester.pump(const Duration(seconds: 2));
    await app.drive(trip, PlayedRiderApp.nearby, direction: 40);
    app.trips.giveBack(trip);
    await app.tester.pumpAndSettle();
    expect(app.vehicle, isNull);
    app.trips.accept(trip, driver: PlayedDriver.second);
    await app.tester.pumpAndSettle();
    expect(app.vehicle, isNull);
    await app.drive(trip, start);
    expectAt(app, start);
    expect(app.vehicle!.kind, MarkerKind.place);
  });

  testInBoth('a place that comes while the home is open is not lost', (
    app,
  ) async {
    final trip = await app.rideWith();
    await app.goBack();
    expect(find.byType(TripScreen), findsNothing);
    await app.drive(trip, PlayedRiderApp.nearby, direction: 75);
    final before = app.readings;
    await app.tap(app.texts.showTrip);
    expectAt(app, PlayedRiderApp.nearby);
    expect(app.vehicle!.direction, 75);
    // The same with another screen above it.
    await app.openCancellation();
    await app.drive(trip, PlayedRiderApp.onRoad, direction: 80);
    await app.tap(app.texts.keepTrip);
    expectAt(app, PlayedRiderApp.onRoad);
    expect(app.vehicle!.direction, 80);
    expect(app.readings, before);
  });

  testInBoth('without the channel each reading has the newest place', (
    app,
  ) async {
    final trip = await app.rideWith();
    app.phone.channel
      ..isReachable = false
      ..drop();
    await app.tester.pump(const Duration(seconds: 1));
    app.trips.driveTo(trip, PlayedRiderApp.nearby);
    await app.tester.pump(const Duration(seconds: 6));
    await app.tester.pumpAndSettle();
    expectAt(app, PlayedRiderApp.nearby);
    expect(find.text(app.texts.connectionLost), findsOneWidget);
  });

  testInBoth('the map follows the vehicle until the rider moves it', (
    app,
  ) async {
    final trip = await app.rideWith();
    Future<void> expectFollowed(GeoPoint place, GeoPoint next) async {
      await app.tester.pump(const Duration(seconds: 2));
      await app.drive(trip, place);
      final middle = MapView.whole([place, ...app.map.line!, next])
          .cameraFor(app.tester.view.physicalSize)
          .place;
      expect(app.map.camera!.place.lat, moreOrLessEquals(middle.lat));
      expect(app.map.camera!.place.lng, moreOrLessEquals(middle.lng));
    }

    await expectFollowed(PlayedRiderApp.nearby, PlayedMapApp.startPlace);
    final far = PlayedRiderApp.beside(start, north: 3000);
    await expectFollowed(far, PlayedMapApp.startPlace);

    const wanted = GeoPoint(lat: 33.47, lng: 36.21);
    app.map.restOver(wanted);
    await app.tester.pump(const Duration(seconds: 2));
    await app.drive(trip, PlayedRiderApp.nearby);
    expectAt(app, PlayedRiderApp.nearby);
    expect(app.map.camera!.place.lat, wanted.lat);

    // The ride has other points to look at.
    app.trips
      ..arrive(trip)
      ..start(trip);
    await app.tester.pump(const Duration(seconds: 16));
    await app.tester.pumpAndSettle();
    await expectFollowed(PlayedRiderApp.onRoad, PlayedRiderApp.cafe.place);
  });
}
