import 'dart:convert';
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:sqflite_common_ffi/sqflite_ffi.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';
import 'package:taxi_driver_location/testing.dart';

/// Sends the location of a driver to a real server through the code of the app, with the real file of
/// the queue. Only the phone that measures is played (AC-09-r). `python tools/live_trial.py sending`
/// starts the server and then this file.
///
/// It prints what happened, without a token and without a coordinate, and it fails at the first step
/// that is not as expected.
void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  sqfliteFfiInit();
  LiveServer.open();

  test('the sending', () async {
    final typed = LiveServer.number('0955000606');
    final number = PhoneNumber.tryParse(
      typed,
      prefix: Settings.phonePrefix.fallback,
    )!;
    final log = LinesOfLog();
    await LiveServer.ask(['add-driver', typed, 'سامر حداد']);

    // The points of the trial are 5 seconds apart, and the trial does not wait for them.
    final from = DateTime.now().toUtc().subtract(const Duration(minutes: 20));
    var time = from;
    Future<void> drive(_Phone phone, int count) async {
      for (var i = 0; i < count; i++) {
        phone.source
          ..latitude += 0.0004
          ..measureNow(at: time);
        time = time.add(const Duration(seconds: 5));
        await Future<void>.delayed(const Duration(milliseconds: 20));
      }
    }

    Future<List<String>> report() async {
      final text = await LiveServer.ask([
        'location-report',
        typed,
        _inWords(from),
        _inWords(time),
      ]);
      return const LineSplitter().convert(text.trim());
    }

    final first = await _Phone.open('the phone');
    final sinceCode = Stopwatch()..start();
    final sent = await first.signIn(number);
    await first.sending.setMode(SendingMode.inTrip);
    await first.sending.switchOn();
    expect(first.status.state, isA<SendingOn>());
    first.say('signed in, and the sending is on, in a trip');

    // The server is there
    await drive(first, 12);
    await first.waitForSent(12);
    expect(_numberIn(await report(), 'points'), 12);

    // The server is away. An environment never stops for a trial.
    if (LiveServer.isEnvironment) {
      await drive(first, 36);
    } else {
      await LiveServer.ask(['stop']);
      await drive(first, 36);
      await until(() => first.status.recorded == 48);
      expect(first.status.waiting, 36);
      first.say('the server stopped, and 36 points wait in the queue');
      await LiveServer.ask(['start']);
    }
    await first.waitForSent(48);
    expect(first.status.waiting, 0);
    final after = await report();
    expect(_numberIn(after, 'points'), 48);
    expect(_numberIn(after, 'expected'), 48);
    expect(_numberIn(after, 'gaps'), 0);
    after.forEach(first.say);

    // The driver on a second phone
    final pause = Duration(seconds: sent.newCodeInSeconds) - sinceCode.elapsed;
    if (pause > Duration.zero) {
      await Future<void>.delayed(pause + const Duration(seconds: 1));
    }
    final second = await _Phone.open('the second phone');
    await second.signIn(number);
    final sinceSignIn = Stopwatch()..start();
    await until(() => first.status.state is SendingOff);
    await until(() => first.core.session.value is SignedOut);
    first.say(
      'the sending ended ${sinceSignIn.elapsedMilliseconds} ms after the '
      'sign-in on the second phone',
    );
    await until(() => first.source.running == null);
    await drive(first, 3);
    expect(await first.store.count(), 0);
    expect(first.status.isWanted, isFalse);
    first.say('its queue is empty, and nothing is recorded any more');
    time = time.subtract(const Duration(seconds: 15));

    expect(second.status.state, isA<SendingOff>());
    await second.sending.setMode(SendingMode.inTrip);
    await second.sending.switchOn();
    await drive(second, 6);
    await second.waitForSent(6);
    expect(_numberIn(await report(), 'points'), 54);
    second.say('the server has the 54 points of both phones, each once');

    await second.core.account.signOut();
    expect(await second.store.count(), 0);
    second.say('signed out, and its queue is empty');

    log.stop();
    final secrets = [
      ...['33.5', '36.27', number.e164],
      ...first.tokens,
      ...second.tokens,
    ];
    final lines = log.lines.join('\n');
    expect(lines, contains('taxi: ${Operations.sendLocations.id} '));
    for (final secret in secrets) {
      expect(lines.contains(secret), isFalse, reason: 'A secret is in the log');
    }
    // A time in the log of the server can begin like a coordinate, so it gets more digits.
    await LiveServer.ask([
      'search',
      ...['36.276528', '33.514207', '33.5146', ...first.tokens],
      ...second.tokens,
    ]);
    first.say(
      '${log.lines.length} lines of the log and the log of the server, without '
      'a token and without a coordinate',
    );
    await first.close();
    await second.close();
  }, timeout: const Timeout(Duration(minutes: 5)));
}

/// One phone of the driver, with the code of the app.
final class _Phone {
  _Phone._(this._name, this._folder, this._secure, this.core)
    : store = SqlitePointStore(
        factory: databaseFactoryFfiNoIsolate,
        path: '${_folder.path}/${SqlitePointStore.fileName}',
      ) {
    sending = LocationSending(
      core: core,
      source: source,
      store: store,
      notice: () => const LocationNotice(title: 'Title', text: 'Text'),
    );
    core.comeToFront();
  }

  static Future<_Phone> open(String name) async {
    final secure = MemorySecureStore();
    final core = TaxiCore(
      app: AppKind.driver,
      version: const AppVersion(1, 0, 0),
      address: ServerAddress.read(LiveServer.url, isDebug: true),
      secure: secure,
      plain: MemoryPlainStore(),
    );
    await core.load();
    return _Phone._(
      name,
      Directory.systemTemp.createTempSync('taxi_trial'),
      secure,
      core,
    );
  }

  final String _name;
  final Directory _folder;
  final MemorySecureStore _secure;
  final TaxiCore core;
  final SqlitePointStore store;
  final PlayedLocationSource source = PlayedLocationSource();
  late final LocationSending sending;
  final tokens = <String>{};

  SendingStatus get status => sending.status.value;

  // ignore: avoid_print, this is the output of a tool
  void say(String line) => print('$_name: $line');

  Future<CodeSent> signIn(PhoneNumber number) async {
    final sent = await core.account.requestCode(number);
    await core.account.verifyCode(number, await LiveServer.codeFor(number));
    final stored = SessionTokens.fromJson(
      jsonDecode(_secure.values[SecretKey.tokens]!),
    );
    tokens.addAll([stored.accessToken, stored.refreshToken]);
    await until(() => core.channel.value == ChannelState.connected);
    return sent;
  }

  Future<void> waitForSent(int count) async {
    final time = Stopwatch()..start();
    await until(() => status.sent >= count);
    expect(status.sent, count);
    say('$count points are sent, ${time.elapsedMilliseconds} ms later');
  }

  Future<void> close() async {
    sending.close();
    core.close();
    await store.close();
    _folder.deleteSync(recursive: true);
  }
}

String _inWords(DateTime time) => time.toIso8601String();

/// The first number of a line of the report.
int _numberIn(List<String> report, String line) => int.parse(
  RegExp(r'\d+')
      .firstMatch(report.firstWhere((it) => it.startsWith(line)))![0]!,
);
