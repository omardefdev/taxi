import 'package:clock/clock.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';

import 'support.dart';

/// How the points reach the server: every row of the table of PLAN-09 section 3.8 (AC-09-k), and the
/// age of a point (AC-09-j).
void main() {
  test('a point goes at once, with everything that the phone measured', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      time.elapse(const Duration(seconds: 5));
      driver.source
        ..isMock = true
        ..measureNow();
      driver.settle();

      final body = LocationBatchBody.fromJson(
        driver.server.of(Operations.sendLocations).single.body,
      );
      expect(body.sentAt.isAtSameMomentAs(clock.now()), isTrue);
      expect(body.points.single.toJson(), {
        'measuredAt': '2027-01-10T09:00:05.000Z',
        'place': {'lat': 33.513807, 'lng': 36.276528},
        'accuracyMetres': 7,
        'speedMetresPerSecond': 10.0,
        'directionDegrees': 90.0,
        'isMock': true,
      });
      expect(driver.store.points, isEmpty);
      expect(driver.status.sent, 1);
      expect(driver.status.waiting, 0);
      driver.close();
    });
  });

  test('one batch follows the other, the oldest points first', () {
    inOwnTime((time) {
      final driver = DriverPhone(time);
      driver.server.settings[Settings.batchPoints.key] = '10';
      driver.sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 2));
      expect(driver.status.waiting, 24);
      driver.server.requests.clear();

      driver.phone.hasNetwork = true;
      time.elapse(const Duration(seconds: 30));

      expect(driver.batches, [10, 10, 4]);
      expect(driver.seconds, [for (var i = 1; i <= 24; i++) i * 5]);
      expect(driver.status.waiting, 0);
      driver.close();
    });
  });

  test('two batches are never on their way', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.server.delay = const Duration(seconds: 12);

      driver.drive(const Duration(minutes: 1));

      // The first one has one point, and each next one has what came in the meantime.
      expect(driver.batches.first, 1);
      expect(driver.batches.skip(1), everyElement(inInclusiveRange(2, 3)));
      expect(driver.batches.length, 5);

      driver.server.delay = Duration.zero;
      time.elapse(const Duration(seconds: 20));
      expect(driver.server.points, hasLength(12));
      driver.close();
    });
  });

  test('after 3 minutes without an answer all 36 points arrive once', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;

      driver.drive(const Duration(minutes: 3));
      expect(driver.status.recorded, 36);
      expect(driver.status.waiting, 36);
      expect(driver.server.points, isEmpty);

      driver.phone.hasNetwork = true;
      time.elapse(const Duration(seconds: 30));
      expect(driver.seconds, [for (var i = 1; i <= 36; i++) i * 5]);
      expect(driver.batches.last, 36);
      expect(driver.status.waiting, 0);
      expect(driver.status.sent, 36);
      driver.close();
    });
  });

  test('a batch whose answer was lost goes again, and nothing is twice', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      time.elapse(const Duration(seconds: 5));
      // The server keeps the points, and the answer does not come back.
      driver.server.instead[Operations.sendLocations] = (request) {
        for (final point in LocationBatchBody.fromJson(request.body).points) {
          driver.server.points[point.measuredAt] = point;
        }
        return PlayedAnswer.page(502, 'Bad gateway');
      };
      driver.source.measureNow();
      driver.settle();
      expect(driver.server.points, hasLength(1));
      expect(driver.status.waiting, 1);

      driver.server.instead.clear();
      time.elapse(const Duration(seconds: 2));
      expect(driver.server.points, hasLength(1));
      expect(driver.status.waiting, 0);
      driver.close();
    });
  });

  group('a failure of the server or of the network', () {
    test('is tried again with pauses that grow up to 30 seconds', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        final tries = <DateTime>[];
        driver.server.instead[Operations.sendLocations] = (request) {
          tries.add(clock.now());
          return PlayedAnswer.page(503, 'Busy');
        };

        driver.drive(const Duration(minutes: 10));

        final pauses = [
          for (var i = 1; i < tries.length; i++)
            tries[i].difference(tries[i - 1]).inMilliseconds / 1000,
        ];
        // A new point every 5 seconds does not shorten a pause.
        for (final (i, longest) in [1, 2, 4, 8, 16, 30, 30, 30].indexed) {
          expect(pauses[i], inInclusiveRange(longest / 2 - 0.01, longest));
        }
        expect(pauses.skip(5), everyElement(inInclusiveRange(14.9, 30)));
        expect(driver.status.refused, 0);

        driver.server.instead.clear();
        time.elapse(const Duration(seconds: 30));
        expect(driver.server.points, hasLength(120));

        // The next failure begins with a short pause again.
        tries.clear();
        driver.server.instead[Operations.sendLocations] = (request) {
          tries.add(clock.now());
          return PlayedAnswer.page(503, 'Busy');
        };
        driver.drive(const Duration(seconds: 10));
        expect(tries[1].difference(tries[0]).inMilliseconds, lessThan(1001));
        driver.close();
      });
    });
  });

  test('a limited batch waits for the time that the server says', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      final tries = <int>[];
      driver.server.instead[Operations.sendLocations] = (request) {
        tries.add(clock.now().difference(start).inSeconds);
        return request.refuse(
          ErrorCodes.rateLimited,
          retryAfter: const Duration(seconds: 47),
        );
      };

      driver.drive(const Duration(minutes: 2));

      expect(tries, [5, 52, 99]);
      expect(driver.status.waiting, 24);
      expect(driver.status.refused, 0);
      driver.close();
    });
  });

  test('an access token that ended is renewed, and the batch goes again', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.server.expireAccess();

      driver.drive(const Duration(seconds: 5));

      expect(driver.server.of(Operations.refreshTokens), hasLength(1));
      expect(driver.batches, [1, 1]);
      expect(driver.server.points, hasLength(1));
      expect(driver.status.state, isA<SendingOn>());
      driver.close();
    });
  });

  test('any other refusal keeps the points, is counted and tried again', () {
    inOwnTime((time) {
      final log = LinesOfLog();
      addTearDown(log.stop);
      final driver = DriverPhone(time)..sendFrom();
      driver.server.instead[Operations.sendLocations] = (request) =>
          request.refuse(ErrorCodes.validationFailed);

      driver.drive(const Duration(minutes: 1));

      expect(driver.status.waiting, 12);
      expect(driver.status.refused, inInclusiveRange(4, 8));
      expect(
        log.lines.where((line) => line.contains('locationsRefused')),
        hasLength(driver.status.refused),
      );

      driver.server.instead.clear();
      time.elapse(const Duration(seconds: 30));
      expect(driver.seconds, [for (var i = 1; i <= 12; i++) i * 5]);
      driver.close();
      log.stop();
    });
  });

  group('a point that waits longer than the setting says', () {
    test('is deleted and counted, and the younger ones arrive', () {
      inOwnTime((time) {
        final driver = DriverPhone(time);
        driver.server.settings[Settings.queueHours.key] = '1';
        driver.sendFrom();
        driver.phone.hasNetwork = false;

        driver.drive(const Duration(minutes: 90));
        expect(driver.status.recorded, 1080);

        driver.phone.hasNetwork = true;
        time.elapse(const Duration(seconds: 30));

        expect(driver.status.waiting, 0);
        expect(driver.status.dropped + driver.status.sent, 1080);
        expect(driver.status.dropped, inInclusiveRange(360, 366));
        expect(
          driver.arrived.first.difference(start).inMinutes,
          inInclusiveRange(30, 31),
        );
        driver.close();
      });
    });

    test('also goes while the sending is off', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.phone.hasNetwork = false;
        driver.drive(const Duration(minutes: 1));
        time.wait<void>(
          driver.sending.switchOff(),
          time: const Duration(seconds: 5),
        );
        expect(driver.store.points, hasLength(12));

        time.elapse(const Duration(hours: 25));
        driver.core
          ..goToBack()
          ..comeToFront();
        driver.settle();

        expect(driver.store.points, isEmpty);
        expect(driver.status.dropped, 12);
        driver.close();
      });
    });
  });

  test('a queue that fails stops nothing for ever', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.store.isBroken = true;
      driver.drive(const Duration(minutes: 1));
      expect(driver.status.recorded, 0);

      driver.store.isBroken = false;
      driver.drive(const Duration(minutes: 1));
      expect(driver.status.recorded, 12);
      expect(driver.server.points, hasLength(12));
      driver.close();
    });
  });
}
