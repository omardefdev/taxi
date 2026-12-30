import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

const _typed = '0944123456';

void main() {
  late PlayedPhone phone;
  late LinesOfLog log;

  setUp(() {
    phone = PlayedPhone(AppKind.rider);
    phone.server.name = 'ليلى';
    log = LinesOfLog();
  });

  tearDown(() {
    log.stop();
    // Whatever a test did, no token is ever in the log.
    for (final token in phone.server.allTokens) {
      expect(log.lines.join('\n'), isNot(contains(token)));
    }
  });

  /// Starts the app and signs in with the right code.
  TaxiCore signIn(FakeAsync time) {
    final core = time.wait(phone.start());
    final number = PhoneNumber.tryParse(_typed, prefix: '+9639')!;
    time
      ..wait(core.account.requestCode(number))
      ..wait<void>(core.account.verifyCode(number, PlayedServer.rightCode));
    return core;
  }

  String? storedAccess() => phone.secure.values[SecretKey.tokens];

  test('a right code opens the session, and it is stored first', () {
    inOwnTime((time) {
      final core = time.wait(phone.start());
      final seen = <SessionState>[];
      core.session.addListener(() => seen.add(core.session.value));
      phone.secure.onWrite = (key, _) {
        if (key == SecretKey.tokens) {
          expect(core.session.value, isA<SignedOut>());
        }
      };
      final number = PhoneNumber.tryParse(_typed, prefix: '+9639')!;
      time
        ..wait(core.account.requestCode(number))
        ..wait<void>(core.account.verifyCode(number, PlayedServer.rightCode));

      expect(seen.single, isA<OpenSession>());
      expect((seen.single as OpenSession).isRegistering, isFalse);
      expect(storedAccess(), contains(phone.server.tokens!.access));
      expect(storedAccess(), contains(phone.server.tokens!.refresh));
      core.close();
    });
  });

  test('the start with stored tokens opens without the network', () {
    inOwnTime((time) {
      signIn(time).close();
      phone.server
        ..isOnline = false
        ..requests.clear();

      final core = time.wait(phone.start());

      expect(core.session.value, isA<OpenSession>());
      expect(phone.server.requests, isEmpty);
      core.close();
    });
  });

  test('the start opens the registration when it is not finished', () {
    inOwnTime((time) {
      phone.server.name = null;
      signIn(time).close();

      final core = time.wait(phone.start());
      expect((core.session.value as OpenSession).isRegistering, isTrue);

      time.wait<void>(core.account.register('ليلى حداد'));
      expect((core.session.value as OpenSession).isRegistering, isTrue);
      acceptAll(time, core);
      expect((core.session.value as OpenSession).isRegistering, isFalse);
      core.close();

      final next = time.wait(phone.start());
      expect((next.session.value as OpenSession).isRegistering, isFalse);
      next.close();
    });
  });

  test('a refused name leaves the registration open', () {
    inOwnTime((time) {
      phone.server.name = null;
      final core = signIn(time);

      expect(
        () => time.wait<void>(core.account.register(' ')),
        throwsA(
          isA<Refusal>().having(
            (refusal) => refusal.problem.errors!.keys,
            'fields',
            ['name'],
          ),
        ),
      );
      expect((core.session.value as OpenSession).isRegistering, isTrue);
      core.close();
    });
  });

  group('the refresh', () {
    test('happens once and nobody notices it', () {
      inOwnTime((time) {
        final core = signIn(time);
        final before = phone.server.tokens!;
        phone.server.expireAccess();

        expect(time.wait(core.account.readProfile()).name, 'ليلى');

        final refreshes = phone.server.of(Operations.refreshTokens);
        expect(refreshes, hasLength(1));
        expect(refreshes.single.body, {
          'refreshToken': before.refresh,
          'deviceId': phone.secure.values[SecretKey.deviceId],
        });
        expect(phone.server.of(Operations.getRiderProfile), hasLength(2));
        expect(storedAccess(), contains(phone.server.tokens!.access));
        expect(storedAccess(), isNot(contains(before.access)));
        core.close();
      });
    });

    test('is shared by the requests that fail at the same moment', () {
      inOwnTime((time) {
        final core = signIn(time);
        phone.server
          ..expireAccess()
          ..delay = const Duration(milliseconds: 80);

        final all = Future.wait([
          for (var i = 0; i < 5; i++) core.account.readProfile(),
        ]);

        expect(time.wait(all, time: const Duration(seconds: 1)), hasLength(5));
        expect(phone.server.of(Operations.refreshTokens), hasLength(1));
        expect(phone.server.of(Operations.getRiderProfile), hasLength(10));
        core.close();
      });
    });

    test('is not repeated for a request that is refused late', () {
      inOwnTime((time) {
        final core = signIn(time);
        final before = phone.server.tokens!.access;
        phone.server.expireAccess();
        // The second request was sent with the old token, and its refusal comes after the refresh.
        final profile = phone.server.instead;
        profile[Operations.getRiderProfile] = (request) {
          if (request.bearer == before) {
            return request.refuse(ErrorCodes.sessionExpired);
          }
          return PlayedAnswer.json(
            const RiderProfile(
              name: 'ليلى',
              language: Language.ar,
              accountState: AccountState.active,
            ),
          );
        };
        phone.server.delay = const Duration(milliseconds: 100);
        final first = core.account.readProfile();
        time.elapse(const Duration(milliseconds: 90));
        final second = core.account.readProfile();

        time.wait(
          Future.wait([first, second]),
          time: const Duration(seconds: 1),
        );
        expect(phone.server.of(Operations.refreshTokens), hasLength(1));
        core.close();
      });
    });

    test('stores the new tokens before it uses them', () {
      inOwnTime((time) {
        final core = signIn(time);
        phone.server.expireAccess();
        final steps = <String>[];
        phone.secure.onWrite = (key, _) => steps.add('stored ${key.name}');
        phone.server.instead[Operations.getRiderProfile] = (request) {
          if (request.bearer != phone.server.tokens!.access ||
              phone.server.of(Operations.refreshTokens).isEmpty) {
            return request.refuse(ErrorCodes.sessionExpired);
          }
          steps.add('used');
          return PlayedAnswer.json(
            const RiderProfile(
              name: 'ليلى',
              language: Language.ar,
              accountState: AccountState.active,
            ),
          );
        };

        time.wait(core.account.readProfile());
        expect(steps, ['stored tokens', 'used']);
        core.close();
      });
    });

    test('that is refused ends the session, with a note', () {
      inOwnTime((time) {
        final core = signIn(time);
        phone.server.endSession();

        expect(
          () => time.wait(core.account.readProfile()),
          throwsA(isA<Refusal>()),
        );
        expect((core.session.value as SignedOut).sessionEnded, isTrue);
        expect(phone.secure.values.keys, [SecretKey.deviceId]);
        expect(phone.plain.values.keys, isNot(contains(PlainKey.accountState)));
        core.close();

        // The note belongs to the moment. The next start says nothing.
        final next = time.wait(phone.start());
        expect((next.session.value as SignedOut).sessionEnded, isFalse);
        next.close();
      });
    });

    test('that fails in another way leaves the session as it is', () {
      inOwnTime((time) {
        final core = signIn(time);
        phone.server
          ..expireAccess()
          ..instead[Operations.refreshTokens] = (request) =>
              request.refuse(ErrorCodes.temporarilyUnavailable);

        expect(
          () => time.wait(core.account.readProfile()),
          throwsA(
            isA<Refusal>().having(
              (refusal) => refusal.code,
              'code',
              ErrorCodes.temporarilyUnavailable,
            ),
          ),
        );
        expect(core.session.value, isA<OpenSession>());

        phone.server.instead.clear();
        expect(time.wait(core.account.readProfile()).name, 'ليلى');
        core.close();
      });
    });

    test('takes the tokens that a service in the background has stored', () {
      inOwnTime((time) {
        final screen = signIn(time);
        final background = time.wait(phone.start());
        phone.server.expireAccess();

        time.wait(background.account.readProfile());
        expect(phone.server.of(Operations.refreshTokens), hasLength(1));

        time.wait(screen.account.readProfile());
        expect(phone.server.of(Operations.refreshTokens), hasLength(1));
        expect(screen.session.value, isA<OpenSession>());
        screen.close();
        background.close();
      });
    });

    test('does not bring back a session that was left in the meantime', () {
      inOwnTime((time) {
        final core = signIn(time);
        phone.server
          ..expireAccess()
          ..delay = const Duration(milliseconds: 100);
        core.account.readProfile().ignore();
        time.elapse(const Duration(milliseconds: 150));
        core.account.signOut().ignore();
        time.elapse(const Duration(seconds: 5));

        expect(core.session.value, isA<SignedOut>());
        expect(phone.secure.values.keys, [SecretKey.deviceId]);
        core.close();
      });
    });
  });

  group('the sign-out', () {
    test('tells the server and removes the tokens', () {
      inOwnTime((time) {
        final core = signIn(time);
        final access = phone.server.tokens!.access;
        time.wait<void>(core.account.signOut());

        expect(phone.server.of(Operations.signOut).single.bearer, access);
        expect(phone.server.tokens, isNull);
        expect((core.session.value as SignedOut).sessionEnded, isFalse);
        expect(phone.secure.values.keys, [SecretKey.deviceId]);
        core.close();
      });
    });

    test('removes the tokens at once without a connection', () {
      inOwnTime((time) {
        final core = signIn(time);
        phone.server
          ..isOnline = false
          ..delay = const Duration(seconds: 8);
        final end = core.account.signOut();
        time.flushMicrotasks();

        expect(core.session.value, isA<SignedOut>());
        expect(phone.secure.values.keys, [SecretKey.deviceId]);
        time.wait<void>(end, time: const Duration(seconds: 8));
        core.close();
      });
    });

    test('ends the session on the server with an old access token too', () {
      inOwnTime((time) {
        final core = signIn(time);
        phone.server.expireAccess();
        time.wait<void>(core.account.signOut());

        expect(phone.server.tokens, isNull);
        expect(phone.secure.values.keys, [SecretKey.deviceId]);
        core.close();
      });
    });

    test('waits for the last work of the session, and only once', () {
      inOwnTime((time) {
        final core = signIn(time);
        var calls = 0;
        core.account.beforeSignOut = () async {
          calls++;
          await Future<void>.delayed(const Duration(seconds: 3));
          // The work can still ask the server.
          await core.client.getRiderProfile();
        };

        final end = core.account.signOut();
        core.account.signOut().ignore();
        time.elapse(const Duration(seconds: 2));
        expect(core.session.value, isA<OpenSession>());

        time.wait<void>(end, time: const Duration(seconds: 1));
        expect(calls, 1);
        expect(core.session.value, isA<SignedOut>());
        expect(phone.server.of(Operations.getRiderProfile), isNotEmpty);
        expect(phone.server.of(Operations.signOut), hasLength(1));
        core.close();
      });
    });

    test('keeps the device identifier', () {
      inOwnTime((time) {
        final core = signIn(time);
        time.wait<void>(core.account.signOut());
        core.close();
        signIn(time).close();

        final devices = {
          for (final request in phone.server.of(Operations.verifyCode))
            (request.body! as Map<String, Object?>)['deviceId'],
        };
        expect(devices, hasLength(1));
      });
    });
  });

  group('a store that cannot be read', () {
    test('is an empty store at the start', () {
      inOwnTime((time) {
        signIn(time).close();
        phone.secure.isBroken = true;
        phone.plain.isBroken = true;

        final core = time.wait(phone.start());
        expect(core.session.value, isA<SignedOut>());
        expect(core.language.value, AppLanguage.arabic);
        core.close();
      });
    });

    test('is an empty store when its content has another form', () {
      inOwnTime((time) {
        for (final content in ['', 'x', '[]', '{"accessToken":"a"}']) {
          phone.secure.values[SecretKey.tokens] = content;
          final core = time.wait(phone.start());
          expect(core.session.value, isA<SignedOut>(), reason: content);
          core.close();
        }
      });
    });
  });

  group('a refusal of any request', () {
    test('with a blocked account ends the session and keeps the words', () {
      inOwnTime((time) {
        final core = signIn(time);
        phone.server.isBlocked = true;

        expect(
          () => time.wait(core.account.readProfile()),
          throwsA(isA<Refusal>()),
        );
        final blocked = core.session.value as AccountBlocked;
        expect(blocked.title, 'الحساب موقوف');
        expect(blocked.detail, contains('تواصل مع الشركة'));
        expect(phone.secure.values.keys, [SecretKey.deviceId]);

        core.leaveBlockedAccount();
        expect((core.session.value as SignedOut).sessionEnded, isFalse);
        core.close();
      });
    });

    test('with a missing registration opens the registration', () {
      inOwnTime((time) {
        final core = signIn(time);
        phone.server.instead[Operations.getRiderProfile] = (request) =>
            request.refuse(ErrorCodes.consentRequired);

        expect(
          () => time.wait(core.account.readProfile()),
          throwsA(isA<Refusal>()),
        );
        expect((core.session.value as OpenSession).isRegistering, isTrue);
        core.close();
      });
    });
  });
}
