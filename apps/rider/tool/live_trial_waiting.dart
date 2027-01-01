import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/open_trip.dart';

import 'rider_of_trial.dart';

/// A rider requests a trip, waits, and cancels (PLAN-24 section 3.20, AC-24-v). The rider is the state
/// of the app itself, which the screens watch, with a real core and without a screen. The driver is
/// played through the core. `python tools/live_trial.py waiting` starts the server and then this file,
/// so nobody has to run it by hand, and it switches the records of the trial off afterwards.
///
/// It prints what happened, without a phone number, a code, a place or a token, and it fails at the
/// first step that is not as expected.
void main() {
  const driverName = String.fromEnvironment('DRIVER_NAME');
  const riderName = 'ليلى حداد';
  // Two streets of a city that every build of the map has, and a driver around the corner.
  const pickup = GeoPoint(lat: 33.5138, lng: 36.2765);
  const dropoff = GeoPoint(lat: 33.5009, lng: 36.3012);
  const beside = GeoPoint(lat: 33.5141, lng: 36.2769);
  LiveServer.open();

  test('a request, a wait and a cancellation', () async {
    final log = LinesOfLog();
    addTearDown(log.stop);
    final tokens = <String>{};
    final connection = LossyConnection();
    final rider = await coreOfTrial(AppKind.rider, tokens, connection);
    final driver = await coreOfTrial(AppKind.driver, tokens, null);
    final (riderPhone, driverPhone) = (
      phoneOfTrial('0955000911'),
      phoneOfTrial('0955000912'),
    );
    await LiveServer.ask(['add-driver', driverPhone.e164, driverName]);
    await signIn(rider, riderPhone);
    await finishRegistration(rider.account, riderName);
    await signIn(driver, driverPhone);
    final records = await LiveServer.ask([
      'trial-catalog',
      driverPhone.e164,
      '${pickup.lat}',
      '${pickup.lng}',
    ]);
    expect(records, contains('The fare rule counts from'));
    // What a run that failed has left open.
    for (final trip in (await rider.client.listCurrentTrips()).items) {
      await rider.client.cancelTrip(
        const CancelTripBody(reason: CancellationReason.riderChangedMind),
        id: trip.id,
      );
    }
    expect(rider.serverTime.value, isNot(ServerTime.unknown));
    _say('both signed in, and the app knows the time of the server');

    final app = RiderOfTrial(rider);
    app.points
      ..setPickup(const PlaceOnMap(pickup))
      ..setDestination(const PlaceOnMap(dropoff));
    // A version of a fare rule starts with a full minute, so a new one needs a while.
    final waited = Stopwatch()..start();
    await app.estimateOfTrial();
    _say('an estimate after ${waited.elapsed.inSeconds} s');

    // The server makes the trip, and its answer gets lost. The app is in the back, so no event tells
    // of it.
    rider.goToBack();
    connection.losesNext = Operations.requestTrip;
    expect(await app.request(), isFalse);
    expect(app.requestNow.failure, isA<NoAnswer>());
    final [lost] = (await rider.client.listCurrentTrips()).items;
    expect(app.trip, isNull);
    expect(await app.request(), isTrue);
    final [first, second] = connection.keys;
    expect(second, first);
    expect(app.trip!.id, lost.id);
    rider.comeToFront();
    final another = await rider.client.estimateFares(
      const EstimateFaresBody(pickup: pickup, dropoff: dropoff),
    );
    final refusal = await refusalOf(
      rider.client.requestTrip(
        RequestTripBody(
          estimateId: another.items.first.id,
          paymentMethod: PaymentMethod.cash,
        ),
        idempotencyKey: newIdentifier(),
      ),
    );
    expect(refusal.code, ErrorCodes.activeTripExists);
    final [open] = (await rider.client.listCurrentTrips()).items;
    expect(open.id, lost.id);
    expect(app.trip!.isSearching, isTrue);
    expect(app.trip!.isSearchingAgain, isFalse);
    _say('one trip after a lost answer and a new try, and no second one');

    // From here on the app hears of everything by itself.
    expect((await driver.client.goOnline()).wish, DriverWish.online);
    await sendPlace(driver, beside);
    late CurrentOfferAnswer current;
    await untilTrue(
      () async =>
          (current = await driver.client.getCurrentOffer()).offer != null,
    );
    await driver.client.acceptOffer(
      id: current.offer!.id,
      idempotencyKey: newIdentifier(),
    );
    await until(() => app.trip!.state == TripState.accepted);
    expect(app.trip!.isSearchingAgain, isFalse);
    await driver.client.cancelTrip(
      const CancelTripBody(reason: CancellationReason.driverVehicleProblem),
      id: open.id,
    );
    await driver.client.goOffline();
    await until(() => app.trip!.isSearching);
    expect(app.trip!.isSearchingAgain, isTrue);
    final running = rider.serverTime.value.now.difference(
      app.trip!.moments.searchingAt!,
    );
    expect(running.inSeconds.abs(), lessThan(10));
    _say('a driver took the trip and gave it back, and the search began anew');

    waited.reset();
    await until(
      () => app.trip!.state == TripState.noDriverFound,
      const Duration(minutes: LiveServer.isEnvironment ? 16 : 1),
    );
    expect((await rider.client.listCurrentTrips()).items, isEmpty);
    _say('the search ended after ${waited.elapsed.inSeconds} s');

    // As the button of the screen does it. It requests nothing by itself.
    final requests = connection.keys.length;
    app.requestAgain();
    expect(app.trip, isNull);
    await app.estimateOfTrial();
    expect(app.pointsNow.pickup!.point, pickup);
    expect(connection.keys, hasLength(requests));
    expect(await app.request(), isTrue);
    final last = app.trip!;
    expect(last.id, isNot(open.id));
    expect(last.isSearching, isTrue);
    expect(await app.cancel(CancellationReason.riderChangedMind), isTrue);
    expect(app.trip, isNull);
    final cancelled = await rider.client.getTrip(id: last.id);
    expect(
      (cancelled.state, cancelled.cancellation!.cancelledBy),
      (TripState.cancelled, TripActorKind.rider),
    );
    expect(cancelled.cancellation!.reason, CancellationReason.riderChangedMind);
    expect((await rider.client.listCurrentTrips()).items, isEmpty);
    _say('a new request, and its cancellation in the search');

    log.stop();
    final lines = log.lines.join('\n');
    final secrets = [
      ...[riderPhone.e164, driverPhone.e164, riderName, driverName],
      for (final GeoPoint(:lat) in [pickup, dropoff, beside]) '$lat',
      open.plannedRoute.line,
      ...tokens,
    ];
    for (final secret in [
      ...secrets,
      // The server may name a trip in its log. The app has no reason for it.
      ...[open.id, last.id, another.items.first.id, ...connection.keys],
    ]) {
      expect(lines.contains(secret), isFalse, reason: 'A secret is in the log');
    }
    await LiveServer.ask(['search', ...secrets]);
    _say('no log has a place, a name, a number or a token');
  }, timeout: const Timeout(Duration(minutes: 25)));
}

// ignore: avoid_print, this is the output of a tool
void _say(String line) => print('waiting: $line');
