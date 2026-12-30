import 'dart:convert';
import 'dart:math';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

/// One whole trip through the code of the apps, with a rider and a driver of its own (PLAN-20 section
/// 3.15, AC-20-t), with a ride that is driven (PLAN-21 section 3.17, AC-21-t). `python tools/live_trial.py trip` starts the server and then this file, so nobody
/// has to run it by hand, and it switches the records of the trial off afterwards.
///
/// It prints what happened, without a phone number, a code, a place or a token, and it fails at the
/// first step that is not as expected.
void main() {
  const driverName = String.fromEnvironment('DRIVER_NAME');
  const riderName = 'ليلى حداد';
  const comment = 'سيارة نظيفة زمردة';
  // Two streets of a city that every build of the map has, and a driver around the corner.
  const pickup = GeoPoint(lat: 33.5138, lng: 36.2765);
  const dropoff = GeoPoint(lat: 33.5009, lng: 36.3012);
  const beside = GeoPoint(lat: 33.5141, lng: 36.2769);
  LiveServer.open();

  test('a whole trip', () async {
    final log = LinesOfLog();
    addTearDown(log.stop);
    final (rider, driver) = (_Person(AppKind.rider), _Person(AppKind.driver));
    await rider.start();
    await driver.start();
    final (riderPhone, driverPhone) = (
      _phone('0955000909'),
      _phone('0955000910'),
    );
    await LiveServer.ask(['add-driver', driverPhone.e164, driverName]);
    await rider.signIn(riderPhone);
    await finishRegistration(rider.core.account, riderName);
    await driver.signIn(driverPhone);
    final records = await LiveServer.ask([
      'trial-catalog',
      driverPhone.e164,
      '${pickup.lat}',
      '${pickup.lng}',
    ]);
    expect(records, contains('The fare rule counts from'));
    _say('both signed in, and the catalog has the records of the trial');

    expect((await driver.client.goOnline()).wish, DriverWish.online);
    await driver.sendPlace(beside);
    _say('the driver is online beside the pickup point');

    // A version of a fare rule starts with a full minute, so a new one needs a while.
    final waited = Stopwatch()..start();
    final estimate = await _waitFor(
      'an estimate of the service type of the trial',
      () async => (await rider.client.estimateFares(
        const EstimateFaresBody(pickup: pickup, dropoff: dropoff),
      )).items.where((item) => item.name == 'رحلة تجريبية').firstOrNull,
      pause: const Duration(seconds: 5),
      limit: const Duration(seconds: 90),
    );
    _say('an estimate after ${waited.elapsed.inSeconds} s');
    // The server forgets a driver who is silent for a minute.
    await driver.sendPlace(beside);
    final requested = await rider.client.requestTrip(
      RequestTripBody(
        estimateId: estimate.id,
        paymentMethod: PaymentMethod.cash,
      ),
      idempotencyKey: _key(),
    );
    final id = requested.id;
    expect(
      (requested.state, requested.estimatedFare.amount, requested.code),
      (TripState.searching, estimate.fare.amount, null),
    );

    final offer = await _waitFor(
      'an offer',
      () async => (await driver.client.getCurrentOffer()).offer,
    );
    expect(offer.estimatedFare.amount, estimate.fare.amount);
    final accepted = await driver.client.acceptOffer(
      id: offer.id,
      idempotencyKey: _key(),
    );
    expect(accepted.tripId, id);
    _say('the trip was requested, and the driver read the card and took it');

    // The rider has the code in the trip and in an SMS. The driver has neither.
    var ofRider = await rider.client.getTrip(id: id);
    final code = ofRider.code!;
    expect((ofRider.state, code.length), (TripState.accepted, 4));
    expect(
      (ofRider.driver!.firstName, ofRider.driver!.averageRating),
      ('سامر', null),
    );
    final message = await _waitFor(
      'the SMS of the code',
      () => LiveServer.messageFor(riderPhone, 'ntf.trip_code_rider'),
    );
    for (final part in [code, 'سامر', ofRider.vehicle!.plate]) {
      expect(message.contains(part), isTrue, reason: 'The SMS lacks a part');
    }
    var ofDriver = await driver.client.getTrip(id: id);
    expect(
      (ofDriver.code, ofDriver.codeEntry, ofDriver.rider!.firstName),
      (null, null, 'ليلى'),
    );
    _say(
      'the rider has the code in the trip and in an SMS, the driver has not',
    );

    await driver.sendPlace(beside);
    ofDriver = await driver.client.arriveAtPickup(id: id);
    expect(ofDriver.code, isNull);
    expect(
      (ofDriver.codeEntry!.length, ofDriver.codeEntry!.attemptsLeft),
      (4, 5),
    );
    final wrong = '${(int.parse(code[0]) + 1) % 10}${code.substring(1)}';
    final refusal = await _refusalOf(
      driver.client.startTrip(StartTripBody(code: wrong), id: id),
    );
    expect(
      (refusal.code, refusal.problem.attemptsLeft),
      ('trips.code_wrong', 4),
    );
    ofDriver = await driver.client.getTrip(id: id);
    expect(ofDriver.codeEntry!.attemptsLeft, 4);
    ofDriver = await driver.client.startTrip(StartTripBody(code: code), id: id);
    expect((ofDriver.state, ofDriver.codeEntry), (TripState.inProgress, null));
    ofRider = await rider.client.getTrip(id: id);
    expect((ofRider.state, ofRider.code), (TripState.inProgress, null));
    _say('a wrong code left four attempts, and the right one began the ride');

    // The ride, in real time along its planned line, with a place in every second.
    final line = DrivenLine(ofDriver.plannedRoute.line);
    final sinceStart = Stopwatch()..start();
    final driven = await driver.drive(line, seconds: 125);
    final pressedAt = DateTime.now().toUtc();
    final rode = sinceStart.elapsed.inSeconds;
    // The network was away for some seconds when the driver confirmed the end.
    await Future<void>.delayed(const Duration(seconds: 4));
    final took = Stopwatch()..start();
    ofDriver = await driver.client.endTrip(
      id: id,
      body: EndTripBody(pressedAt: pressedAt, sentAt: DateTime.now().toUtc()),
    );
    took.stop();
    final finalFare = ofDriver.finalFare!;
    expect(finalFare.distanceMethod, DistanceMethod.matched);
    expect(
      finalFare.distanceMetres,
      closeTo(line.metres, line.metres / 10),
      reason: 'The metres are not those of the line that was driven',
    );
    // The start is older than its answer, and the seconds of the network after the press do not count.
    expect(finalFare.durationSeconds, inInclusiveRange(rode - 1, rode + 2));
    final fare = finalFare.total;
    _say(
      'a ride of ${driven.length} places and $rode s ended with '
      '${finalFare.distanceMetres} m on the roads, for ${line.metres.round()} m '
      'of the line. The end took ${took.elapsedMilliseconds} ms',
    );
    ofDriver = await driver.client.confirmCashPayment(
      ConfirmCashBody(received: fare),
      id: id,
      idempotencyKey: _key(),
    );
    expect(ofDriver.state, TripState.completed);
    expect((ofDriver.rating, ofDriver.ratingOpenUntil), (null, null));

    final invoice = await rider.client.getInvoice(id: id);
    final parts = [
      invoice.flagFall,
      invoice.distance,
      invoice.time,
      invoice.minimum,
      invoice.rounding,
    ].map((part) => double.parse(part.amount));
    expect(
      parts.reduce((sum, part) => sum + part),
      closeTo(double.parse(invoice.total.amount), 0.001),
    );
    expect(
      (invoice.total.amount, invoice.received.amount),
      (fare.amount, fare.amount),
    );
    expect(
      (invoice.distanceMetres, invoice.durationSeconds),
      (finalFare.distanceMetres, finalFare.durationSeconds),
    );
    expect(
      (invoice.number, invoice.tripNumber, invoice.driverFirstName),
      (ofDriver.invoiceNumber, requested.number, 'سامر'),
    );
    expect(
      jsonEncode((await driver.client.getInvoice(id: id)).toJson()),
      jsonEncode(invoice.toJson()),
    );
    _say('the cash is confirmed, and both read an invoice whose parts add up');

    expect((await rider.client.getTrip(id: id)).ratingOpenUntil, isNotNull);
    expect((await rider.newest()).canBeRated, isTrue);
    ofRider = await rider.client.rateTrip(
      const RateTripBody(
        stars: 5,
        criteria: [
          CriterionMark(criterion: RatingCriterion.cleanVehicle, isGood: true),
        ],
        comment: comment,
      ),
      id: id,
    );
    expect(
      (ofRider.rating!.stars, ofRider.rating!.comment, ofRider.ratingOpenUntil),
      (5, comment, null),
    );
    final again = await _refusalOf(
      rider.client.rateTrip(const RateTripBody(stars: 1), id: id),
    );
    expect(again.code, 'trips.already_rated');
    expect((await driver.client.getTrip(id: id)).rating, isNull);
    final (past, drove) = (await rider.newest(), await driver.newest());
    expect((past.id, past.result), (id, TripResult.completed));
    expect((drove.id, drove.result), (id, TripResult.completed));
    expect((past.canBeRated, drove.canBeRated), (false, null));
    _say('the rider rated the trip once, and both have it in their history');

    expect((await driver.client.goOffline()).wish, DriverWish.offline);
    await driver.core.account.signOut();
    await rider.core.account.signOut();
    _say('the driver is offline');

    final lines = log.lines.join('\n');
    expect(lines, contains('taxi: ${Operations.rateTrip.id} '));
    final secrets = [
      ...[riderPhone.e164, driverPhone.e164, riderName, driverName, comment],
      ...[
        message,
        for (final place in [pickup, dropoff]) '${place.lat}',
        // A place with fewer decimals could be a number of something else.
        for (final place in driven)
          if ('${place.lat}'.length == 9) '${place.lat}',
      ],
      ...rider.tokens,
      ...driver.tokens,
    ];
    for (final secret in secrets) {
      expect(lines.contains(secret), isFalse, reason: 'A secret is in the log');
    }
    await LiveServer.ask(['search', ...secrets]);
    _say(
      'no name, no text, no place and no token in the log of the apps and of the server',
    );
  }, timeout: const Timeout(Duration(minutes: 8)));
}

