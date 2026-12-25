import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/src/client/realtime_events.dart' show Realtime;
import 'package:taxi_core/src/realtime/signalr_connector.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

/// Signs in to a real server through the code of the apps (AC-07-p), and uses the realtime channel
/// (AC-08-o). `python tools/live_trial.py` starts the server and then this file, so nobody has to run
/// it by hand.
///
/// It prints what happened, without a phone number, a code or a token, and it fails at the first step
/// that is not as expected.
void main() {
  const url = LiveServer.url;
  const driverPhone = String.fromEnvironment('DRIVER_PHONE');
  const driverName = String.fromEnvironment('DRIVER_NAME');
  LiveServer.open();

  test('a new rider', () async {
    final trial = _Trial('rider', AppKind.rider, url);
    final phone = _phone(LiveServer.number('0955000101'));
    var core = await trial.start();

    final code = await trial.askForCode(core, phone);
    await trial.sendWrongCode(core, phone, code);
    await core.account.verifyCode(phone, code);
    expect(_isRegistering(core), isTrue);
    trial.say('the right code opened a session, and the registration is open');

    expect((await core.account.readProfile()).name, isNull);
    await core.account.register('ليلى حداد');
    expect(_isRegistering(core), isFalse);
    expect((await core.account.readProfile()).name, 'ليلى حداد');
    trial.say('the registration is done, and the profile has the name');

    await core.account.chooseLanguage(AppLanguage.english);
    expect((await core.client.getRiderProfile()).language, Language.en);
    trial.say('the account has the chosen language');

    core = await trial.refresh(core);
    expect((await core.account.readProfile()).name, 'ليلى حداد');
    await trial.signOut(core);
    trial.expectNothingInTheLog([phone.e164, code, 'ليلى حداد']);
  });

  test('a known driver', () async {
    final trial = _Trial('driver', AppKind.driver, url);
    final phone = _phone(driverPhone);
    var core = await trial.start();

    final code = await trial.askForCode(core, phone);
    await core.account.verifyCode(phone, code);
    expect(_isRegistering(core), isFalse);
    expect((await core.account.readProfile()).name, driverName);
    trial.say('the code opened a session, and the profile has the name');

    core = await trial.refresh(core);
    expect((await core.account.readProfile()).name, driverName);
    await trial.signOut(core);
    trial.expectNothingInTheLog([phone.e164, code, driverName]);
  });

  test('an unknown driver', () async {
    final trial = _Trial('driver', AppKind.driver, url);
    final phone = _phone(LiveServer.number('0955000202'));
    final core = await trial.start();

    final refusal = await _refusalOf(core.account.requestCode(phone));
    expect(refusal.code, ErrorCodes.driverNotRegistered);
    trial
      ..say('an unknown number: ${refusal.code}, "${refusal.problem.title}"')
      ..expectNothingInTheLog([phone.e164]);
    core.close();
  });

  test('the channel', () async {
    final log = LinesOfLog();
    final rider = _Trial('rider', AppKind.rider, url, log);
    final driver = _Trial('driver', AppKind.driver, url, log);
    final second = _Trial(
      'second phone of the driver',
      AppKind.driver,
      url,
      log,
    );
    final riderTyped = LiveServer.number('0955000404');
    final driverTyped = LiveServer.number('0955000505');
    final ofRider = _phone(riderTyped);
    final ofDriver = _phone(driverTyped);
    await LiveServer.ask(['add-driver', driverTyped, driverName]);

    // Both connect
    final riderCore = await rider.start();
    final riderCode = await rider.askForCode(riderCore, ofRider);
    await riderCore.account.verifyCode(ofRider, riderCode);
    riderCore.comeToFront();
    expect(riderCore.channel.value, ChannelState.closed);
    await riderCore.account.register('ليلى حداد');
    final driverCore = await driver.start();
    final sinceCode = Stopwatch()..start();
    final sent = await driverCore.account.requestCode(ofDriver);
    final driverCode = await LiveServer.codeFor(ofDriver);
    await driverCore.account.verifyCode(ofDriver, driverCode);
    driverCore.comeToFront();
    await rider.waitFor(riderCore, ChannelState.connected);
    await driver.waitFor(driverCore, ChannelState.connected);

    // The hub of the other app
    for (final (trial, hub) in [
      (rider, Realtime.driverHub),
      (driver, Realtime.riderHub),
    ]) {
      await expectLater(
        const SignalRConnector().connect(
          '$url$hub',
          accessToken: trial.accessToken,
          onMessage: (_) => fail('A refused connection received a message'),
        ),
        throwsA(isA<ChannelRefused>().having((it) => it.status, 'status', 404)),
      );
      trial.say('the hub of the other app refuses with 404');
    }

    // The command, to each of them
    final riderNotes = _notesOf(riderCore);
    final driverNotes = _notesOf(driverCore);
    await rider.receive(riderNotes, ['rider', riderTyped, 'first note']);
    await driver.receive(driverNotes, ['driver', driverTyped, 'second note']);
    expect(riderNotes, ['first note']);
    expect(driverNotes, ['second note']);

    // The server stops and starts. An environment never does that for a trial.
    if (!LiveServer.isEnvironment) {
      var readings = 0;
      final live = riderCore.live<AccountProfile>(
        read: () {
          readings++;
          return riderCore.account.readProfile();
        },
        sequenceOf: (_) => 1,
        change: (_, _) => const Unrelated(),
      );
      await until(() => live.current.value.value != null);
      expect(readings, 1);
      await LiveServer.ask(['stop']);
      await rider.waitFor(riderCore, ChannelState.lost);
      await driver.waitFor(driverCore, ChannelState.lost);
      await until(() => live.current.value.failure is NoAnswer);
      rider.say(
        'a live value reads through REST, and says that nobody answers',
      );
      await LiveServer.ask(['start']);
      await rider.waitFor(riderCore, ChannelState.connected);
      await driver.waitFor(driverCore, ChannelState.connected);
      await until(() => live.current.value.failure == null);
      final afterwards = readings;
      rider.say('the live value is current again');
      await rider.receive(riderNotes, ['rider', riderTyped, 'third note']);
      await driver.receive(driverNotes, ['driver', driverTyped, 'fourth note']);
      expect(readings, afterwards);
      live.close();
    }
    final ofFirstPhone = [...driverNotes];

    // The driver on a second phone
    final pause = Duration(seconds: sent.newCodeInSeconds) - sinceCode.elapsed;
    if (pause > Duration.zero) {
      await Future<void>.delayed(pause + const Duration(seconds: 1));
    }
    final secondCore = await second.start();
    final secondCode = await second.askForCode(secondCore, ofDriver);
    await secondCore.account.verifyCode(ofDriver, secondCode);
    secondCore.comeToFront();
    await second.waitFor(secondCore, ChannelState.connected);
    await driver.waitFor(
      driverCore,
      ChannelState.closed,
      limit: const Duration(seconds: 5),
    );
    expect((driverCore.session.value as SignedOut).sessionEnded, isTrue);
    driver.say('the first phone has no connection and no session any more');
    final secondNotes = _notesOf(secondCore);
    await second.receive(secondNotes, ['driver', driverTyped, 'fifth note']);
    expect(driverNotes, ofFirstPhone);

    // The end
    riderCore.goToBack();
    expect(riderCore.channel.value, ChannelState.closed);
    riderCore.comeToFront();
    await rider.waitFor(riderCore, ChannelState.connected);
    await secondCore.account.signOut();
    await second.waitFor(secondCore, ChannelState.closed);
    for (final core in [riderCore, driverCore, secondCore]) {
      core.close();
    }

    final secrets = [
      for (final phone in [ofRider, ofDriver]) phone.e164,
      ...[riderCode, driverCode, secondCode],
      ...['ليلى حداد', driverName, ' note', '/hubs/'],
    ];
    for (final trial in [rider, driver, second]) {
      trial.expectNothingInTheLog(secrets);
    }
    await LiveServer.ask([
      'search',
      ...[' note', ...rider.tokens, ...driver.tokens, ...second.tokens],
    ]);
    rider.say('no token and no note in the log of the server');
  }, timeout: const Timeout(Duration(minutes: 5)));
}

