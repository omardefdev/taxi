import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_driver_location/src/point_store.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';

import 'support.dart';

/// The queue never outlives its session, and the wish lives as long as it (AC-09-l).
void main() {
  group('the end of the session by the server', () {
    test('stops the sending and empties the queue', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.phone.hasNetwork = false;
        driver.drive(const Duration(minutes: 1));
        expect(driver.store.points, hasLength(12));

        driver.server.endSession();
        driver.phone.hasNetwork = true;
        time.elapse(const Duration(seconds: 30));

        expect(driver.core.session.value, isA<SignedOut>());
        _expectNothingLeft(driver);
        driver.close();
      });
    });

    test('also when another request learns of it', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.drive(const Duration(minutes: 1));
        driver.server.endSession();

        driver.core.client.getDriverProfile().ignore();
        driver.settle();

        _expectNothingLeft(driver);
        driver.close();
      });
    });
  });

  test('a blocked account stops the sending and empties the queue', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 1));
      driver.server.isBlocked = true;
      driver.phone.hasNetwork = true;
      time.elapse(const Duration(seconds: 30));

      expect(driver.core.session.value, isA<AccountBlocked>());
      _expectNothingLeft(driver);
      driver.close();
    });
  });

  group('a sign-out', () {
    test('sends once what waits, and then nothing is left', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        // The first try fails, so the points wait for the next one.
        driver.server.instead[Operations.sendLocations] = (request) =>
            PlayedAnswer.page(503, 'Busy');
        driver.drive(const Duration(minutes: 1));
        expect(driver.status.waiting, 12);
        driver.server.instead.clear();
        final access = driver.server.tokens!.access;

        time.wait<void>(driver.core.account.signOut());

        expect(driver.server.points, hasLength(12));
        final last = driver.server.of(Operations.sendLocations).last;
        expect(last.bearer, access);
        expect(driver.core.session.value, isA<SignedOut>());
        _expectNothingLeft(driver);
        driver.close();
      });
    });

    test('empties the queue without a connection too, after one try', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.phone.hasNetwork = false;
        driver.drive(const Duration(minutes: 1));
        driver.server.requests.clear();

        time.wait<void>(driver.core.account.signOut());

        expect(driver.batches, [12]);
        _expectNothingLeft(driver);
        driver.close();
      });
    });

    test('waits 5 seconds at most for a server that says nothing', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.phone.hasNetwork = false;
        driver.drive(const Duration(minutes: 1));
        time.elapse(const Duration(seconds: 1));
        driver.phone.hasNetwork = true;
        driver.server.delay = const Duration(seconds: 20);

        final leaving = driver.core.account.signOut();
        // A second tap changes nothing.
        expect(driver.core.account.signOut(), same(leaving));
        time.elapse(const Duration(milliseconds: 4900));
        expect(driver.core.session.value, isA<OpenSession>());
        // Nothing is recorded any more, although the session is still there.
        expect(driver.source.running, isNull);
        expect(driver.status.state, isA<SendingOff>());

        time.elapse(const Duration(milliseconds: 200));
        expect(driver.core.session.value, isA<SignedOut>());
        _expectNothingLeft(driver);
        time.elapse(const Duration(minutes: 1));
        _expectNothingLeft(driver);
        driver.close();
      });
    });
  });

  test('the next session begins with an empty queue and without a wish', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 1));
      time.wait<void>(driver.core.account.signOut());
      driver.phone.hasNetwork = true;

      driver.signIn();
      driver.drive(const Duration(minutes: 1));

      expect(driver.server.points, isEmpty);
      expect(driver.status.isWanted, isFalse);
      expect(driver.status.mode, SendingMode.outsideTrip);
      _expectNothingLeft(driver);

      time.wait<void>(driver.sending.switchOn());
      driver.drive(const Duration(minutes: 1));
      expect(driver.server.points, isNotEmpty);
      driver.close();
    });
  });

  test('a session that ended while the program was dead leaves nothing', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 1));
      driver.close();
      expect(driver.store.points, hasLength(12));
      // The tokens are gone, and the program ended before it could empty the queue.
      driver.phone.secure.values.remove(SecretKey.tokens);
      driver.phone.hasNetwork = true;

      driver
        ..open()
        ..signIn();
      time.elapse(const Duration(minutes: 1));

      expect(driver.server.points, isEmpty);
      _expectNothingLeft(driver);
      driver.close();
    });
  });

  test('a queue that cannot be emptied sends nothing until it is', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 1));
      driver.store.isBroken = true;
      time.wait<void>(driver.core.account.signOut());
      driver.phone.hasNetwork = true;

      driver.signIn();
      driver.store.isBroken = false;
      time.wait<void>(driver.sending.switchOn());
      driver.drive(const Duration(minutes: 1));

      expect(driver.arrived, isNotEmpty);
      expect(
        driver.arrived.every((at) => at.difference(start).inSeconds > 60),
        isTrue,
      );
      driver.close();
    });
  });

  test('a required update stops the sending and keeps the wish', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 1));
      driver.server.instead[Operations.sendLocations] = (request) =>
          request.refuse(ErrorCodes.appUpdateRequired, minimumVersion: '2.0.0');
      driver.server.minimumVersion = '2.0.0';
      driver.phone.hasNetwork = true;
      time.elapse(const Duration(seconds: 30));

      expect(driver.core.settings.value.isUpdateNeeded, isTrue);
      expect(driver.source.running, isNull);
      expect(driver.status.state, isA<SendingOff>());
      expect(driver.status.isWanted, isTrue);
      expect(driver.store.points, hasLength(12));
      final tries = driver.batches.length;
      driver.drive(const Duration(minutes: 5));
      expect(driver.batches, hasLength(tries));
      expect(driver.store.points, hasLength(12));
      driver.close();

      // The new version sends what waited, and goes on.
      driver.server.instead.clear();
      driver.phone.version = const AppVersion(2, 0, 0);
      driver.open();
      driver.drive(const Duration(minutes: 1));
      expect(driver.server.points, hasLength(24));
      expect(driver.status.state, isA<SendingOn>());
      driver.close();
    });
  });

  test('the wish, the mode and the queue are there after a new start', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 1));
      driver
        ..close()
        ..open();

      expect(driver.status.isWanted, isTrue);
      expect(driver.status.mode, SendingMode.inTrip);
      expect(driver.status.state, isA<SendingOn>());
      expect(driver.status.waiting, 12);

      driver.phone.hasNetwork = true;
      driver.drive(const Duration(minutes: 1));
      expect(driver.server.points, hasLength(24));

      time.wait<void>(driver.sending.switchOff());
      driver
        ..close()
        ..open();
      expect(driver.status.isWanted, isFalse);
      expect(driver.source.running, isNull);
      driver.close();
    });
  });

  test('a wish without a session is none', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..open();
      time.wait<void>(driver.sending.switchOn());
      driver.signIn();
      time.elapse(const Duration(minutes: 1));

      expect(driver.status.isWanted, isFalse);
      expect(driver.source.requests, isEmpty);
      driver.close();
    });
  });

  test('after the switch what waits goes once more, and the rest waits', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 1));
      driver.server.requests.clear();

      time.wait<void>(driver.sending.switchOff());
      expect(driver.batches, [12]);
      expect(driver.source.running, isNull);
      expect(driver.status.state, isA<SendingOff>());
      expect(driver.status.waiting, 12);

      driver.phone.hasNetwork = true;
      time.elapse(const Duration(hours: 1));
      expect(driver.server.points, isEmpty);

      time.wait<void>(driver.sending.switchOn());
      expect(driver.server.points, hasLength(12));
      expect(driver.store.words[StoredWord.wish], 'yes');
      driver.close();
    });
  });
}

void _expectNothingLeft(DriverPhone driver) {
  expect(driver.store.points, isEmpty);
  expect(driver.store.words, isEmpty);
  expect(driver.source.running, isNull);
  expect(driver.status.state, isA<SendingOff>());
  expect(driver.status.isWanted, isFalse);
  expect(driver.status.waiting, 0);
}
