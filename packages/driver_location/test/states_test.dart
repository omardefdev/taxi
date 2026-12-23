import 'package:clock/clock.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';

import 'support.dart';

/// When the sending is on, off or blocked (AC-09-m), and when the app asks the phone anew.
void main() {
  for (final block in LocationBlock.values) {
    test('${block.name} blocks the sending, and it begins by itself', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)
          ..open()
          ..signIn();
        driver.source.block = block;

        time
          ..wait<void>(driver.sending.setMode(SendingMode.inTrip))
          ..wait<void>(driver.sending.switchOn());
        expect(_blockOf(driver), block);
        driver.drive(const Duration(minutes: 1));
        expect(driver.source.requests, isEmpty);
        expect(driver.status.recorded, 0);

        time.wait<void>(driver.sending.openSettings());
        expect(driver.source.openedSettings, [block]);
        driver.core.goToBack();
        driver.source.block = null;
        driver.core.comeToFront();
        driver.settle();

        expect(driver.status.state, isA<SendingOn>());
        driver.drive(const Duration(minutes: 1));
        expect(driver.status.recorded, 12);
        driver.close();
      });
    });
  }

  group('the question of the phone', () {
    test('comes only when it is needed, and the yes starts the sending', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)
          ..open()
          ..signIn();
        driver.source.block = LocationBlock.permissionMissing;
        time.wait<void>(driver.sending.switchOn());

        time.wait<void>(driver.sending.askPermission());
        expect(driver.source.questions, 1);
        expect(driver.status.state, isA<SendingOn>());

        time.wait<void>(driver.sending.askPermission());
        expect(driver.source.questions, 1);
        driver.close();
      });
    });

    test('can be answered with the region alone, or with no', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)
          ..open()
          ..signIn();
        driver.source
          ..block = LocationBlock.permissionMissing
          ..answer = LocationBlock.onlyApproximate;
        time
          ..wait<void>(driver.sending.switchOn())
          ..wait<void>(driver.sending.askPermission());
        expect(_blockOf(driver), LocationBlock.onlyApproximate);

        driver.source.answer = LocationBlock.permissionMissing;
        time.wait<void>(driver.sending.askPermission());
        expect(_blockOf(driver), LocationBlock.permissionMissing);
        expect(driver.source.requests, isEmpty);
        driver.close();
      });
    });

    test('is not asked for a location that is switched off', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)
          ..open()
          ..signIn();
        driver.source.block = LocationBlock.switchedOff;
        time.wait<void>(driver.sending.askPermission());
        expect(driver.source.questions, 0);
        driver.close();
      });
    });
  });

  test('what waits is sent also while the sending is blocked', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 1));
      driver.source.switchLocation(isOn: false);
      driver.settle();
      expect(_blockOf(driver), LocationBlock.switchedOff);

      driver.phone.hasNetwork = true;
      time.elapse(const Duration(seconds: 30));

      expect(driver.server.points, hasLength(12));
      expect(_blockOf(driver), LocationBlock.switchedOff);
      driver.close();
    });
  });

  group('the location is switched off and on', () {
    test('in front: a new request begins', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.source
          ..comesBack = false
          ..switchLocation(isOn: false);
        driver.settle();
        expect(_blockOf(driver), LocationBlock.switchedOff);
        driver.drive(const Duration(minutes: 5));
        expect(driver.status.recorded, 0);
        expect(driver.source.requests, hasLength(1));

        driver.source.switchLocation(isOn: true);
        driver.settle();
        expect(driver.status.state, isA<SendingOn>());
        driver.drive(const Duration(minutes: 1));
        expect(driver.status.recorded, 12);
        expect(driver.source.requests, hasLength(2));
        driver.close();
      });
    });

    test('while the app is hidden: the request that lives again goes on', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.core.goToBack();
        driver.source.switchLocation(isOn: false);
        driver.settle();
        expect(_blockOf(driver), LocationBlock.switchedOff);
        expect(driver.source.running, isNotNull);

        driver.source.switchLocation(isOn: true);
        driver.drive(const Duration(minutes: 1));
        expect(driver.status.state, isA<SendingOn>());
        expect(driver.status.recorded, 12);
        expect(driver.source.requests, hasLength(1));
        driver.close();
      });
    });

    test('while the app is hidden: a dead request waits for the front', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.core.goToBack();
        driver.source
          ..comesBack = false
          ..switchLocation(isOn: false);
        driver.settle();
        driver.source.switchLocation(isOn: true);
        // The played source fails the test when a request begins while the app is hidden.
        driver.drive(const Duration(minutes: 10));
        expect(driver.status.recorded, 0);

        driver.core.comeToFront();
        driver.settle();
        driver.drive(const Duration(minutes: 1));
        expect(driver.status.state, isA<SendingOn>());
        expect(driver.status.recorded, 12);
        driver.close();
      });
    });
  });

  test('a permission that is taken away ends the request', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.core.goToBack();
      driver.source.block = LocationBlock.permissionMissing;
      driver.core.comeToFront();
      driver.settle();

      expect(_blockOf(driver), LocationBlock.permissionMissing);
      expect(driver.source.running, isNull);
      driver.close();
    });
  });

  test('a request never begins while the app is hidden', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)
        ..open()
        ..signIn();
      driver.core.goToBack();
      time.wait<void>(driver.sending.switchOn());
      driver.drive(const Duration(minutes: 5));
      expect(driver.source.requests, isEmpty);
      expect(driver.status.state, isA<SendingOff>());

      driver.core.comeToFront();
      driver.settle();
      expect(driver.source.running, isNotNull);
      expect(driver.status.state, isA<SendingOn>());
      driver.close();
    });
  });

  group('a request that brings nothing', () {
    test('is made anew after a growing time, until a location comes', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)
          ..open()
          ..signIn();
        driver.source.losesNext = true;
        time
          ..wait<void>(driver.sending.setMode(SendingMode.inTrip))
          ..wait<void>(driver.sending.switchOn())
          ..elapse(const Duration(minutes: 4));

        final requests = [
          for (final request in driver.source.requests)
            request.at.difference(start).inSeconds,
        ];
        expect(requests, [0, 10, 30, 70, 130, 190]);
        expect(
          driver.source.requests.where((request) => !request.isOver),
          hasLength(1),
        );

        driver.drive(const Duration(minutes: 5));
        expect(driver.source.requests, hasLength(6));
        expect(driver.status.recorded, 60);
        driver.close();
      });
    });

    test('waits for the front while the app is hidden', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.drive(const Duration(minutes: 1));
        driver.core.goToBack();
        time.elapse(const Duration(minutes: 10));
        expect(driver.source.requests, hasLength(1));

        driver.core.comeToFront();
        driver.settle();
        expect(driver.source.requests, hasLength(2));
        driver.close();
      });
    });

    test('and one that goes on by itself is left alone', () {
      inOwnTime((time) {
        final driver = DriverPhone(time)..sendFrom();
        driver.core.goToBack();
        time.elapse(const Duration(minutes: 10));
        driver.drive(const Duration(minutes: 1));

        driver.core.comeToFront();
        driver.settle();
        expect(driver.source.requests, hasLength(1));
        driver.close();
      });
    });
  });

  test('a new language changes the notification, in front', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      expect(driver.source.running!.notice.title, 'عنوان');

      time.wait<void>(driver.core.account.chooseLanguage(AppLanguage.english));
      expect(driver.source.requests, hasLength(2));
      expect(driver.source.running!.notice.title, 'Title');
      driver.close();
    });
  });

  test('the switch turned quickly ends where the person left it', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)
        ..open()
        ..signIn();
      driver.sending
        ..setMode(SendingMode.inTrip).ignore()
        ..switchOn().ignore()
        ..switchOff().ignore()
        ..switchOn().ignore();
      driver.settle();
      expect(driver.status.isWanted, isTrue);
      expect(driver.status.state, isA<SendingOn>());
      driver.drive(const Duration(minutes: 1));
      expect(driver.server.points, hasLength(12));

      driver.sending
        ..switchOff().ignore()
        ..switchOn().ignore()
        ..switchOff().ignore();
      driver.settle();
      expect(driver.status.isWanted, isFalse);
      expect(driver.source.running, isNull);
      time.elapse(const Duration(minutes: 1));
      expect(driver.status.state, isA<SendingOff>());
      driver.close();
    });
  });

  test('nothing runs on after the end of the app', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.phone.hasNetwork = false;
      driver.drive(const Duration(minutes: 1));
      driver.close();
      driver.server.requests.clear();

      time.elapse(const Duration(hours: 1));
      expect(driver.server.requests, isEmpty);
      expect(driver.source.running, isNull);
      expect(time.pendingTimers, isEmpty);
      expect(clock.now().difference(start).inMinutes, 61);
    });
  });
}

LocationBlock? _blockOf(DriverPhone driver) => switch (driver.status.state) {
  SendingBlocked(:final reason) => reason,
  _ => null,
};
