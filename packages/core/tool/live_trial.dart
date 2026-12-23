import 'dart:convert';
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

/// Signs in to a real server through the code of the apps (AC-07-p). `python tools/live_trial.py`
/// starts the server and then this file, so nobody has to run it by hand.
///
/// It prints what happened, without a phone number, a code or a token, and it fails at the first step
/// that is not as expected.
void main() {
  const url = String.fromEnvironment(ServerAddress.buildValue);
  const driverPhone = String.fromEnvironment('DRIVER_PHONE');
  const driverName = String.fromEnvironment('DRIVER_NAME');

  test('a new rider', () async {
    final trial = _Trial('rider', AppKind.rider, url);
    final phone = _phone('0955000101');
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
    final phone = _phone('0955000202');
    final core = await trial.start();

    final refusal = await _refusalOf(core.account.requestCode(phone));
    expect(refusal.code, ErrorCodes.driverNotRegistered);
    trial
      ..say('an unknown number: ${refusal.code}, "${refusal.problem.title}"')
      ..expectNothingInTheLog([phone.e164]);
    core.close();
  });
}

/// One phone with one app. Its stores are in the memory, and everything else is the code of the app.
final class _Trial {
  _Trial(this._name, this._app, this._url) {
    addTearDown(_log.stop);
  }

  final String _name;
  final AppKind _app;
  final String _url;
  final _secure = MemorySecureStore();
  final _plain = MemoryPlainStore();
  final _log = LinesOfLog();
  final _tokens = <String>{};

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
    return _readCode(phone);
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
    for (final secret in [...secrets, ..._tokens]) {
      expect(log.contains(secret), isFalse, reason: 'A secret is in the log');
    }
    say('${_log.lines.length} lines of the log, and no secret in them');
  }

  SessionTokens get _stored =>
      SessionTokens.fromJson(jsonDecode(_secure.values[SecretKey.tokens]!));

  void _noteTokens() {
    if (_secure.values.containsKey(SecretKey.tokens)) {
      _tokens.addAll([_stored.accessToken, _stored.refreshToken]);
    }
  }

  /// The newest code of a number, from the page of the server in `Development`.
  Future<String> _readCode(PhoneNumber phone) async {
    final client = HttpClient();
    try {
      final request = await client.getUrl(Uri.parse('$_url/dev/sms'));
      final page = await utf8.decodeStream(await request.close());
      for (final row in page.split('<tr>')) {
        final code = RegExp(r'\b\d{6}\b').firstMatch(row.split('<td').last);
        if (row.contains(phone.e164) && code != null) {
          return code[0]!;
        }
      }
      return fail('The page of the messages has no code');
    } finally {
      client.close();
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
