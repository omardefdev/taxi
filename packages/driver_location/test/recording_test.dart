import 'package:clock/clock.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';

import 'support.dart';

/// Which measurements become points (AC-09-i).
void main() {
  test('in a trip there are 12 points in a minute, give or take one', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();

      driver.drive(const Duration(minutes: 10));

      for (var minute = 0; minute < 10; minute++) {
        final inMinute = driver.arrived.where(
          (at) => at.difference(start).inMinutes == minute,
        );
        expect(inMinute.length, inInclusiveRange(11, 13));
      }
      expect(driver.status.recorded, 120);
      expect(driver.source.requests.single.pace, const Duration(seconds: 5));
      driver.close();
    });
  });

  test('a phone that never measures to the second keeps the number', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();

      // Now a little early, now a little late.
      for (var i = 0; i < 120; i++) {
        time.elapse(Duration(milliseconds: i.isEven ? 4600 : 5400));
        driver.source.measureNow();
        driver.settle();
      }
      expect(driver.status.recorded, 120);

      // Another app asks the phone for a location every second, and the request gets those as well.
      for (var i = 0; i < 600; i++) {
        time.elapse(const Duration(seconds: 1));
        driver.source.measureNow();
        driver.settle();
      }
      expect(driver.status.recorded, inInclusiveRange(239, 241));
      driver.close();
    });
  });

  test('outside a trip every 15 seconds while the vehicle moves', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom(mode: SendingMode.outsideTrip);

      driver.drive(const Duration(minutes: 5));

      expect(driver.status.recorded, inInclusiveRange(20, 21));
      expect(_steps(driver.arrived), everyElement(const Duration(seconds: 15)));
      driver.close();
    });
  });

  test('and every 30 seconds while it stands', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom(mode: SendingMode.outsideTrip);
      driver.source.speed = 0.4;

      driver.drive(const Duration(minutes: 5));

      expect(driver.status.recorded, inInclusiveRange(10, 11));
      expect(_steps(driver.arrived), everyElement(const Duration(seconds: 30)));

      driver.source.speed = 9;
      driver.drive(const Duration(minutes: 1));
      expect(
        _steps(driver.arrived.sublist(driver.arrived.length - 4)),
        everyElement(const Duration(seconds: 15)),
      );
      driver.close();
    });
  });

  test('without a speed the place says whether the vehicle moves', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom(mode: SendingMode.outsideTrip);
      driver.source.speed = null;

      // About 45 metres in 5 seconds.
      driver.drive(const Duration(minutes: 5));
      expect(_steps(driver.arrived), everyElement(const Duration(seconds: 15)));

      // The same way, but the phone knows its place only within a kilometre.
      driver.source.accuracy = 1000;
      driver.drive(const Duration(minutes: 5));
      expect(
        _steps(driver.arrived.sublist(driver.arrived.length - 5)),
        everyElement(const Duration(seconds: 30)),
      );
      driver.close();
    });
  });

  test('while the phone is silent there is no point, and none is made up', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.drive(const Duration(minutes: 1));
      final before = driver.status.recorded;

      time.elapse(const Duration(minutes: 10));
      expect(driver.status.recorded, before);

      driver.drive(const Duration(minutes: 1));
      expect(driver.status.recorded - before, inInclusiveRange(11, 13));
      driver.close();
    });
  });

  test('no two points have one time', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      time.elapse(const Duration(seconds: 5));

      driver.source
        ..measureNow()
        ..measureNow()
        ..latitude = 33.6
        ..measureNow();
      driver.settle();

      expect(driver.status.recorded, 1);
      expect(driver.server.points, hasLength(1));
      driver.close();
    });
  });

  test('a clock that was set back does not stop the recording', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.drive(const Duration(minutes: 1));

      for (var i = 0; i < 12; i++) {
        time.elapse(const Duration(seconds: 5));
        driver.source.measureNow(
          at: clock.now().subtract(const Duration(hours: 1)),
        );
        driver.settle();
      }

      expect(driver.status.recorded, 24);
      driver.close();
    });
  });

  test('a change of the mode keeps the one request to the phone', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom(mode: SendingMode.outsideTrip);
      driver.drive(const Duration(minutes: 2));
      expect(driver.status.recorded, inInclusiveRange(8, 9));

      time.wait<void>(driver.sending.setMode(SendingMode.inTrip));
      final before = driver.status.recorded;
      driver.drive(const Duration(minutes: 1));

      expect(driver.status.recorded - before, inInclusiveRange(11, 13));
      expect(driver.status.mode, SendingMode.inTrip);
      expect(driver.source.requests, hasLength(1));
      expect(driver.source.running, isNotNull);
      driver.close();
    });
  });

  test('a changed setting holds from the next start of the sending', () {
    inOwnTime((time) {
      final driver = DriverPhone(time)..sendFrom();
      driver.drive(const Duration(minutes: 1));
      driver.server.settings[Settings.inTripSeconds.key] = '10';
      driver.server.settings[Settings.batchPoints.key] = '10';
      driver.core
        ..goToBack()
        ..comeToFront();
      driver.settle();
      expect(driver.core.settings.value.of(Settings.inTripSeconds), 10);

      final before = driver.status.recorded;
      driver.drive(const Duration(minutes: 1));
      expect(driver.status.recorded - before, 12);
      expect(driver.source.requests, hasLength(1));

      time
        ..wait<void>(driver.sending.switchOff())
        ..wait<void>(driver.sending.switchOn());
      driver.phone.hasNetwork = false;
      final again = driver.status.recorded;
      driver.drive(const Duration(minutes: 2));
      expect(driver.status.recorded - again, 12);
      expect(driver.source.requests.last.pace, const Duration(seconds: 10));

      driver.phone.hasNetwork = true;
      time.elapse(const Duration(minutes: 1));
      expect(driver.batches.last, 2);
      expect(driver.status.waiting, 0);
      driver.close();
    });
  });
}

List<Duration> _steps(List<DateTime> times) => [
  for (var i = 1; i < times.length; i++) times[i].difference(times[i - 1]),
];