/// The notes of the events of a test, from now on.
List<String> _notesOf(TaxiCore core) {
  final notes = <String>[];
  core.events.listen((event) {
    if (event.data case ChannelTested(:final note)) {
      notes.add(note);
    }
  });
  return notes;
}

/// One phone with one app. Its stores are in the memory, and everything else is the code of the app.
final class _Trial {
  _Trial(this._name, this._app, this._url, [LinesOfLog? log])
    : _log = log ?? LinesOfLog() {
    addTearDown(_log.stop);
  }

  final String _name;
  final AppKind _app;
  final String _url;
  final _secure = MemorySecureStore();
  final _plain = MemoryPlainStore();
  final LinesOfLog _log;

  /// Every token that this phone had.
  final tokens = <String>{};

  // ignore: avoid_print, this is the output of a tool
  void say(String line) => print('$_name: $line');

  Future<TaxiCore> start() async {
    _secure.onWrite = (_, _) => _noteTokens();
    final core = TaxiCore(
      app: _app,
      version: const AppVersion(1, 0, 0),
      address: ServerAddress.read(_url, isDebug: true),
      secure: _secure,
      plain: _plain,
    );
    await core.load();
    return core;
  }

  Future<String> askForCode(TaxiCore core, PhoneNumber phone) async {
    final sent = await core.account.requestCode(phone);
    say(
      'a code was sent. It ends in ${sent.codeEndsInSeconds} s, and a new one '
      'may follow in ${sent.newCodeInSeconds} s',
    );
    return LiveServer.codeFor(phone);
  }

