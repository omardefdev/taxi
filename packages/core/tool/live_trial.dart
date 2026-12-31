import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/src/client/realtime_events.dart' show Realtime;
import 'package:taxi_core/src/realtime/signalr_connector.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

/// Signs in to a real server through the code of the apps (AC-07-p), and uses the realtime channel
/// (AC-08-o). A new rider registers with both documents and deletes the account (AC-22-w), so the
/// trial leaves no rider behind. `python tools/live_trial.py` starts the server and then this file, so nobody has to run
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
    const name = 'ليلى حداد';
    final trial = _Trial('rider', AppKind.rider, url);
    final phone = _phone(LiveServer.number('0955000101'));
    var core = await trial.start();

    final code = await trial.askForCode(core, phone);
    await trial.sendWrongCode(core, phone, code);
    await core.account.verifyCode(phone, code);
    expect(_isRegistering(core), isTrue);
    trial.say('the right code opened a session, and the registration is open');

    expect((await core.account.readProfile()).name, isNull);
    await core.account.register(name);
    for (final type in [DocumentType.terms, DocumentType.privacyPolicy]) {
      expect(_isRegistering(core), isTrue);
      final document = await core.account.readDocument(type);
      trial.say(
        '${type.value}: version ${document.number}, '
        '${document.isSample ? 'a sample text' : 'a text of the company'}',
      );
      await core.account.accept(document);
    }
    expect(_isRegistering(core), isFalse);
    expect((await core.account.readProfile()).name, name);
    trial.say('the name and both acceptances finished the registration');

    await core.account.chooseLanguage(AppLanguage.english);
    expect((await core.client.getRiderProfile()).language, Language.en);
    trial.say('the account has the chosen language');

    core = await trial.refresh(core);
    expect((await core.account.readProfile()).name, name);
    await _keepAddresses(trial, core);
    final deletionCode = await trial.deleteAccount(
      core,
      phone,
      isCareful: true,
    );

    // The number begins again, with nothing of before.
    core = await trial.start();
    expect(core.session.value, isA<SignedOut>());
    final nextCode = await trial.askForCode(core, phone);
    await core.account.verifyCode(phone, nextCode);
    expect(_isRegistering(core), isTrue);
    expect((await core.account.readProfile()).name, isNull);
    expect(
      (await core.account.readConsents()).map((of) => of.isAccepted),
      everyElement(isFalse),
    );
    trial.say('the same number is a new account, without a name');
    await finishRegistration(core.account, name);
    expect((await core.client.listSavedAddresses()).items, isEmpty);
    trial.say('the new account has no saved address');
    final lastCode = await trial.deleteAccount(core, phone);
    trial.expectNothingInTheLog([
      phone.e164,
      ...[code, deletionCode, nextCode, lastCode],
      name,
      ..._wordsOfAddresses,
    ]);
    await LiveServer.ask([
      'search',
      // The number without its country, which a log could write in more than one way.
      phone.e164.substring(4),
      name,
      ..._wordsOfAddresses,
      ...trial.tokens,
    ]);
    trial.say(
      'no number, no name, no saved address and no token in the log of the server',
    );
    // An environment has the limit of the messages, and the last code may wait for its window.
  }, timeout: const Timeout(Duration(minutes: 15)));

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
    await finishRegistration(riderCore.account, 'ليلى حداد');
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
    final deletionCode = await rider.deleteAccount(riderCore, ofRider);
    expect(riderCore.channel.value, ChannelState.closed);
    driverCore.close();
    secondCore.close();

    final secrets = [
      for (final phone in [ofRider, ofDriver]) phone.e164,
      ...[riderCode, deletionCode, driverCode, secondCode],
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
    final refusal = await _refusalOf(
      core.account.verifyCode(phone, _not(right)),
    );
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

  /// Deletes the account of the rider who is signed in, and closes the core. Returns the code. A
  /// careful one tries a wrong code first, and looks at what stays on the phone.
  Future<String> deleteAccount(
    TaxiCore core,
    PhoneNumber phone, {
    bool isCareful = false,
  }) async {
    try {
      await core.account.requestDeletionCode();
    } on Refusal catch (refusal) {
      // The messages of before the deletion count, so nobody gets more of them by deleting.
      expect(refusal.code, ErrorCodes.rateLimited);
      final pause = refusal.retryAfter! + const Duration(seconds: 1);
      say('the limit of the messages: the code waits ${pause.inSeconds} s');
      await Future<void>.delayed(pause);
      await core.account.requestDeletionCode();
    }
    final code = await LiveServer.deletionCodeFor(phone);
    if (isCareful) {
      final refusal = await _refusalOf(core.account.deleteAccount(_not(code)));
      expect(refusal.code, ErrorCodes.codeWrong);
      expect(core.session.value, isA<OpenSession>());
      say(
        'a wrong deletion code: ${refusal.code}, '
        '${refusal.problem.attemptsLeft} attempts left',
      );
    }
    final last = accessToken;
    await core.account.deleteAccount(code);
    expect((core.session.value as SignedOut).accountDeleted, isTrue);
    expect(_secure.values, isEmpty);
    core.close();
    // The server knows the access token no more, before its time ends.
    _secure.values[SecretKey.tokens] = jsonEncode(
      SessionTokens(
        accessToken: last,
        accessTokenEndsInSeconds: 900,
        refreshToken: 'x' * 43,
        refreshTokenEndsInSeconds: 900,
      ).toJson(),
    );
    final late = await start();
    final refusal = await _refusalOf(late.account.readProfile());
    expect(refusal.code, ErrorCodes.sessionExpired);
    late.close();
    _secure.values.clear();
    say('the account is deleted, and nothing of it is on the phone');
    return code;
  }

  /// Another code than the right one.
  static String _not(String right) {
    final last = int.parse(right[right.length - 1]);
    return '${right.substring(0, right.length - 1)}${(last + 1) % 10}';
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

// Invented, as every place of a trial. Nothing else in a log has these numbers and these words.
const _house = GeoPoint(lat: 33.486291, lng: 36.247816);
const _shop = GeoPoint(lat: 33.509418, lng: 36.287953);
const _wordsOfHouse = 'بيت الاختبار الحي';
const _wordsOfShop = 'متجر الاختبار الحي';

final _wordsOfAddresses = [
  _wordsOfHouse,
  _wordsOfShop,
  for (final GeoPoint(:lat, :lng) in const [_house, _shop]) ...['$lat', '$lng'],
];

/// The rider keeps two addresses, reads, changes and deletes. What is left goes with the account. It prints
/// no place and no word of an address.
Future<void> _keepAddresses(_Trial trial, TaxiCore core) async {
  final client = core.client;
  Future<List<SavedAddressAnswer>> list() async =>
      (await client.listSavedAddresses()).items;

  expect(await list(), isEmpty);
  final other = SaveAddressBody(
    id: newIdentifier(),
    type: AddressType.other,
    place: _shop,
    description: _wordsOfShop,
  );
  final home = SaveAddressBody(
    id: newIdentifier(),
    type: AddressType.home,
    place: _house,
    description: _wordsOfHouse,
  );
  await client.saveAddress(other);
  await client.saveAddress(home);
  // As after an answer that was lost.
  expect((await client.saveAddress(home)).id, home.id);
  final [first, second] = await list();
  expect([first.id, second.id], [home.id, other.id]);
  expect(first.type, AddressType.home);
  expect(first.description == _wordsOfHouse, isTrue);
  expect(
    first.place.lat == _house.lat && first.place.lng == _house.lng,
    isTrue,
  );
  trial.say('a home and another address are saved, and the list has both');

  final refusal = await _refusalOf(
    client.saveAddress(
      SaveAddressBody(
        id: newIdentifier(),
        type: AddressType.home,
        place: _shop,
      ),
    ),
  );
  expect(refusal.code, ErrorCodes.addressTypeTaken);
  trial.say('a second home: ${refusal.code}, "${refusal.problem.title}"');

  final changed = await client.changeSavedAddress(
    const ChangeSavedAddressBody(place: _shop),
    id: home.id,
  );
  expect(changed.id, home.id);
  expect(changed.place.lat == _shop.lat, isTrue);
  expect(changed.description == _wordsOfHouse, isTrue);
  await client.deleteSavedAddress(id: other.id);
  expect((await list()).single.id, home.id);
  trial.say('one address is changed and one is deleted, and the home is left');
}
