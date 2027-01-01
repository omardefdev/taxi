import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

/// The estimate, the request, the reading and the cancellation of a trip, through the client and against the
/// played server (AC-24-t).
void main() {
  const pickup = GeoPoint(lat: 33.486291, lng: 36.247816);
  const destination = GeoPoint(lat: 33.509418, lng: 36.287953);

  late PlayedPhone phone;
  late PlayedTrips trips;
  late TaxiCore core;
  late List<(String, TripState, int)> told;

  void play(void Function(FakeAsync time) test) => inOwnTime((time) {
    phone = PlayedPhone(AppKind.rider)..server.name = 'Layla';
    trips = phone.server.trips;
    core = signIn(time, phone)..comeToFront();
    told = [];
    core.events.listen((event) {
      if (event.data case TripStatusChanged(:final state)) {
        told.add((event.tripId!, state, event.sequence));
      }
    });
    time.elapse(Duration.zero);
    test(time);
    core.close();
  });

  Future<FareEstimates> estimate({
    GeoPoint from = pickup,
    GeoPoint to = destination,
  }) => core.client.estimateFares(EstimateFaresBody(pickup: from, dropoff: to));

  Future<TripAnswer> request(String estimateId, {String? key}) =>
      core.client.requestTrip(
        RequestTripBody(
          estimateId: estimateId,
          paymentMethod: PaymentMethod.cash,
        ),
        idempotencyKey: key ?? newIdentifier(),
      );

  Future<void> cancel(String id) => core.client.cancelTrip(
    const CancelTripBody(reason: CancellationReason.riderChangedMind),
    id: id,
  );

  Refusal refusalOf(FakeAsync time, Future<Object?> request) {
    Refusal? found;
    request.then<void>(
      (_) {},
      onError: (Object failure) => found = failure as Refusal,
    );
    time.elapse(Duration.zero);
    return found ?? fail('It was not refused');
  }

  TripAnswer open(FakeAsync time) =>
      time.wait(request(time.wait(estimate()).items.first.id));

  test('an estimate has the route and the types in their order', () {
    play((time) {
      phone.server.clockAhead = const Duration(hours: 1);
      final found = time.wait(estimate());

      expect(found.distanceMetres, phone.server.route!.distanceMetres);
      expect(found.durationSeconds, phone.server.route!.durationSeconds);
      expect(found.line, PlayedServer.sampleLine);
      expect(found.endsAt, phone.server.now.add(const Duration(minutes: 5)));
      expect(
        [for (final item in found.items) (item.serviceTypeId, item.name)],
        [for (final type in trips.types) (type.id, type.arabic)],
      );
      final body = EstimateFaresBody.fromJson(phone.server.requests.last.body);
      expect(
        (body.pickup.lat, body.dropoff.lng),
        (pickup.lat, destination.lng),
      );

      trips.types.clear();
      expect(time.wait(estimate()).items, isEmpty);
    });
  });

  test('an estimate is refused as by the real server', () {
    play((time) {
      final near = refusalOf(time, estimate(to: pickup));
      expect(near.code, ErrorCodes.validationFailed);
      expect(near.problem.errors!['dropoff']!.single.code, 'out_of_range');

      trips.noEstimateUntil = phone.server.now.add(const Duration(minutes: 2));
      final limited = refusalOf(time, estimate());
      expect(limited.code, ErrorCodes.rateLimited);
      expect(limited.retryAfter, const Duration(minutes: 2));
      time.elapse(const Duration(minutes: 2));

      trips.isServed = (_) => false;
      expect(refusalOf(time, estimate()).code, ErrorCodes.outsideServiceArea);
      trips
        ..isServed = ((_) => true)
        ..isRouteServiceAway = true;
      expect(
        refusalOf(time, estimate()).code,
        ErrorCodes.temporarilyUnavailable,
      );
      trips.isRouteServiceAway = false;
      phone.server.route = null;
      expect(refusalOf(time, estimate()).code, ErrorCodes.routeNotFound);
    });
  });

  test('the same key twice is one trip, and another one is refused', () {
    play((time) {
      final [first, second, _] = time.wait(estimate()).items;
      final key = newIdentifier();

      final trip = time.wait(request(first.id, key: key));
      final again = time.wait(request(first.id, key: key));

      expect(again.id, trip.id);
      expect(trips.all, hasLength(1));
      expect(trip.state, TripState.searching);
      expect(trip.moments.searchingAt, trip.moments.requestedAt);
      expect(trip.estimatedFare.amount, first.fare.amount);
      expect(trip.serviceType.id, first.serviceTypeId);
      expect(
        refusalOf(time, request(second.id)).code,
        ErrorCodes.activeTripExists,
      );
      expect(
        refusalOf(time, request(second.id, key: key)).code,
        'common.idempotency_key_reused',
      );
      expect(
        time.wait(core.client.listCurrentTrips()).items.single.id,
        trip.id,
      );
    });
  });

  test('a request is refused as by the real server, in its order', () {
    play((time) {
      final old = time.wait(estimate()).items.first.id;
      final trip = time.wait(request(old));
      time.wait(cancel(trip.id));
      expect(refusalOf(time, request(old)).code, ErrorCodes.estimateUsed);

      final next = time.wait(estimate()).items.first.id;
      trips.isServed = (_) => false;
      expect(
        refusalOf(time, request(next)).code,
        ErrorCodes.outsideServiceArea,
      );

      final type = trips.types.removeAt(0);
      expect(
        refusalOf(time, request(next)).code,
        ErrorCodes.serviceTypeUnavailable,
      );
      trips.types.insert(0, type);
      time.elapse(const Duration(minutes: 5));
      expect(refusalOf(time, request(next)).code, ErrorCodes.estimateExpired);
      expect(refusalOf(time, request('x')).code, ErrorCodes.notFound);

      trips.noRequestUntil = phone.server.now.add(const Duration(minutes: 30));
      final limited = refusalOf(time, request(next));
      expect(limited.code, ErrorCodes.rateLimited);
      expect(limited.retryAfter, const Duration(minutes: 30));
      expect(trips.all, hasLength(1));
    });
  });

  test('a request whose answer was lost made its trip', () {
    play((time) {
      final wanted = time.wait(estimate()).items.first.id;
      final key = newIdentifier();
      phone.server.losesAnswerTo.add(Operations.requestTrip);
      expectEnd(time, request(wanted, key: key), throwsA(isA<NoAnswer>()));
      expect(trips.all, hasLength(1));

      phone.server.losesAnswerTo.clear();
      expect(time.wait(request(wanted, key: key)).id, trips.all.single.id);
      expect(trips.all, hasLength(1));
    });
  });

  test('a trip goes through each state, and the channel tells each one', () {
    play((time) {
      final id = open(time).id;
      final trip = trips.all.single;
      TripAnswer read() => time.wait(core.client.getTrip(id: id));

      expect((read().state, read().sequence), (TripState.searching, 2));
      for (final (move, state) in [
        (trips.accept, TripState.accepted),
        (trips.giveBack, TripState.searching),
        (trips.accept, TripState.accepted),
        (trips.arrive, TripState.arrived),
        (trips.start, TripState.inProgress),
        (trips.end, TripState.awaitingPayment),
        (trips.complete, TripState.completed),
      ]) {
        time.elapse(const Duration(seconds: 20));
        move(trip);
        time.elapse(Duration.zero);
        final now = read();
        expect(now.state, state);
        expect(told.last, (id, state, now.sequence));
      }

      // The search began anew 40 seconds after the request, and the trip has it still.
      final TripMoments(:requestedAt, :searchingAt) = read().moments;
      expect(searchingAt!.difference(requestedAt), const Duration(seconds: 40));
      expect(
        [for (final (_, _, sequence) in told) sequence],
        [for (var sequence = 2; sequence <= 9; sequence++) sequence],
      );
      expect(time.wait(core.client.listCurrentTrips()).items, isEmpty);
    });
  });

  test('a cancellation, and the end of a search', () {
    play((time) {
      final first = open(time).id;
      time.wait(cancel(first));
      final cancelled = time.wait(core.client.getTrip(id: first));
      expect(cancelled.state, TripState.cancelled);
      expect(cancelled.cancellation!.cancelledBy, TripActorKind.rider);
      expect(
        cancelled.cancellation!.reason,
        CancellationReason.riderChangedMind,
      );
      expect(refusalOf(time, cancel(first)).code, ErrorCodes.invalidTransition);

      final second = open(time).id;
      trips.endSearch(trips.all.last);
      time.elapse(Duration.zero);
      expect(told.last, (second, TripState.noDriverFound, 3));
      expect(
        refusalOf(time, cancel(second)).code,
        ErrorCodes.invalidTransition,
      );

      final third = open(time).id;
      trips.cancelByStaff(trips.all.last);
      expect(
        time.wait(core.client.getTrip(id: third)).cancellation!.cancelledBy,
        TripActorKind.staff,
      );
      expect(refusalOf(time, cancel('x')).code, ErrorCodes.notFound);
      expect(
        refusalOf(time, core.client.getTrip(id: 'x')).code,
        ErrorCodes.notFound,
      );
    });
  });

  test('a trip that no step allows is a fault of the test', () {
    play((time) {
      open(time);
      expect(() => trips.arrive(trips.all.single), throwsStateError);
    });
  });
}

/// Fails when [request] does not end as [matcher] says.
void expectEnd(FakeAsync time, Future<Object?> request, Matcher matcher) {
  var isDone = false;
  expectLater(request, matcher).then((_) => isDone = true).ignore();
  time.elapse(Duration.zero);
  expect(isDone, isTrue);
}
