import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

/// A driver falls silent, and finds his notification (PLAN-19 section 3.18, AC-19-t).
/// `python tools/live_trial.py notifications` starts the server and then this file, so nobody has to
/// run it by hand. It waits until the server believes that the phone is away, which takes a minute.
///
/// It prints what happened, without a phone number, a code or a push token, and it fails at the first
/// step that is not as expected.
void main() {
  const driverName = String.fromEnvironment('DRIVER_NAME');
  // The kind of the one notification, and its two texts.
  const kind = 'ntf.driver_offline_driver';
  const arabic = 'انقطع اتصالك ولن تصلك عروض. افتح التطبيق.';
  const english = 'You are disconnected and get no offers. Open the app.';
  LiveServer.open();

  test('a driver who falls silent', () async {
    final log = LinesOfLog();
    addTearDown(log.stop);
    final secure = MemorySecureStore();
    final tokens = <String>{};
    secure.onWrite = (_, _) {
      if (secure.values[SecretKey.tokens] case final kept?) {
        final read = SessionTokens.fromJson(jsonDecode(kept));
        tokens.addAll([read.accessToken, read.refreshToken]);
      }
    };
    final core = TaxiCore(
      app: AppKind.driver,
      version: const AppVersion(1, 0, 0),
      address: ServerAddress.read(LiveServer.url, isDebug: true),
      secure: secure,
      plain: MemoryPlainStore(),
    );
    await core.load();
    addTearDown(core.close);
    final typed = LiveServer.number('0955000808');
    final phone = PhoneNumber.tryParse(
      typed,
      prefix: Settings.phonePrefix.fallback,
    )!;
    await LiveServer.ask(['add-driver', typed, driverName]);
    await core.account.requestCode(phone);
    final code = await LiveServer.codeFor(phone);
    await core.account.verifyCode(phone, code);
    final client = core.client;
    // An environment can know the driver from an earlier run.
    final before = await client.listDriverNotifications();
    if (before.items.firstOrNull case final newest?) {
      await client.readDriverNotifications(
        ReadNotificationsBody(upTo: newest.id),
      );
    }

    // As a push service would give one to the app. Nobody knows it, and the test provider takes it.
    final pushToken =
        'trial-${DateTime.now().microsecondsSinceEpoch.toRadixString(36)}';
    await client.storePushToken(
      PushTokenBody(service: PushServiceName.fcm, token: pushToken),
    );
    expect((await client.goOnline()).wish, DriverWish.online);
    final now = DateTime.now().toUtc();
    final received = await client.sendLocations(
      LocationBatchBody(
        sentAt: now,
        points: [
          LocationPointBody(
            measuredAt: now,
            place: const GeoPoint(lat: 36.2021, lng: 37.1343),
            accuracyMetres: 8,
            isMock: false,
          ),
        ],
      ),
    );
    expect(received.newPoints, 1);
    final silence = Stopwatch()..start();
    _say('signed in with a push token, online, and one place was sent');

    // Whoever reads the list has received the notification, and then it needs no push. So the page of
    // the team is the first to know.
    String? row;
    while (row == null) {
      if (silence.elapsed > const Duration(minutes: 3)) {
        fail('No push within ${silence.elapsed.inSeconds} s');
      }
      await Future<void>.delayed(const Duration(seconds: 1));
      row = (await LiveServer.pushes())
          .where((row) => row.contains(kind) && row.contains(arabic))
          .where((row) => _momentOf(row).isAfter(now))
          .firstOrNull;
    }
    _say('a push went out ${silence.elapsed.inSeconds} s after the last place');

    final first = await client.listDriverNotifications();
    final one = first.items.first;
    expect(before.items.map((item) => item.id), isNot(contains(one.id)));
    expect((one.kind, one.text, one.tripId), (kind, arabic, null));
    expect((one.isRead, first.unreadCount), (false, 1));
    expect(row, contains('notification ${one.id}'));
    // Whoever looks at the screen of a phone learns nothing of the person.
    for (final secret in [driverName, pushToken, phone.e164, typed, code]) {
      expect(row.contains(secret), isFalse, reason: 'The push has a secret');
    }
    await core.account.chooseLanguage(AppLanguage.english);
    final translated = (await client.listDriverNotifications()).items.first;
    expect((translated.id, translated.text), (one.id, english));
    _say('one unread notification, in Arabic and in English');

    final read = await client.readDriverNotifications(
      ReadNotificationsBody(upTo: one.id),
    );
    final last = await client.listDriverNotifications();
    expect((read.unreadCount, last.unreadCount), (0, 0));
    expect(last.items.every((item) => item.isRead), isTrue);
    _say('it is read, and nothing is unread');

    await client.removePushToken();
    expect((await client.goOffline()).wish, DriverWish.offline);
    await core.account.signOut();
    _say('the push token is gone, and the driver is offline');

    final lines = log.lines.join('\n');
    expect(lines, contains('taxi: ${Operations.listDriverNotifications.id} '));
    final secrets = [
      ...[pushToken, driverName, phone.e164, arabic, english],
      ...tokens,
    ];
    for (final secret in secrets) {
      expect(lines.contains(secret), isFalse, reason: 'A secret is in the log');
    }
    await LiveServer.ask(['search', ...secrets]);
    _say(
      'no text, no name and no token in the log of the app and of the server',
    );
  }, timeout: const Timeout(Duration(minutes: 5)));
}

/// When a push went out. The page has the time of the day, in UTC.
DateTime _momentOf(String row) {
  final time = RegExp(r'\d\d:\d\d:\d\d').firstMatch(row)![0];
  final now = DateTime.now().toUtc();
  final day = now.toIso8601String().substring(0, 10);
  final moment = DateTime.parse('$day $time').copyWith(isUtc: true);
  return moment.isAfter(now.add(const Duration(minutes: 5)))
      ? moment.subtract(const Duration(days: 1))
      : moment;
}

// ignore: avoid_print, this is the output of a tool
void _say(String line) => print('driver: $line');
