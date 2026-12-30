import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

void main() {
  group('a phone number', () {
    test('has the forms of F-01 BR-1, with any digits', () {
      for (final typed in [
        '+963944123456',
        '0944123456',
        ' 0944123456 ',
        '٠٩٤٤١٢٣٤٥٦',
        '۰۹۴۴۱۲۳۴۵۶',
        '+٩٦٣٩٤٤١٢٣٤٥٦',
      ]) {
        expect(
          PhoneNumber.tryParse(typed, prefix: '+9639')?.e164,
          '+963944123456',
          reason: typed,
        );
      }
    });

    test('is refused in every other form', () {
      for (final typed in [
        '',
        '944123456',
        '094412345',
        '09441234567',
        '0112345678',
        '+96394412345',
        '+4915112345678',
        '0944 123456',
        '09441234a6',
      ]) {
        expect(
          PhoneNumber.tryParse(typed, prefix: '+9639'),
          isNull,
          reason: typed,
        );
      }
    });

    test('begins as the setting says', () {
      expect(PhoneNumber.tryParse('0944123456', prefix: '+96394'), isNotNull);
      expect(PhoneNumber.tryParse('0933123456', prefix: '+96394'), isNull);
      expect(PhoneNumber.tryParse('0112345678', prefix: '+963'), isNotNull);
    });

    test('has no text form that shows it', () {
      final number = PhoneNumber.tryParse('0944123456', prefix: '+9639');
      expect('$number', isNot(contains('944')));
    });
  });

  for (final app in AppKind.values) {
    group('the language of the account in the ${app.headerValue} app', () {
      late PlayedPhone phone;

      setUp(() {
        phone = PlayedPhone(app);
        phone.server.name = 'ليلى';
      });

      TaxiCore signIn(FakeAsync time, TaxiCore core) {
        final number = PhoneNumber.tryParse('0944123456', prefix: '+9639')!;
        time
          ..wait(core.account.requestCode(number))
          ..wait<void>(core.account.verifyCode(number, PlayedServer.rightCode));
        return core;
      }

      test('holds without a choice on the phone', () {
        inOwnTime((time) {
          phone.server.language = Language.en;
          final core = signIn(time, time.wait(phone.start()));
          expect(core.language.value, AppLanguage.arabic);

          time.wait(core.account.readProfile());
          expect(core.language.value, AppLanguage.english);
          expect(phone.server.language, Language.en);
          core.close();

          // The next start has it before the network answers.
          final next = time.wait(phone.start());
          expect(next.language.value, AppLanguage.english);
          next.close();
        });
      });

      test('becomes the choice made before the sign-in', () {
        inOwnTime((time) {
          phone.server.language = Language.ar;
          final core = time.wait(phone.start());
          time.wait<void>(core.account.chooseLanguage(AppLanguage.english));
          expect(phone.server.requests, isEmpty);

          signIn(time, core);
          time.wait(core.account.readProfile());
          expect(phone.server.language, Language.en);
          expect(core.language.value, AppLanguage.english);

          // It is sent once, and then the account holds.
          phone.server.language = Language.ar;
          time.wait(core.account.readProfile());
          expect(core.language.value, AppLanguage.arabic);
          core.close();
        });
      });

      test('becomes a choice while signed in at once', () {
        inOwnTime((time) {
          final core = signIn(time, time.wait(phone.start()));
          core.account.chooseLanguage(AppLanguage.english).ignore();
          expect(core.language.value, AppLanguage.english);
          time.elapse(Duration.zero);
          expect(phone.server.language, Language.en);
          core.close();
        });
      });

      test('learns of the last of several quick choices', () {
        inOwnTime((time) {
          final core = signIn(time, time.wait(phone.start()));
          phone.server.delay = const Duration(milliseconds: 200);
          for (final language in [
            AppLanguage.english,
            AppLanguage.arabic,
            AppLanguage.english,
          ]) {
            core.account.chooseLanguage(language).ignore();
            time.elapse(const Duration(milliseconds: 50));
          }
          time.elapse(const Duration(seconds: 2));

          expect(phone.server.language, Language.en);
          expect(core.language.value, AppLanguage.english);
          expect(phone.plain.values, isNot(contains(PlainKey.languageNotSent)));
          core.close();
        });
      });

      test('learns of a choice without a connection later', () {
        inOwnTime((time) {
          phone.server.language = Language.ar;
          final core = signIn(time, time.wait(phone.start()));
          phone.server.isOnline = false;
          time.wait<void>(core.account.chooseLanguage(AppLanguage.english));
          expect(phone.server.language, Language.ar);
          core.close();

          final next = time.wait(phone.start());
          expect(next.language.value, AppLanguage.english);
          phone.server.isOnline = true;
          next.comeToFront();
          time.elapse(Duration.zero);
          expect(phone.server.language, Language.en);
          next.close();
        });
      });

      test('is not undone by an answer from before the choice', () {
        inOwnTime((time) {
          phone.server.language = Language.ar;
          final core = signIn(time, time.wait(phone.start()));
          phone.server.delay = const Duration(milliseconds: 200);
          core.account.readProfile().ignore();
          time.elapse(const Duration(milliseconds: 100));
          core.account.chooseLanguage(AppLanguage.english).ignore();
          time.elapse(const Duration(seconds: 1));

          expect(core.language.value, AppLanguage.english);
          expect(phone.server.language, Language.en);
          core.close();
        });
      });

      test('does not get the choice of the person before', () {
        inOwnTime((time) {
          final core = signIn(time, time.wait(phone.start()));
          phone.server.isOnline = false;
          time
            ..wait<void>(core.account.chooseLanguage(AppLanguage.english))
            ..wait<void>(core.account.signOut());
          phone.server
            ..isOnline = true
            ..language = Language.ar;

          signIn(time, core);
          time.wait(core.account.readProfile());
          expect(phone.server.language, Language.ar);
          expect(core.language.value, AppLanguage.arabic);
          core.close();
        });
      });
    });
  }

  group('the registration of a rider', () {
    late PlayedPhone phone;

    setUp(() => phone = PlayedPhone(AppKind.rider));

    bool isRegistering(TaxiCore core) =>
        (core.session.value as OpenSession).isRegistering;

    test('ends with the last acceptance after the name', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        expect(time.wait(core.account.readConsents()).map(_shortly), [
          (DocumentType.terms, 1, false),
          (DocumentType.privacyPolicy, 1, false),
        ]);

        time.wait<void>(core.account.register('ليلى حداد'));
        final terms = time.wait(core.account.readDocument(DocumentType.terms));
        expect(time.wait(core.account.accept(terms)).map(_shortly), [
          (DocumentType.terms, 1, true),
          (DocumentType.privacyPolicy, 1, false),
        ]);
        expect(isRegistering(core), isTrue);

        final policy = time.wait(
          core.account.readDocument(DocumentType.privacyPolicy),
        );
        time.wait(core.account.accept(policy));
        expect(isRegistering(core), isFalse);
        expect(phone.plain.values[PlainKey.accountState], 'Active');
        core.close();
      });
    });

    test('ends with the name after both acceptances', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        acceptAll(time, core);
        expect(isRegistering(core), isTrue);

        time.wait<void>(core.account.register('ليلى حداد'));
        expect(isRegistering(core), isFalse);
        core.close();
      });
    });

    test('reads a document in the language of the app', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        for (final (type, path) in [
          (DocumentType.terms, 'terms'),
          (DocumentType.privacyPolicy, 'privacy-policy'),
        ]) {
          final arabic = time.wait(core.account.readDocument(type));
          expect(arabic.text, phone.server.documents[type]!.arabic);
          expect((arabic.type, arabic.isSample), (type, true));
          expect(
            phone.server.requests.last.uri.path,
            '/api/v1/public/documents/$path',
          );
        }
        time.wait<void>(core.account.chooseLanguage(AppLanguage.english));
        final english = time.wait(
          core.account.readDocument(DocumentType.terms),
        );
        expect(
          english.text,
          phone.server.documents[DocumentType.terms]!.english,
        );
        core.close();
      });
    });

    test('refuses a version that is not in force any more', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        final shown = time.wait(core.account.readDocument(DocumentType.terms));
        phone.server.documents[DocumentType.terms] = const PlayedDocument(
          2,
          arabic: 'نص ثانٍ',
          english: 'A second text',
        );

        expect(
          () => time.wait(core.account.accept(shown)),
          throwsA(_refusal(ErrorCodes.versionConflict)),
        );
        phone.server.documents.clear();
        expect(
          () => time.wait(core.account.readDocument(DocumentType.terms)),
          throwsA(_refusal(ErrorCodes.notFound)),
        );
        expect(time.wait(core.account.readConsents()).map(_shortly), [
          (DocumentType.terms, null, false),
          (DocumentType.privacyPolicy, null, false),
        ]);
        core.close();
      });
    });
  });

  test('a rider changes the name, and a wrong one changes nothing', () {
    inOwnTime((time) {
      final phone = PlayedPhone(AppKind.rider)..server.name = 'ليلى';
      final core = signIn(time, phone);
      expect(time.wait(core.account.changeName('ليلى حداد')).name, 'ليلى حداد');
      expect(phone.server.requests.last.body, {'name': 'ليلى حداد'});

      expect(
        () => time.wait(core.account.changeName('x')),
        throwsA(_refusal(ErrorCodes.validationFailed)),
      );
      expect(phone.server.name, 'ليلى حداد');
      core.close();
    });
  });

  group('the deletion of an account', () {
    const code = PlayedServer.rightCode;
    final number = PhoneNumber.tryParse('0944123456', prefix: '+9639')!;
    late PlayedPhone phone;
    late LinesOfLog log;

    setUp(() {
      phone = PlayedPhone(AppKind.rider)..server.name = 'ليلى';
      log = LinesOfLog();
    });

    tearDown(() {
      log.stop();
      final text = log.lines.join('\n');
      for (final secret in [...phone.server.allTokens, code, '944123456']) {
        expect(text, isNot(contains(secret)));
      }
    });

    /// Nothing of the account is on the phone, and its next account gets another device.
    void expectForgotten(TaxiCore core) {
      expect((core.session.value as SignedOut).accountDeleted, isTrue);
      expect(phone.secure.values, isEmpty);
      expect(phone.plain.values.keys, isNot(contains(PlainKey.accountState)));
      expect(phone.server.of(Operations.signOut), isEmpty);
      expect(log.lines, contains('taxi: accountDeleted'));
    }

    test('with a session needs no number, and forgets everything', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        final device = phone.secure.values[SecretKey.deviceId];
        time.wait(core.account.requestDeletionCode());
        expect(phone.server.requests.last.operation.id, 'RequestDeletionCode');
        expect(phone.server.requests.last.body, isNull);
        expect(
          () => time.wait<void>(core.account.deleteAccount('111111')),
          throwsA(_refusal(ErrorCodes.codeWrong)),
        );
        expect(core.session.value, isA<OpenSession>());

        time.wait<void>(core.account.deleteAccount(code));

        expect(phone.server.requests.last.body, {'code': code});
        expect(phone.server.deletedAccounts, 1);
        expectForgotten(core);
        // The notice belongs to the moment. The next start says nothing.
        core.close();
        final next = signIn(time, phone);
        expect((next.session.value as OpenSession).isRegistering, isTrue);
        expect(phone.secure.values[SecretKey.deviceId], isNot(device));
        next.close();
        final last = time.wait(phone.start());
        time.wait<void>(last.account.signOut());
        expect((last.session.value as SignedOut).accountDeleted, isFalse);
        last.close();
      });
    });

    test('of a blocked account takes the number', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        phone.server.isBlocked = true;
        expect(
          () => time.wait(core.account.readProfile()),
          throwsA(isA<Refusal>()),
        );
        expect(core.session.value, isA<AccountBlocked>());

        time.wait(core.account.requestDeletionCode(phone: number));
        expect(phone.server.requests.last.body, {'phone': '+963944123456'});
        expect(phone.server.requests.last.bearer, isNull);
        time.wait<void>(core.account.deleteAccount(code, phone: number));

        expect(phone.server.requests.last.body, {
          'phone': '+963944123456',
          'code': code,
        });
        expectForgotten(core);
        core.close();
      });
    });

    test('is refused while a trip is open, and with another code', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        phone.server.hasOpenTrip = true;
        time.wait(core.account.requestDeletionCode());
        for (final refusal in [
          ErrorCodes.openTripExists,
          // The right code was used up.
          ErrorCodes.codeExpired,
        ]) {
          expect(
            () => time.wait<void>(core.account.deleteAccount(code)),
            throwsA(_refusal(refusal)),
          );
        }
        time.wait(core.account.requestCode(number));
        expect(
          () => time.wait<void>(core.account.deleteAccount(code)),
          throwsA(_refusal(ErrorCodes.codeExpired)),
        );
        expect(core.session.value, isA<OpenSession>());
        core.close();
      });
    });

    test('whose answer was lost ends with the session', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        time.wait(core.account.requestDeletionCode());
        phone.server.endSession();

        expect(
          () => time.wait<void>(core.account.deleteAccount(code)),
          throwsA(_refusal(ErrorCodes.sessionExpired)),
        );
        final state = core.session.value as SignedOut;
        expect((state.sessionEnded, state.accountDeleted), (true, false));
        core.close();
      });
    });

    test('does not leave a choice of the language to the next account', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        time.wait(core.account.requestDeletionCode());
        phone.server.instead[Operations.changeRiderProfile] = (request) =>
            request.refuse(ErrorCodes.temporarilyUnavailable);
        time
          ..wait<void>(core.account.chooseLanguage(AppLanguage.english))
          ..wait<void>(core.account.deleteAccount(code));
        expect(phone.plain.values, isNot(contains(PlainKey.languageNotSent)));
        core.close();
      });
    });
  });
}

(DocumentType, int?, bool) _shortly(DocumentConsent consent) =>
    (consent.type, consent.numberInForce, consent.isAccepted);

Matcher _refusal(String code) =>
    isA<Refusal>().having((refusal) => refusal.code, 'code', code);