/// An app with somebody at it.
final class _Person {
  _Person(AppKind app) {
    final secure = MemorySecureStore();
    secure.onWrite = (_, _) {
      if (secure.values[SecretKey.tokens] case final kept?) {
        final read = SessionTokens.fromJson(jsonDecode(kept));
        tokens.addAll([read.accessToken, read.refreshToken]);
      }
    };
    core = TaxiCore(
      app: app,
      version: const AppVersion(1, 0, 0),
      address: ServerAddress.read(LiveServer.url, isDebug: true),
      secure: secure,
      plain: MemoryPlainStore(),
    );
  }

  late final TaxiCore core;

  /// Every token that the app ever got.
  final tokens = <String>{};

  TaxiClient get client => core.client;

  Future<void> start() async {
    await core.load();
    addTearDown(core.close);
  }

  Future<void> signIn(PhoneNumber phone) async {
    await core.account.requestCode(phone);
    await core.account.verifyCode(phone, await LiveServer.codeFor(phone));
  }

  Future<void> sendPlace(GeoPoint place) =>
      _send([_pointAt(place, DateTime.now().toUtc())]);

  /// Drives along a line in so many seconds. The phone measures a place in every second, and sends
  /// what it has every five seconds. It never waits for an answer before it measures, as the driver
  /// app does: a slow network would give several places one moment, and the server takes them for a
  /// vehicle that is too fast. Every place has arrived when this ends.
  Future<List<GeoPoint>> drive(DrivenLine line, {required int seconds}) async {
    final places = <GeoPoint>[];
    final begun = DateTime.now().toUtc();
    var (waiting, sending) = (<LocationPointBody>[], Future<void>.value());
    for (var second = 1; second <= seconds; second++) {
      final measuredAt = begun.add(Duration(seconds: second));
      await Future<void>.delayed(measuredAt.difference(DateTime.now()));
      places.add(line.placeAfter((second - 1) / (seconds - 1)));
      waiting.add(_pointAt(places.last, measuredAt));
      if (waiting.length == 5 || second == seconds) {
        final batch = waiting;
        waiting = [];
        // One after the other, because the server judges a place by the one before it.
        sending = sending.then((_) => _send(batch));
      }
    }
    await sending;
    return places;
  }