  String get accessToken => _stored.accessToken;

  Future<void> waitFor(
    TaxiCore core,
    ChannelState state, {
    Duration limit = const Duration(seconds: 40),
  }) async {
    final time = Stopwatch()..start();
    await until(() => core.channel.value == state, limit);
    say('the channel is ${state.name}, after ${time.elapsedMilliseconds} ms');
  }

  /// Runs the command that sends the event of a test, and waits for its note.
  Future<void> receive(List<String> notes, List<String> words) async {
    await LiveServer.ask(['send-test-event', ...words]);
    final time = Stopwatch()..start();
    await until(() => notes.contains(words.last));
    say(
      'the event ChannelTested came ${time.elapsedMilliseconds} ms after '
      'the command had ended',
    );
  }

  Future<void> sendWrongCode(
    TaxiCore core,
    PhoneNumber phone,
    String right,
  ) async {
    final last = int.parse(right[right.length - 1]);
    final wrong = '${right.substring(0, right.length - 1)}${(last + 1) % 10}';
    final refusal = await _refusalOf(core.account.verifyCode(phone, wrong));
    expect(refusal.code, ErrorCodes.codeWrong);
    expect(core.session.value, isA<SignedOut>());
    say(
      'a wrong code: ${refusal.code}, "${refusal.problem.title}", '
      '${refusal.problem.attemptsLeft} attempts left',
    );
  }

  /// Starts the app again with an access token that the server does not take, as after 15 minutes.
  Future<TaxiCore> refresh(TaxiCore core) async {
    core.close();
    final before = _stored;
    _secure.values[SecretKey.tokens] = jsonEncode(
      SessionTokens(
        accessToken: '${before.accessToken}x',
        accessTokenEndsInSeconds: before.accessTokenEndsInSeconds,
        refreshToken: before.refreshToken,
        refreshTokenEndsInSeconds: before.refreshTokenEndsInSeconds,
      ).toJson(),
    );
    final next = await start();
    await next.account.readProfile();
    expect(next.session.value, isA<OpenSession>());
    expect(_stored.refreshToken, isNot(before.refreshToken));
    expect(_log.lines, contains('taxi: ${AppEvent.sessionRefreshed.name}'));
    say('an old access token was refreshed without a word to the person');
    return next;
  }

  Future<void> signOut(TaxiCore core) async {
    final last = _secure.values[SecretKey.tokens]!;
    await core.account.signOut();
    expect(core.session.value, isA<SignedOut>());
    expect(_secure.values[SecretKey.tokens], isNull);
    core.close();

    // The tokens of before open nothing any more.
    _secure.values[SecretKey.tokens] = last;
    final copy = await start();
    await expectLater(copy.account.readProfile(), throwsA(isA<ApiFailure>()));
    expect((copy.session.value as SignedOut).sessionEnded, isTrue);
    copy.close();
    say('signed out, and the server takes neither of the last tokens');
  }

  void expectNothingInTheLog(List<String> secrets) {
    final log = _log.lines.join('\n');
    expect(log, contains('taxi: RequestCode '));
    for (final secret in [...secrets, ...tokens]) {
      expect(log.contains(secret), isFalse, reason: 'A secret is in the log');
    }
    say('${_log.lines.length} lines of the log, and no secret in them');
  }

  SessionTokens get _stored =>
      SessionTokens.fromJson(jsonDecode(_secure.values[SecretKey.tokens]!));

  void _noteTokens() {
    if (_secure.values.containsKey(SecretKey.tokens)) {
      tokens.addAll([_stored.accessToken, _stored.refreshToken]);
    }
  }
}

PhoneNumber _phone(String typed) =>
    PhoneNumber.tryParse(typed, prefix: Settings.phonePrefix.fallback)!;

bool _isRegistering(TaxiCore core) =>
    (core.session.value as OpenSession).isRegistering;

Future<Refusal> _refusalOf(Future<void> request) async {
  try {
    await request;
  } on Refusal catch (refusal) {
    return refusal;
  }
  return fail('The server did not refuse');
}
