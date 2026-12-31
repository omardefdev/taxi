import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_rider/components/name_form.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

void main() {
  for (final language in AppLanguage.values) {
    group('in ${language.name}', () {
      PlayedRiderApp play(WidgetTester tester) {
        final app = PlayedRiderApp(tester);
        preparePhone(app, language);
        return app;
      }

      String textOf(PlayedRiderApp app, DocumentType type) {
        final document = app.server.documents[type]!;
        final text = language == AppLanguage.arabic
            ? document.arabic
            : document.english;
        return text.split('\n').first;
      }

      testWidgets('a new rider goes from the name through both documents', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        await app.signIn();
        expect(find.text(app.texts.registration), findsOneWidget);
        await app.giveName();

        expect(find.text(app.texts.terms), findsOneWidget);
        expect(find.text(textOf(app, DocumentType.terms)), findsOneWidget);
        expect(find.text(app.texts.sampleText), findsOneWidget);
        await app.agree();
        expect(find.text(app.texts.privacyPolicy), findsOneWidget);
        expect(
          find.text(textOf(app, DocumentType.privacyPolicy)),
          findsOneWidget,
        );
        await app.agree();

        expect(find.byType(MainMapScreen), findsOneWidget);
        final accepted = app.server.of(Operations.acceptDocument);
        expect(accepted.map((request) => request.body), [
          {'type': 'Terms', 'number': 1},
          {'type': 'PrivacyPolicy', 'number': 1},
        ]);
        expect(accepted.map((request) => request.language).toSet(), {
          language.code,
        });
        await app.start();
        expect(find.byType(MainMapScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('the button does nothing before the text is there', (
        tester,
      ) async {
        final app = play(tester);
        app.server.instead[Operations.registerRider] = (request) {
          // The name is taken, and the text does not come yet.
          app.server
            ..instead.clear()
            ..hold();
          return PlayedAnswer.json(
            RiderProfile(
              accountState: AccountState.registering,
              name: PlayedRiderApp.name,
              language: language.inInterface,
            ),
          );
        };
        await app.continueRegistration(name: null);
        await app.typeName(PlayedRiderApp.name);
        await tester.tap(find.text(app.texts.goOn));
        for (var frame = 0; frame < 5; frame++) {
          await tester.pump(Duration.zero);
        }

        expect(find.text(app.texts.terms), findsOneWidget);
        expect(find.text(textOf(app, DocumentType.terms)), findsNothing);
        expect(app.button.onPressed, isNull);
        await tester.tap(find.text(app.texts.accept));
        await tester.pump();
        expect(app.server.of(Operations.acceptDocument), isEmpty);

        app.server.letGo();
        await tester.pumpAndSettle();
        expect(find.text(textOf(app, DocumentType.terms)), findsOneWidget);
        expect(app.button.onPressed, isNotNull);
        // Below the last line.
        expect(
          tester.getTopLeft(find.byType(MainButton)).dy,
          greaterThan(
            tester.getBottomLeft(find.textContaining(_lastLine(language))).dy,
          ),
        );
        await app.agree();
        expect(find.text(app.texts.privacyPolicy), findsOneWidget);
        await app.stop();
      });

      testWidgets('the switch of the language brings the other text', (
        tester,
      ) async {
        final app = play(tester);
        await app.continueRegistration();
        final before = textOf(app, DocumentType.terms);
        await app.switchLanguage();

        final PlayedDocument(:arabic, :english) =
            app.server.documents[DocumentType.terms]!;
        final after = language == AppLanguage.arabic ? english : arabic;
        expect(find.text(before), findsNothing);
        expect(find.text(after.split('\n').first), findsOneWidget);
        await app.agree();
        expect(
          app.server.of(Operations.acceptDocument).single.language,
          isNot(language.code),
        );
        await app.stop();
      });

      testWidgets('a version that changed meanwhile is read before the yes', (
        tester,
      ) async {
        final app = play(tester);
        await app.continueRegistration();
        app.server.documents[DocumentType.terms] = secondTerms;
        await app.agree();

        expect(find.text(app.texts.documentChanged), findsOneWidget);
        expect(
          find.text(
            language == AppLanguage.arabic
                ? secondTerms.arabic
                : secondTerms.english,
          ),
          findsOneWidget,
        );
        // It is a text of the company, and has no mark.
        expect(find.text(app.texts.sampleText), findsNothing);
        expect(find.byType(FailureNotice), findsNothing);
        expect(app.server.accepted, isEmpty);

        await app.agree();
        expect(app.server.accepted, {DocumentType.terms: 2});
        expect(find.text(app.texts.privacyPolicy), findsOneWidget);
        expect(find.text(app.texts.documentChanged), findsNothing);
        await app.stop();
      });

      testWidgets('the text of before goes while the other one is read', (
        tester,
      ) async {
        final app = play(tester);
        await app.continueRegistration();
        app.server.instead[Operations.acceptDocument] = (request) {
          app.server.hold();
          return request.refuse(ErrorCodes.versionConflict);
        };
        await tester.tap(find.text(app.texts.accept));
        for (var frame = 0; frame < 5; frame++) {
          await tester.pump(Duration.zero);
        }

        expect(find.text(app.texts.documentChanged), findsOneWidget);
        expect(find.text(textOf(app, DocumentType.terms)), findsNothing);
        expect(app.button.onPressed, isNull);
        await app.stop();
      });

      testWidgets('without a version in force nobody can agree', (
        tester,
      ) async {
        final app = play(tester);
        final terms = app.server.documents.remove(DocumentType.terms)!;
        await app.continueRegistration();

        expect(find.text(app.texts.documentMissing), findsOneWidget);
        expect(app.button.onPressed, isNull);
        app.server.documents[DocumentType.terms] = terms;
        await app.tap(app.texts.tryAgain);
        expect(find.text(textOf(app, DocumentType.terms)), findsOneWidget);
        expect(app.button.onPressed, isNotNull);
        await app.stop();
      });

      testWidgets('without an answer the text can be read again', (
        tester,
      ) async {
        final app = play(tester);
        app.server.instead[Operations.getDocument] = (request) =>
            request.refuse(ErrorCodes.temporarilyUnavailable);
        await app.continueRegistration();
        expect(find.byType(FailureNotice), findsOneWidget);
        expect(app.button.onPressed, isNull);

        app.server
          ..instead.clear()
          ..isOnline = false;
        await app.tap(app.texts.tryAgain);
        expect(find.text(app.texts.noConnection), findsOneWidget);
        expect(app.button.onPressed, isNull);

        app.server.isOnline = true;
        await app.tap(app.texts.tryAgain);
        app.server.isOnline = false;
        await app.agree();
        expect(find.text(app.texts.noConnection), findsOneWidget);
        expect(find.text(textOf(app, DocumentType.terms)), findsOneWidget);

        app.server.isOnline = true;
        await app.agree();
        expect(find.text(app.texts.privacyPolicy), findsOneWidget);
        await app.stop();
      });

      testWidgets('nobody has to finish: the sign-out and the deletion', (
        tester,
      ) async {
        final app = play(tester);
        for (final name in [null, PlayedRiderApp.name]) {
          app.server.accountState = null;
          await app.continueRegistration(name: name);
          expect(find.byType(NameForm), findsNWidgets(name == null ? 1 : 0));
          await app.openDeletion();
          expect(find.text(app.texts.deletionGoes), findsOneWidget);
          await app.tap(app.texts.keepAccount);
          expect(
            find.text(name == null ? app.texts.registration : app.texts.terms),
            findsOneWidget,
          );
          await app.tap(app.texts.otherNumber);
          expect(find.byType(PhoneField), findsOneWidget);
          expect(app.server.tokens, isNull);
        }

        await app.continueRegistration();
        await app.openDeletion();
        await app.tap(app.texts.sendCode);
        await app.typeDeletionCode();
        expect(find.text(app.texts.accountDeleted), findsOneWidget);
        expect(app.server.deletedAccounts, 1);
        await app.stop();
      });
    });
  }

  testWidgets('a registration goes on at the step that is missing', (
    tester,
  ) async {
    const both = [DocumentType.terms, DocumentType.privacyPolicy];
    for (final (name, accepted, title) in [
      (null, <DocumentType>[], 'إكمال التسجيل'),
      (null, both, 'إكمال التسجيل'),
      (PlayedRiderApp.name, <DocumentType>[], 'شروط الاستخدام'),
      (PlayedRiderApp.name, [DocumentType.privacyPolicy], 'شروط الاستخدام'),
      (PlayedRiderApp.name, [DocumentType.terms], 'سياسة الخصوصية'),
    ]) {
      final app = PlayedRiderApp(tester);
      preparePhone(app, AppLanguage.arabic);
      await app.continueRegistration(name: name, accepted: accepted);
      expect(find.text(title), findsOneWidget);
      // The same after a start.
      await app.start();
      expect(find.text(title), findsOneWidget);
      if (name == null) {
        await app.giveName();
      }
      while (find.text('أوافق').evaluate().isNotEmpty) {
        await app.agree();
      }
      expect(find.byType(MainMapScreen), findsOneWidget);
      expect(
        app.server.of(Operations.acceptDocument),
        hasLength(both.length - accepted.length),
      );
      await app.stop();
    }
  });

  testWidgets('a step that the phone does not know of is read again', (
    tester,
  ) async {
    final app = PlayedRiderApp(tester);
    preparePhone(app, AppLanguage.arabic);
    await app.continueRegistration(
      name: null,
      accepted: [DocumentType.terms, DocumentType.privacyPolicy],
    );
    app.server.documents[DocumentType.terms] = secondTerms;
    await app.giveName();

    expect(find.text(secondTerms.arabic), findsOneWidget);
    await app.agree();
    expect(find.byType(MainMapScreen), findsOneWidget);
    await app.stop();
  });

  testWidgets('a long document is there from its first line to its last', (
    tester,
  ) async {
    final app = PlayedRiderApp(tester);
    preparePhone(app, AppLanguage.arabic);
    final lines = [for (var line = 1; line <= 300; line++) 'فقرة $line'];
    for (final type in [DocumentType.terms, DocumentType.privacyPolicy]) {
      app.server.documents[type] = PlayedDocument(
        1,
        arabic: lines.join('\n\n'),
        english: 'The other text',
      );
    }
    await app.continueRegistration();
    expect(find.text(lines.last), findsOneWidget);
    expect(find.text(lines.first).hitTestable(), findsOneWidget);
    expect(find.text('أوافق').hitTestable(), findsNothing);

    // Another version begins at its first line, with the notice above it, and so does the text in
    // another language.
    app.server.documents[DocumentType.terms] = PlayedDocument(
      2,
      arabic: lines.join('\n'),
      english: lines.reversed.join('\n'),
    );
    await app.agree();
    expect(find.text(app.texts.documentChanged).hitTestable(), findsOneWidget);
    expect(find.text(lines.first).hitTestable(), findsOneWidget);
    await tester.ensureVisible(find.text(lines.last));
    await tester.pumpAndSettle();
    await app.switchLanguage();
    expect(find.text(lines.last).hitTestable(), findsOneWidget);
    await app.switchLanguage();

    // The next document begins at its first line too.
    await app.agree();
    expect(find.text('سياسة الخصوصية').hitTestable(), findsOneWidget);
    expect(find.text(lines.first).hitTestable(), findsOneWidget);
    await app.stop();
  });
}

String _lastLine(AppLanguage language) =>
    language == AppLanguage.arabic ? 'الفقرة الأخيرة' : 'The last paragraph';
