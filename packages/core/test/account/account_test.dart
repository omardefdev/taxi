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
}
