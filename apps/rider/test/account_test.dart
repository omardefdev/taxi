import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// The profile, the deletion of the account, and the screen of a blocked account (S-R-16).
void main() {
  for (final language in AppLanguage.values) {
    group('in ${language.name}', () {
      PlayedRiderApp play(WidgetTester tester) {
        final app = PlayedRiderApp(tester);
        preparePhone(app, language);
        return app;
      }

      Future<void> openDeletion(PlayedRiderApp app) async {
        await app.enter();
        await app.openProfile();
        await app.openDeletion();
      }

      testWidgets('the profile changes the name, and refuses a wrong one', (
        tester,
      ) async {
        final app = play(tester);
        await app.enter();
        await app.openProfile();
        expect(find.widgetWithText(TextField, PlayedRiderApp.name), findsOne);
        expect(app.button.onPressed, isNull, reason: 'Nothing is new');

        await app.typeName('x');
        await app.tap(app.texts.saveName);
        expect(
          find.textContaining(
            language == AppLanguage.arabic ? 'من 2 إلى 60' : '2 to 60',
          ),
          findsOneWidget,
        );
        expect(app.server.name, PlayedRiderApp.name);
        await app.typeName('  ');
        await app.tap(app.texts.saveName);
        expect(find.text(app.texts.nameMissing), findsOneWidget);
        expect(app.server.of(Operations.changeRiderProfile), hasLength(1));

        await app.typeName('سارة حداد');
        await app.tap(app.texts.saveName);
        expect(find.text(app.texts.nameSaved), findsOneWidget);
        expect(app.server.name, 'سارة حداد');
        expect(app.button.onPressed, isNull);

        // The next look at it has the new one.
        await tester.tap(find.byType(BackButton));
        await tester.pumpAndSettle();
        await app.openProfile();
        expect(find.widgetWithText(TextField, 'سارة حداد'), findsOneWidget);
        await app.stop();
      });

      testWidgets('the profile changes the language, and signs out', (
        tester,
      ) async {
        final app = play(tester);
        await app.enter();
        await app.openProfile();
        final other = language == AppLanguage.arabic
            ? AppLanguage.english
            : AppLanguage.arabic;
        await app.tap(
          other == AppLanguage.arabic ? app.texts.arabic : app.texts.english,
        );
        expect(app.core.language.value, other);
        expect(app.server.language, other.inInterface);
        expect(find.text(app.texts.saveName), findsOneWidget);

        await app.tap(app.texts.signOut);
        expect(find.byType(PhoneField), findsOneWidget);
        expect(find.byType(Notice), findsNothing);
        await app.stop();
      });

      testWidgets('the profile says why it cannot be read, and tries again', (
        tester,
      ) async {
        final app = play(tester);
        await app.enter();
        app.server.isOnline = false;
        await app.start();
        await app.openProfile();
        expect(find.text(app.texts.noConnection), findsOneWidget);
        // What needs no answer is there all the same.
        expect(find.text(app.texts.signOut), findsOneWidget);
        expect(find.text(app.texts.deleteAccount), findsOneWidget);

        app.server.isOnline = true;
        await app.tap(app.texts.tryAgain);
        expect(find.text(app.texts.saveName), findsOneWidget);
        await app.stop();
      });

      testWidgets('the deletion says what goes and what stays, then deletes', (
        tester,
      ) async {
        final app = play(tester);
        await openDeletion(app);
        for (final words in [
          app.texts.deletionGoes,
          app.texts.deletionStays,
          app.texts.deletionNewAccount,
          app.texts.deletionIsFinal,
        ]) {
          expect(find.text(words), findsOneWidget);
        }
        // The account has its number.
        expect(find.byType(PhoneField), findsNothing);
        expect(find.byType(CodeField), findsNothing);
        expect(app.server.of(Operations.requestDeletionCode), isEmpty);

        await app.tap(app.texts.sendCode);
        expect(find.text(app.texts.codeSentToAccount), findsOneWidget);
        expect(app.button.onPressed, isNull);
        await app.typeDeletionCode('111111');
        expect(find.text(app.texts.attemptsLeft(4)), findsOneWidget);
        expect(app.server.deletedAccounts, 0);
        await app.typeDeletionCode();

        expect(app.server.deletedAccounts, 1);
        expect(find.byType(PhoneField), findsOneWidget);
        expect(find.text(app.texts.accountDeleted), findsOneWidget);
        expect(app.server.of(Operations.signOut), isEmpty);
        expect(app.phone.secure.values, isEmpty);

        // Once: the next start says nothing.
        await app.start();
        expect(find.byType(PhoneField), findsOneWidget);
        expect(find.byType(Notice), findsNothing);
        // The number is new for the server.
        await app.signIn();
        expect(find.text(app.texts.registration), findsOneWidget);
        await app.stop();
      });

      testWidgets('an ended code of a deletion brings a new one', (
        tester,
      ) async {
        final app = play(tester);
        await openDeletion(app);
        app.server.newCodeInSeconds = 150;
        await app.tap(app.texts.sendCode);
        await tester.pump(const Duration(seconds: 121));
        await tester.pumpAndSettle();

        expect(find.text(app.texts.codeEnded), findsOneWidget);
        expect(find.text(app.texts.newCodeIn('0:29')), findsOneWidget);
        expect(app.button.onPressed, isNull);
        await tester.pump(const Duration(seconds: 29));
        await tester.pumpAndSettle();
        await app.tap(app.texts.newCode);
        expect(app.server.of(Operations.requestDeletionCode), hasLength(2));

        // Five wrong ones end it too.
        for (var wrong = 0; wrong < 5; wrong++) {
          await app.typeDeletionCode('111111');
        }
        expect(find.text(app.texts.codeEnded), findsOneWidget);
        expect(app.server.deletedAccounts, 0);
        await app.stop();
      });

      testWidgets('the limit of the messages has its pause', (tester) async {
        final app = play(tester);
        await openDeletion(app);
        app.server.instead[Operations.requestDeletionCode] = (request) =>
            request.refuse(
              ErrorCodes.rateLimited,
              retryAfter: const Duration(seconds: 90),
            );
        await app.tap(app.texts.sendCode);
        expect(find.text(app.texts.tryAgainIn('1:30')), findsOneWidget);
        expect(find.byType(CodeField), findsNothing);
        await tester.pump(const Duration(seconds: 90));

        app.server
          ..instead.clear()
          ..isOnline = false;
        await app.tap(app.texts.sendCode);
        expect(find.text(app.texts.noConnection), findsOneWidget);
        app.server.isOnline = true;
        await app.tap(app.texts.sendCode);
        app.server.isOnline = false;
        await app.typeDeletionCode();
        expect(find.text(app.texts.noConnection), findsOneWidget);
        expect(find.byType(CodeField), findsOneWidget);
        await app.stop();
      });

      testWidgets('an open trip keeps the account, and the way begins again', (
        tester,
      ) async {
        final app = play(tester);
        app.server.hasOpenTrip = true;
        await openDeletion(app);
        await app.tap(app.texts.sendCode);
        await app.typeDeletionCode();

        expect(
          find
              .text(
                language == AppLanguage.arabic
                    ? 'لديك رحلة مفتوحة'
                    : 'You have an open trip',
              )
              .hitTestable(),
          findsOneWidget,
        );
        expect(find.byType(CodeField), findsNothing);
        expect(app.server.deletedAccounts, 0);

        app.server.hasOpenTrip = false;
        await app.tap(app.texts.sendCode);
        expect(find.byType(FailureNotice), findsNothing);
        await app.typeDeletionCode();
        expect(find.text(app.texts.accountDeleted), findsOneWidget);
        await app.stop();
      });

      testWidgets('a rider can keep the account at every step', (tester) async {
        final app = play(tester);
        await openDeletion(app);
        await app.tap(app.texts.keepAccount);
        expect(find.text(app.texts.saveName), findsOneWidget);
        await app.openDeletion();
        await app.tap(app.texts.sendCode);
        // The way out of the app and back changes nothing.
        await app.leaveAndComeBack();
        expect(find.byType(CodeField), findsOneWidget);
        await app.tap(app.texts.keepAccount);
        expect(find.text(app.texts.saveName), findsOneWidget);

        // Nothing of the code is left.
        await app.openDeletion();
        expect(find.byType(CodeField), findsNothing);
        expect(find.text(app.texts.sendCode), findsOneWidget);
        expect(app.server.deletedAccounts, 0);
        await app.stop();
      });

      testWidgets('a blocked rider deletes with the number', (tester) async {
        final app = play(tester);
        await app.beBlocked();
        expect(find.byType(HelpButton), findsOneWidget);
        await app.openDeletion();
        expect(find.text(app.texts.deletionNewAccount), findsOneWidget);
        expect(find.byType(PhoneField), findsOneWidget);
        await app.sendNumber('0112');
        expect(app.server.of(Operations.requestDeletionCodeOfNumber), isEmpty);

        await app.sendNumber();
        expect(find.textContaining(PlayedApp.numberInFull), findsOneWidget);
        await app.typeDeletionCode('111111');
        expect(find.text(app.texts.attemptsLeft(4)), findsOneWidget);
        await app.typeDeletionCode();

        expect(app.server.of(Operations.deleteAccountOfNumber).last.body, {
          'phone': PlayedApp.numberInFull,
          'code': PlayedServer.rightCode,
        });
        expect(app.server.of(Operations.deleteAccount), isEmpty);
        expect(find.text(app.texts.accountDeleted), findsOneWidget);
        await app.stop();
      });

      testWidgets('a blocked rider goes back to the screen of the block', (
        tester,
      ) async {
        final app = play(tester);
        await app.beBlocked();
        await app.openDeletion();
        await app.tap(app.texts.keepAccount);
        expect(find.text(app.texts.otherNumber), findsOneWidget);
        await app.tap(app.texts.otherNumber);
        expect(find.byType(PhoneField), findsOneWidget);
        expect(find.byType(Notice), findsNothing);
        await app.stop();
      });
    });
  }

  testWidgets('a block during the deletion leads to its screen', (
    tester,
  ) async {
    final app = PlayedRiderApp(tester);
    preparePhone(app, AppLanguage.arabic);
    await app.enter();
    await app.openProfile();
    await app.openDeletion();
    app.server.isBlocked = true;
    await app.tap('إرسال الرمز');

    expect(find.text('الحساب موقوف'), findsOneWidget);
    await app.openDeletion();
    expect(find.byType(PhoneField), findsOneWidget);
    await app.stop();
  });

  testWidgets('a deletion whose answer was lost ends with the session', (
    tester,
  ) async {
    final app = PlayedRiderApp(tester);
    preparePhone(app, AppLanguage.arabic);
    await app.enter();
    await app.openProfile();
    await app.openDeletion();
    await app.tap('إرسال الرمز');
    app.server.endSession();
    await app.typeDeletionCode();

    expect(find.text('انتهت الجلسة'), findsOneWidget);
    expect(find.text('حُذف الحساب'), findsNothing);
    await app.stop();
  });
}
