import 'dart:convert';

import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/src/network/server_time.dart';
import 'package:taxi_core/taxi_core.dart' hide ServerTime;
import 'package:taxi_core/testing.dart';

import '../support.dart';

/// AC-24-c: a moment of the server is compared with the time of the server (PLAN-24 section 3.1).
void main() {
  const hour = Duration(hours: 1);

  /// An app that is open and has asked nothing yet.
  (PlayedPhone, TaxiCore) open(FakeAsync time) {
    final phone = PlayedPhone(AppKind.rider);
    return (phone, time.wait(phone.start()));
  }

  Duration aheadOf(TaxiCore core) => core.serverTime.value.ahead;

  PlayedAnswer withDate(String? date, {int status = 200}) => PlayedAnswer(
    status,
    utf8.encode(
      jsonEncode(
        const AppConfig(
          minimumVersion: '1.0.0',
          updateRequired: false,
          settings: {},
          flags: {},
        ),
      ),
    ),
    headers: {'date': ?date},
  );

  test('before the first answer the phone is believed', () {
    inOwnTime((time) {
      final (phone, core) = open(time);
      phone.server.clockAhead = hour;

      expect(aheadOf(core), Duration.zero);
      expect(core.serverTime.value.now, DateTime.utc(2027, 1, 10, 9));
      core.close();
    });
  });

  for (final ahead in [hour, -hour, const Duration(days: 400)]) {
    test('a success tells the time of a server that is $ahead ahead', () {
      inOwnTime((time) {
        final (phone, core) = open(time);
        phone.server.clockAhead = ahead;

        time
          ..wait(core.client.getAppConfig())
          ..elapse(const Duration(minutes: 3));

        final known = core.serverTime.value;
        expect(known.now, phone.server.now);
        // A moment of the server, as the clock of this phone shows it.
        expect(
          known.onPhone(phone.server.now.add(const Duration(seconds: 90))),
          DateTime.utc(2027, 1, 10, 9, 4, 30),
        );
        core.close();
      });
    });
  }

  test('a refusal tells it too, and so does an answer without a body', () {
    inOwnTime((time) {
      final (phone, core) = open(time);
      phone.server.clockAhead = hour;
      time.wait(
        core.client
            .refreshTokens(
              const RefreshTokensBody(refreshToken: 'r', deviceId: 'd'),
            )
            .then<void>((_) => fail('It was taken'), onError: (_) {}),
      );
      expect(aheadOf(core), hour);

      enter(time, core);
      phone.server.clockAhead = -hour;
      time.wait(core.client.signOut());
      expect(aheadOf(core), -hour);
      core.close();
    });
  });

  test('the newest answer counts, so a clock that jumps is right again', () {
    inOwnTime((time) {
      final (phone, core) = open(time);
      time.wait(core.client.getAppConfig());
      expect(aheadOf(core), Duration.zero);

      // Somebody sets the clock of the phone back by an hour, and then right.
      for (final ahead in [hour, Duration.zero, const Duration(seconds: 9)]) {
        phone.server.clockAhead = ahead;
        expect(aheadOf(core), isNot(ahead));
        time.wait(core.client.getAppConfig());
        expect(aheadOf(core), ahead);
      }
      core.close();
    });
  });

  test('an answer that agrees with the known time moves no counter', () {
    inOwnTime((time) {
      final (phone, core) = open(time);
      phone.server.clockAhead = hour;
      time.wait(core.client.getAppConfig());
      var changes = 0;
      core.serverTime.addListener(() => changes++);

      // The header has whole seconds, and an answer can travel for long.
      for (final delay in const [
        Duration(milliseconds: 1700),
        Duration(milliseconds: 250),
        Duration(seconds: 6),
        Duration.zero,
      ]) {
        phone.server.delay = delay;
        time.wait(core.client.getAppConfig(), time: delay);
      }

      expect(changes, 0);
      expect(aheadOf(core), hour);
      core.close();
    });
  });

  test('a first answer that travelled for long is corrected by the next', () {
    inOwnTime((time) {
      final (phone, core) = open(time);
      // The server wrote its time before the answer travelled.
      phone.server.instead[Operations.getAppConfig] = (_) =>
          withDate('Sun, 10 Jan 2027 08:59:52 GMT');
      time.wait(core.client.getAppConfig());
      expect(aheadOf(core), const Duration(seconds: -8));

      phone.server.instead.clear();
      time.wait(core.client.getAppConfig());
      expect(aheadOf(core), Duration.zero);
      core.close();
    });
  });

  test('what is no time of the server changes nothing', () {
    inOwnTime((time) {
      final (phone, core) = open(time);
      phone.server.clockAhead = hour;
      time.wait(core.client.getAppConfig());
      const date = 'Sun, 10 Jan 2027 23:00:00 GMT';

      for (final answer in [
        withDate(null),
        withDate(''),
        withDate('soon'),
        withDate('2027-01-10T23:00:00Z'),
        withDate('Sun, 31 Feb 2027 23:00:00 GMT'),
        // The page of something between the app and the server, whatever its status is.
        for (final status in [200, 502])
          PlayedAnswer(
            status,
            utf8.encode('<html>Sign in to the network</html>'),
            headers: const {'content-type': 'text/html', 'date': date},
          ),
        // JSON, and not the one of this server.
        for (final status in [200, 500])
          PlayedAnswer(
            status,
            utf8.encode('{"settings": 4}'),
            headers: const {'date': date},
          ),
      ]) {
        phone.server.tellsTime = false;
        phone.server.instead[Operations.getAppConfig] = (_) => answer;
        time.wait(
          core.client.getAppConfig().then<void>((_) {}, onError: (_) {}),
        );
        expect(aheadOf(core), hour, reason: '${answer.headers}');
      }

      phone.server.isOnline = false;
      time.wait(
        core.client.getAppConfig().then<void>((_) {}, onError: (_) {}),
        time: const Duration(seconds: 3),
      );
      expect(aheadOf(core), hour);
      core.close();
    });
  });

  test('nothing of it is stored, and nothing of it is in the log', () {
    inOwnTime((time) {
      final log = LinesOfLog();
      addTearDown(log.stop);
      final (phone, core) = open(time);
      phone.server.clockAhead = hour;
      enter(time, core);

      expect(aheadOf(core), hour);
      for (final text in [
        ...log.lines,
        ...phone.plain.values.values,
        ...phone.secure.values.values,
      ]) {
        expect(text, isNot(contains('GMT')));
        expect(text, isNot(contains('3600')));
        expect(text, isNot(contains('10:0')));
      }
      // A start knows nothing of it before its first answer.
      core.close();
      final next = time.wait(phone.start());
      expect(aheadOf(next), Duration.zero);
      next.close();
    });
  });

  test('an answer after the end of the app is nothing', () {
    inOwnTime((time) {
      final (phone, core) = open(time);
      phone.server
        ..clockAhead = hour
        ..delay = const Duration(seconds: 1);
      final answer = core.client.getAppConfig();
      core.close();
      time.wait(answer, time: const Duration(seconds: 1));
    });
  });

  test('the header is written and read in one form', () {
    for (final (moment, text) in [
      (DateTime.utc(2027), 'Fri, 01 Jan 2027 00:00:00 GMT'),
      (DateTime.utc(2027, 9, 30, 23, 59, 59), 'Thu, 30 Sep 2027 23:59:59 GMT'),
      (DateTime.utc(2028, 2, 29, 9, 5, 7), 'Tue, 29 Feb 2028 09:05:07 GMT'),
    ]) {
      expect(writeHttpDate(moment), text);
      expect(
        writeHttpDate(moment.add(const Duration(milliseconds: 999))),
        text,
      );
      expect(readHttpDate(text), moment);
    }
    for (final wrong in [
      null,
      '',
      // The day of the week does not belong to the date.
      'Sat, 01 Jan 2027 00:00:00 GMT',
      'Fri, 1 Jan 2027 00:00:00 GMT',
      'Fri, 01 Jan 2027 00:00:00 +0300',
      'Fri, 01 Jan 2027 24:00:00 GMT',
      'Fri, 01 Foo 2027 00:00:00 GMT',
      'Friday, 01-Jan-27 00:00:00 GMT',
      'Fri Jan  1 00:00:00 2027',
      'Fri, ٠١ Jan 2027 00:00:00 GMT',
    ]) {
      expect(readHttpDate(wrong), isNull, reason: wrong);
    }
  });
}
