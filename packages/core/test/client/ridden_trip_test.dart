import 'dart:convert';

import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

/// A trip with a driver through each of its states, its places, its codes, its fare and its rating, through the
/// client and against the played server (AC-25-t).
void main() {
  const pickup = GeoPoint(lat: 33.486291, lng: 36.247816);
  const destination = GeoPoint(lat: 33.509418, lng: 36.287953);
  const seenAt = GeoPoint(lat: 33.481357, lng: 36.243179);
  const further = GeoPoint(lat: 33.483926, lng: 36.245731);

  late PlayedPhone phone;
  late PlayedTrips trips;
  late TaxiCore core;
  late List<RealtimeEvent> heard;
  late PlayedTrip trip;

  void play(void Function(FakeAsync time) test) => inOwnTime((time) {
    phone = PlayedPhone(AppKind.rider)..server.name = 'Layla';
    trips = phone.server.trips;
    core = signIn(time, phone)..comeToFront();
    heard = [];
    core.events.listen(heard.add);
    time.elapse(Duration.zero);
    trip = trips.add(
      trips.types.first,
      pickup: pickup,
      destination: destination,
    );
    test(time);
    core.close();
  });

  TripAnswer read(FakeAsync time) =>
      time.wait(core.client.getTrip(id: trip.id));

  void toCompleted({Money? received}) {
    trips
      ..accept(trip)
      ..arrive(trip)
      ..start(trip)
      ..end(trip)
      ..complete(trip, received: received);
  }

  Refusal refusalOf(FakeAsync time, Future<Object?> request) {
    Refusal? found;
    request.then<void>(
      (_) {},
      onError: (Object failure) => found = failure as Refusal,
    );
    time.elapse(Duration.zero);
    return found ?? fail('It was not refused');
  }

  Future<TripAnswer> rate(RateTripBody body) =>
      core.client.rateTrip(body, id: trip.id);

  test('each state has what the real server shows in it, and nothing else', () {
    play((time) {
      const always = {'vehicle', 'driver'};
      for (final (move, has) in [
        (() {}, <String>{}),
        (
          () => trips.accept(trip, at: seenAt),
          {...always, 'code', 'driverPlace'},
        ),
        (() => trips.giveBack(trip), <String>{}),
        (
          () => trips.accept(trip, driver: PlayedDriver.second, at: seenAt),
          {...always, 'code', 'driverPlace'},
        ),
        (() => trips.arrive(trip), {...always, 'code', 'driverPlace'}),
        (() => trips.start(trip), {...always, 'driverPlace'}),
        (() => trips.end(trip), {...always, 'finalFare'}),
        (
          () => trips.complete(trip),
          {
            ...always,
            'finalFare',
            'collectedCash',
            'invoiceNumber',
            'ratingOpenUntil',
          },
        ),
      ]) {
        move();
        final answer = read(time);
        final parts = answer.toJson();
        expect(
          {
            for (final part in const [
              'vehicle',
              'driver',
              'rider',
              'code',
              'codeEntry',
              'driverPlace',
              'finalFare',
              'collectedCash',
              'invoiceNumber',
              'rating',
              'ratingOpenUntil',
              'cancellation',
              'noShow',
            ])
              if (parts[part] != null) part,
          },
          has,
          reason: answer.state.name,
        );
        // The number is there while a driver has the trip, and no longer.
        final isHeld = has.contains('driver') && !has.contains('invoiceNumber');
        expect(answer.driver?.phone, isHeld ? trip.driver!.phone : null);
        expect(
          answer.driver?.averageRating,
          isHeld ? trip.driver!.average : null,
        );
      }
    });
  });

  test('a driver and a vehicle come in the language of the app', () {
    play((time) {
      trips.accept(trip);
      for (final (language, type, colour) in [
        (AppLanguage.arabic, 'كيا ريو', 'أبيض'),
        (AppLanguage.english, 'Kia Rio', 'White'),
      ]) {
        time.wait(core.account.chooseLanguage(language));
        final TripAnswer(:vehicle, :driver) = read(time);
        expect(
          (vehicle!.typeName, vehicle.colourName, vehicle.colour),
          (type, colour, VehicleColour.white),
        );
        expect((vehicle.plate, vehicle.mark), ('731-204', 'شريط أزرق'));
        expect((driver!.firstName, driver.averageRating), ('سامر', 4.8));
      }
    });
  });

  test('a new code has an event, and a second driver has another code', () {
    play((time) {
      trips.accept(trip);
      final first = read(time);
      heard.clear();
      trips.renewCode(trip);
      time.elapse(Duration.zero);
      final second = read(time);

      expect(heard.single.data, isA<TripCodeRenewed>());
      expect(heard.single.tripId, trip.id);
      expect(
        (heard.single.sequence, second.sequence),
        (first.sequence + 1, first.sequence + 1),
      );
      expect(second.state, TripState.accepted);

      trips
        ..giveBack(trip)
        ..accept(trip);
      final third = read(time);
      expect({first.code, second.code, third.code}, hasLength(3));
      expect(trips.secrets, containsAll([first.code, second.code, third.code]));

      trips.loseCode(trip);
      expect(read(time).code, isNull);
      trips.setCode(trip, '48213907');
      expect(read(time).code, '48213907');
    });
  });

  test(
    'a place comes as an event with its moment, while the driver is followed',
    () {
      play((time) {
        trips.accept(trip, at: seenAt);
        time.elapse(const Duration(seconds: 5));
        heard.clear();
        final moment = phone.server.now;
        trips.driveTo(trip, further, direction: 41.5);
        time.elapse(Duration.zero);

        final event = heard.single;
        final data = event.data as DriverLocationUpdated;
        expect((data.place.lat, data.place.lng), (further.lat, further.lng));
        expect((data.directionDegrees, data.at), (41.5, moment));
        expect(
          (event.tripId, event.sequence),
          (trip.id, moment.microsecondsSinceEpoch),
        );
        final sequence = read(time).sequence;
        expect(read(time).driverPlace!.at, moment);
        expect(read(time).driverPlace!.place.lat, further.lat);

        // One that was late on its way comes, and the answer keeps the newest.
        trips.driveTo(
          trip,
          seenAt,
          at: moment.subtract(const Duration(seconds: 2)),
        );
        time.elapse(Duration.zero);
        expect(heard, hasLength(2));
        expect(read(time).driverPlace!.at, moment);
        expect(read(time).sequence, sequence);

        trips
          ..arrive(trip)
          ..start(trip)
          ..end(trip);
        time.elapse(Duration.zero);
        heard.clear();
        trips.driveTo(trip, seenAt);
        time.elapse(Duration.zero);
        expect(heard, isEmpty);
        expect(read(time).driverPlace, isNull);
        expect(
          trips.secrets,
          containsAll(['${seenAt.lat}', '${further.lng}', '+963955000731']),
        );
      });
    },
  );

  test('the parts of the final fare add up, and less cash leaves a rest', () {
    play((time) {
      toCompleted(
        received: const Money(amount: '25000.00', currency: 'SYP'),
      );
      final TripAnswer(:finalFare, :collectedCash, :invoiceNumber) = read(time);
      final FinalFareAnswer(
        :total,
        :flagFall,
        :distance,
        time: timePart,
        :minimum,
        :rounding,
      ) = finalFare!;
      final parts = [flagFall, distance, timePart, minimum, rounding];
      expect(
        [for (final part in parts) double.parse(part.amount)]
            .reduce((sum, part) => sum + part),
        double.parse(total.amount),
      );
      expect(
        (collectedCash!.received.amount, collectedCash.uncollected.amount),
        ('25000.00', '500.00'),
      );
      expect(invoiceNumber, isNotNull);
      expect(trips.open, isEmpty);
    });
  });

  test('a rating is stored once, and it makes no new version of the trip', () {
    play((time) {
      toCompleted();
      final before = read(time);
      expect(before.ratingOpenUntil, trip.ratingEndsAt);

      const body = RateTripBody(
        stars: 4,
        criteria: [
          CriterionMark(criterion: RatingCriterion.cleanVehicle, isGood: true),
          CriterionMark(criterion: RatingCriterion.punctuality, isGood: false),
        ],
        comment: '  سيارة   زمردة ',
      );
      final rated = time.wait(rate(body));
      expect(
        jsonEncode(rated.rating!.toJson()),
        jsonEncode({...body.toJson(), 'comment': 'سيارة زمردة'}),
      );
      expect((rated.ratingOpenUntil, rated.sequence), (null, before.sequence));
      expect(trips.secrets, contains('سيارة زمردة'));

      expect(
        refusalOf(time, rate(const RateTripBody(stars: 1))).code,
        ErrorCodes.alreadyRated,
      );
      expect(read(time).rating!.stars, 4);
    });
  });

  test('a rating whose answer was lost is stored', () {
    play((time) {
      toCompleted();
      phone.server.losesAnswerTo.add(Operations.rateTrip);
      Object? failure;
      rate(const RateTripBody(stars: 5))
          .then<void>((_) {}, onError: (Object found) => failure = found);
      time.elapse(Duration.zero);
      expect(failure, isA<NoAnswer>());
      phone.server.losesAnswerTo.clear();
      expect(
        refusalOf(time, rate(const RateTripBody(stars: 5))).code,
        ErrorCodes.alreadyRated,
      );
    });
  });

  test('a rating is refused as by the real server', () {
    play((time) {
      trips.accept(trip);
      expect(
        refusalOf(time, rate(const RateTripBody(stars: 5))).code,
        ErrorCodes.invalidTransition,
      );
      trips
        ..arrive(trip)
        ..start(trip)
        ..end(trip)
        ..complete(trip);
      const mark = CriterionMark(
        criterion: RatingCriterion.safeDriving,
        isGood: true,
      );
      final wrong = refusalOf(
        time,
        rate(
          RateTripBody(
            stars: 6,
            criteria: const [mark, mark],
            comment: 'ن' * 501,
          ),
        ),
      );
      expect(wrong.code, ErrorCodes.validationFailed);
      expect(
        {
          for (final MapEntry(:key, :value) in wrong.problem.errors!.entries)
            key: value.single.code,
        },
        {
          'stars': 'out_of_range',
          'criteria': 'malformed',
          'comment': 'out_of_range',
        },
      );

      time.elapse(trips.ratingWindow);
      expect(read(time).ratingOpenUntil, isNull);
      expect(
        refusalOf(time, rate(const RateTripBody(stars: 5))).code,
        ErrorCodes.ratingClosed,
      );
      expect(
        refusalOf(
          time,
          core.client.rateTrip(const RateTripBody(stars: 5), id: 'x'),
        ).code,
        ErrorCodes.notFound,
      );
    });
  });

  test('a cancellation asks for a text where its reason needs one', () {
    play((time) {
      Future<void> cancel(CancellationReason reason, [String? text]) =>
          core.client.cancelTrip(
            CancelTripBody(reason: reason, text: text),
            id: trip.id,
          );
      ProblemField at(String field, Future<void> request) {
        final refusal = refusalOf(time, request);
        expect(refusal.code, ErrorCodes.validationFailed);
        return refusal.problem.errors![field]!.single;
      }

      const other = CancellationReason.riderOther;
      expect(at('text', cancel(other)).code, 'required');
      expect(at('text', cancel(other, '  ')).code, 'required');
      expect(at('text', cancel(other, 'ن' * 201)).code, 'out_of_range');
      expect(
        at('reason', cancel(CancellationReason.driverOther, 'x')).code,
        'unknown_value',
      );
      expect(read(time).state, TripState.searching);

      time.wait(cancel(other, 'ن' * 200));
      expect(read(time).cancellation!.reason, other);
      expect(trips.secrets, contains('ن' * 200));
    });
  });
}