  Future<void> _send(List<LocationPointBody> points) async {
    final received = await client.sendLocations(
      LocationBatchBody(sentAt: DateTime.now().toUtc(), points: points),
    );
    expect(
      (received.newPoints, received.refusedPoints),
      (points.length, 0),
      reason: 'The server did not take every place',
    );
  }

  static LocationPointBody _pointAt(GeoPoint place, DateTime measuredAt) =>
      LocationPointBody(
        measuredAt: measuredAt,
        place: place,
        accuracyMetres: 8,
        isMock: false,
      );

  Future<PastTripAnswer> newest() async =>
      (await client.listTrips(limit: 1)).items.single;
}

PhoneNumber _phone(String typed) => PhoneNumber.tryParse(
  LiveServer.number(typed),
  prefix: Settings.phonePrefix.fallback,
)!;

/// Asks again and again until there is something.
Future<T> _waitFor<T extends Object>(
  String what,
  Future<T?> Function() ask, {
  Duration pause = const Duration(seconds: 1),
  Duration limit = const Duration(seconds: 40),
}) async {
  final time = Stopwatch()..start();
  while (true) {
    if (await ask() case final found?) {
      return found;
    }
    if (time.elapsed > limit) {
      fail('There is not $what after ${time.elapsed.inSeconds} s');
    }
    await Future<void>.delayed(pause);
  }
}

Future<Refusal> _refusalOf(Future<Object?> asking) async {
  try {
    await asking;
  } on Refusal catch (refusal) {
    return refusal;
  }
  fail('The server did not refuse');
}

final _chance = Random.secure();

/// A new key of a request, in the form of a UUID.
String _key() {
  String part(int length) => [
    for (var digit = 0; digit < length; digit++)
      _chance.nextInt(16).toRadixString(16),
  ].join();
  return '${part(8)}-${part(4)}-4${part(3)}-a${part(3)}-${part(12)}';
}

// ignore: avoid_print, this is the output of a tool
void _say(String line) => print('trip: $line');
