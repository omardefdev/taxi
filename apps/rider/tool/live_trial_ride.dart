import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/open_trip.dart';

import 'rider_of_trial.dart';

/// A rider with a driver (PLAN-25 section 3.17, AC-25-u): one trip that the rider cancels for a reason, and one
/// whole trip with its ride, its payment and its rating. The rider is the state of the app itself, which the
/// screens watch, with a real core and without a screen. The driver is played through the core.
/// `python tools/live_trial.py ride` starts the server and then this file, so nobody has to run it by hand, and it
/// switches the records of the trial off afterwards.
///
/// It prints what happened, without a phone number, a code, a place, a name or a token, and it fails at the first
/// step that is not as expected.
void main() {
  const driverName = String.fromEnvironment('DRIVER_NAME');
  const riderName = 'ليلى حداد';
  const comment = 'تعليق زمردي';
  // Two streets of a city that every build of the map has, and a place from where a driver comes.
  const pickup = GeoPoint(lat: 33.5138, lng: 36.2765);
  const dropoff = GeoPoint(lat: 33.5009, lng: 36.3012);
  const around = GeoPoint(lat: 33.5158, lng: 36.2767);
  // About 50 kilometres an hour, with a place in every three seconds.
  const places = 9;
  const metres = 360.0;
  LiveServer.open();

  test('a cancellation with a driver, and a whole trip', () async {
    final log = LinesOfLog();
    addTearDown(log.stop);
    int requests(ApiOperation operation) => log.lines
        .where((line) => line.startsWith('taxi: ${operation.id} '))
        .length;
    final tokens = <String>{};
    final rider = await coreOfTrial(AppKind.rider, tokens, null);
    final driver = await coreOfTrial(AppKind.driver, tokens, null);
    final (riderPhone, driverPhone) = (
      phoneOfTrial('0955000913'),
      phoneOfTrial('0955000914'),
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
    await _endWhatIsOpen(rider, driver);
    _say('both signed in, and nothing is open');

    final app = RiderOfTrial(rider);
    final toPickup = DrivenLine(
      (await rider.client.findRoute(
        fromLat: around.lat,
        fromLng: around.lng,
        toLat: pickup.lat,
        toLng: pickup.lng,
      )).line,
    );
    final sent = [toPickup.placeAfter(1 - metres / toPickup.metres)];

    /// Another driver sees the trip of nobody, so the offer is the one of this trip.
    Future<TripAnswer> requestAndAccept() async {
      // The server forgets a driver who is silent for a minute.
      await sendPlace(driver, sent.last);
      expect(await app.request(), isTrue);
      late CurrentOfferAnswer current;
      await untilTrue(
        () async =>
            (current = await driver.client.getCurrentOffer()).offer != null,
      );
      final accepted = await driver.client.acceptOffer(
        id: current.offer!.id,
        idempotencyKey: newIdentifier(),
      );
      await until(() => app.trip!.state == TripState.accepted);
      expect(accepted.tripId, app.trip!.id);
      return app.trip!;
    }

    /// The driver drives along a line, up to a part of it. The app has each place from its event, and reads the trip
    /// for none.
    Future<void> drive(DrivenLine line, {required double upTo}) async {
      final readings = requests(Operations.getTrip);
      for (var step = 1; step <= places; step++) {
        final pause = Future<void>.delayed(const Duration(seconds: 3));
        final left = (places - step) * metres / places;
        sent.add(line.placeAfter(upTo - left / line.metres));
        await sendPlace(driver, sent.last);
        await until(
          () => switch (app.driverPlace) {
            final known? => isSamePoint(known.place, sent.last),
            null => false,
          },
          const Duration(seconds: 10),
        );
        await pause;
      }
      expect(app.driverPlace!.direction, isNotNull);
      expect(requests(Operations.getTrip), readings);
    }

    app.points
      ..setPickup(const PlaceOnMap(pickup))
      ..setDestination(const PlaceOnMap(dropoff));
    // A version of a fare rule starts with a full minute, so a new one needs a while.
    final waited = Stopwatch()..start();
    await app.estimateOfTrial();
    _say('an estimate after ${waited.elapsed.inSeconds} s');

    expect((await driver.client.goOnline()).wish, DriverWish.online);
    final first = await requestAndAccept();
    final firstCode = first.code!;
    expect(first.driver!.firstName, driverName.split(' ').first);
    expect(first.vehicle!.plate, isNotEmpty);
    expect(first.driver!.phone, driverPhone.e164);
    expect(
      (await driver.client.getTrip(id: first.id)).rider!.phone,
      riderPhone.e164,
    );
    _say('the app has the driver, the vehicle, a code and the right number');

    await until(() => app.driverWay != null);
    final way = app.driverWay!;
    final asked = requests(Operations.findRoute);
    waited.reset();
    await drive(toPickup, upTo: 1);
    await until(() => !identical(app.driverWay, way));
    final questions = requests(Operations.findRoute) - asked;
    expect(questions, inInclusiveRange(1, waited.elapsed.inSeconds ~/ 15 + 1));
    _say(
      '$places places came without a reading, with $questions new '
      'route${questions == 1 ? '' : 's'} in ${waited.elapsed.inSeconds} s',
    );

    expect(await app.cancel(CancellationReason.riderDriverLate), isTrue);
    expect((app.trip, app.driverPlace, app.driverWay), (null, null, null));
    for (final person in [rider, driver]) {
      final TripAnswer(:state, :cancellation, driver: other, rider: self) =
          await person.client.getTrip(id: first.id);
      expect(
        (state, cancellation!.cancelledBy),
        (TripState.cancelled, TripActorKind.rider),
      );
      expect((other?.phone, self?.phone), (null, null));
    }
    expect(
      (await rider.client.getTrip(id: first.id)).cancellation!.reason,
      CancellationReason.riderDriverLate,
    );
    _say('the rider cancelled with a reason, and neither has a number');

    // The points are as they were.
    await app.estimateOfTrial();
    final second = await requestAndAccept();
    expect(second.id, isNot(first.id));
    await driver.client.arriveAtPickup(id: second.id);
    await until(() => app.trip!.state == TripState.arrived);
    final code = app.trip!.code!;
    await driver.client.startTrip(StartTripBody(code: code), id: second.id);
    await until(() => app.trip!.state == TripState.inProgress);
    expect(app.trip!.code, isNull);
    expect(app.trip!.driver!.phone, driverPhone.e164);
    final planned = DrivenLine(second.plannedRoute.line);
    await drive(planned, upTo: metres / planned.metres);
    await until(() => app.driverWay != null);
    final now = DateTime.now().toUtc();
    await driver.client.endTrip(
      id: second.id,
      body: EndTripBody(pressedAt: now, sentAt: now),
    );
    await until(() => app.trip!.state == TripState.awaitingPayment);
    expect((app.driverPlace, app.driverWay), (null, null));
    expect(app.trip!.driver!.phone, driverPhone.e164);
    final FinalFareAnswer(
      :total,
      :flagFall,
      :distance,
      :time,
      :minimum,
      :rounding,
      :distanceMetres,
      :durationSeconds,
    ) = app.trip!.finalFare!;
    expect(
      [flagFall, distance, time, minimum, rounding]
          .map((part) => double.parse(part.amount))
          .reduce((sum, part) => sum + part),
      closeTo(double.parse(total.amount), 0.001),
    );
    _say(
      'the code of the app began a ride of $distanceMetres m in '
      '$durationSeconds s, and the parts of its fare add up',
    );

    await driver.client.confirmCashPayment(
      ConfirmCashBody(received: total),
      id: second.id,
      idempotencyKey: newIdentifier(),
    );
    await until(() => app.trip!.state == TripState.completed);
    final TripAnswer(:ratingOpenUntil, :invoiceNumber, :collectedCash) =
        app.trip!;
    expect(ratingOpenUntil, isNotNull);
    expect(invoiceNumber, isNotNull);
    expect(collectedCash!.received.amount, total.amount);
    expect(app.trip!.driver?.phone, isNull);
    expect((await driver.client.getTrip(id: second.id)).rider?.phone, isNull);
    await app.rate(
      const RateTripBody(
        stars: 4,
        criteria: [
          CriterionMark(criterion: RatingCriterion.punctuality, isGood: true),
        ],
        comment: comment,
      ),
    );
    expect(app.trip!.rating!.stars, 4);
    final refusal = await refusalOf(
      rider.client.rateTrip(const RateTripBody(stars: 1), id: second.id),
    );
    expect(refusal.code, ErrorCodes.alreadyRated);
    // The app asks no more than that, and shows the rating that counts.
    await app.rate(const RateTripBody(stars: 1));
    expect(app.trip!.rating!.stars, 4);
    expect((await driver.client.goOffline()).wish, DriverWish.offline);
    _say('the cash is confirmed, no number is left, and one rating counts');

    log.stop();
    final lines = log.lines.join('\n');
    final secrets = [
      ...[riderPhone.e164, driverPhone.e164, riderName, driverName, comment],
      for (final GeoPoint(:lat) in [pickup, dropoff, around]) '$lat',
      // A place with fewer decimals could be a number of something else.
      for (final GeoPoint(:lat) in sent)
        if ('$lat'.length == 9) '$lat',
      second.plannedRoute.line,
      ...tokens,
    ];
    expect(sent, hasLength(1 + 2 * places));
    for (final secret in [
      ...secrets,
      // The server may name a trip in its log. The app has no reason for it.
      ...[first.id, second.id],
    ]) {
      expect(lines.contains(secret), isFalse, reason: 'A secret is in the log');
    }
    for (final code in [firstCode, code]) {
      expect(hasCode(lines, code), isFalse, reason: 'A code is in the log');
    }
    await LiveServer.ask(['search', ...secrets]);
    await LiveServer.ask(['search-codes', firstCode, code]);
    _say('no log has a place, a code, a name, a number, a comment or a token');
  }, timeout: const Timeout(Duration(minutes: 8)));
}

/// What a run that failed has left open. A ride ends with its driver alone.
Future<void> _endWhatIsOpen(TaxiCore rider, TaxiCore driver) async {
  for (final trip in (await rider.client.listCurrentTrips()).items) {
    if (trip.canBeCancelled) {
      await rider.client.cancelTrip(
        const CancelTripBody(reason: CancellationReason.riderChangedMind),
        id: trip.id,
      );
      continue;
    }
    if (trip.state == TripState.inProgress) {
      final now = DateTime.now().toUtc();
      await driver.client.endTrip(
        id: trip.id,
        body: EndTripBody(pressedAt: now, sentAt: now),
      );
    }
    await driver.client.confirmCashPayment(
      ConfirmCashBody(
        received: (await driver.client.getTrip(id: trip.id)).finalFare!.total,
      ),
      id: trip.id,
      idempotencyKey: newIdentifier(),
    );
  }
  expect((await rider.client.listCurrentTrips()).items, isEmpty);
}

// ignore: avoid_print, this is the output of a tool
void _say(String line) => print('ride: $line');
