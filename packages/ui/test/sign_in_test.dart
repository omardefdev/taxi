import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'support.dart';

void main() {
  for (final parts in bothApps) {
    group('the ${parts.app.headerValue} app', () {
      PlayedApp play(WidgetTester tester) =>
          PlayedApp(tester, parts)..server.name = 'ليلى حداد';

      MainButton button(WidgetTester tester) =>
          tester.widget(find.byType(MainButton));

      testWidgets('takes a number with Arabic-Indic digits', (tester) async {
        final app = play(tester);
        await app.start();
        expect(button(tester).onPressed, isNull);
        await app.sendNumber('٠٩٤٤ ١٢٣ ٤٥٦');

        expect(app.server.of(Operations.requestCode).single.body, {
          'phone': PlayedApp.numberInFull,
        });
        expect(find.byType(CodeField), findsOneWidget);
        // From left to right, inside of an Arabic sentence.
        expect(
          find.text('أرسلنا الرمز إلى \u2066+963944123456\u2069'),
          findsOneWidget,
        );
        await app.stop();
      });

      testWidgets('explains a wrong number, and asks nobody', (tester) async {
        final app = play(tester);
        await app.start();
        await app.sendNumber('0112345678');

        expect(find.textContaining('هذا الرقم غير صحيح'), findsOneWidget);
        expect(find.textContaining('0912345678'), findsOneWidget);
        expect(app.server.of(Operations.requestCode), isEmpty);

        await tester.enterText(find.byType(PhoneField), '09');
        await tester.pump();
        expect(find.textContaining('هذا الرقم غير صحيح'), findsNothing);
        await app.stop();
      });

      testWidgets('takes a code with Arabic-Indic digits', (tester) async {
        final app = play(tester);
        await app.start();
        await app.sendNumber();
        expect(button(tester).onPressed, isNull);
        await app.sendCode('٤٨٢٩١٥');

        expect(find.byType(TemporaryHomeScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('shows the attempts that a wrong code leaves', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        await app.sendNumber();
        await app.sendCode('111111');

        expect(find.text('الرمز غير صحيح'), findsOneWidget);
        expect(find.text('المحاولات المتبقية: 4'), findsOneWidget);
        expect(
          tester
              .widget<EditableText>(find.byType(EditableText))
              .controller
              .text,
          isEmpty,
        );

        for (var wrong = 0; wrong < 3; wrong++) {
          await app.sendCode('111111');
        }
        expect(find.text('المحاولات المتبقية: 1'), findsOneWidget);
        await app.sendCode('111111');
        expect(find.textContaining('انتهت صلاحية الرمز'), findsOneWidget);
        expect(find.textContaining('المحاولات المتبقية'), findsNothing);
        await app.tap('رمز جديد');
        await app.sendCode();
        expect(find.byType(TemporaryHomeScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('offers a new code when the time is over, and not before', (
        tester,
      ) async {
        final app = play(tester);
        app.server.newCodeInSeconds = 150;
        await app.start();
        await app.sendNumber();

        expect(find.text('الوقت المتبقي: 2:00'), findsOneWidget);
        await tester.pump(const Duration(seconds: 1));
        expect(find.text('الوقت المتبقي: 1:59'), findsOneWidget);
        for (var second = 0; second < 118; second++) {
          await tester.pump(const Duration(seconds: 1));
        }
        expect(find.text('الوقت المتبقي: 0:01'), findsOneWidget);
        expect(find.textContaining('رمز جديد'), findsNothing);

        await tester.pump(const Duration(seconds: 1));
        expect(find.textContaining('انتهت صلاحية الرمز'), findsOneWidget);
        expect(find.text('رمز جديد بعد 0:30'), findsOneWidget);
        expect(button(tester).onPressed, isNull);
        for (var second = 0; second < 30; second++) {
          await tester.pump(const Duration(seconds: 1));
        }
        await app.tap('رمز جديد');

        expect(app.server.of(Operations.requestCode), hasLength(2));
        expect(find.text('الوقت المتبقي: 2:00'), findsOneWidget);
        await app.sendCode();
        expect(find.byType(TemporaryHomeScreen), findsOneWidget);
        await app.stop();
      });

      testWidgets('offers a new code when the server says that it ended', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        await app.sendNumber();
        app.server.instead[Operations.verifyCode] = (request) =>
            request.refuse(ErrorCodes.codeExpired);
        await app.sendCode();

        expect(find.byType(Notice), findsOneWidget);
        expect(button(tester).label, 'رمز جديد');
        expect(button(tester).onPressed, isNotNull);
        await app.stop();
      });

      testWidgets('shows the time of a limit, and does not ask before it', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        app.server.instead[Operations.requestCode] = (request) =>
            request.refuse(
              ErrorCodes.rateLimited,
              retryAfter: const Duration(seconds: 90),
            );
        await app.sendNumber();

        expect(find.text('طلبات كثيرة'), findsOneWidget);
        expect(find.text('يمكنك المحاولة بعد 1:30'), findsOneWidget);
        await tester.pump(const Duration(seconds: 30));
        expect(find.text('يمكنك المحاولة بعد 1:00'), findsOneWidget);
        await app.tap('إرسال الرمز');
        expect(find.textContaining('يمكنك المحاولة بعد'), findsOneWidget);
        expect(app.server.of(Operations.requestCode), hasLength(1));

        app.server.instead.clear();
        await tester.pump(const Duration(seconds: 60));
        expect(find.textContaining('يمكنك المحاولة بعد'), findsNothing);
        await app.tap('إرسال الرمز');
        expect(find.byType(CodeField), findsOneWidget);
        await app.stop();
      });

      testWidgets('shows a blocked account its screen, and a way back', (
        tester,
      ) async {
        final app = play(tester);
        app.server
          ..isBlocked = true
          ..settings['cfg.app.support_phone'] = '+963112345678';
        await app.start();
        await app.signIn();

        expect(find.text('الحساب موقوف'), findsOneWidget);
        expect(find.textContaining('تواصل مع الشركة'), findsOneWidget);
        expect(find.byType(HelpButton), findsOneWidget);
        expect(app.phone.secure.values.keys, [SecretKey.deviceId]);

        await app.tap('الدخول برقم آخر');
        expect(find.byType(PhoneField), findsOneWidget);
        await app.stop();
      });

      testWidgets('notices a block from the home as well', (tester) async {
        final app = play(tester);
        await app.start();
        await app.signIn();
        app.server.isBlocked = true;
        await app.start();

        expect(find.text('الحساب موقوف'), findsOneWidget);
        await app.stop();
      });

      testWidgets('shows the sign-in with a note when the session ended', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        await app.signIn();
        app.server.endSession();
        await app.start();

        expect(find.textContaining('انتهت الجلسة'), findsOneWidget);
        expect(find.byType(PhoneField), findsOneWidget);
        await app.stop();
      });

      testWidgets('opens without the network, and shows it on the home', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        await app.signIn();
        app.server.isOnline = false;
        await app.start();
        expect(find.byType(TemporaryHomeScreen), findsOneWidget);
        expect(find.text('لا يوجد اتصال'), findsOneWidget);

        app.server.isOnline = true;
        await app.tap('إعادة المحاولة');
        expect(find.textContaining('ليلى حداد'), findsOneWidget);
        await app.stop();
      });

      testWidgets('says why a code was not sent, and tries again', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        app.server.isOnline = false;
        await app.sendNumber();
        expect(find.text('لا يوجد اتصال'), findsOneWidget);
        expect(app.server.of(Operations.requestCode), hasLength(1));

        app.server
          ..isOnline = true
          ..instead[Operations.requestCode] = (request) =>
              request.refuse(ErrorCodes.temporarilyUnavailable);
        await app.tap('إرسال الرمز');
        expect(find.text('الخدمة غير متاحة مؤقتاً'), findsOneWidget);
        expect(find.textContaining('رقم التتبع'), findsNothing);

        app.server.instead.clear();
        await app.tap('إرسال الرمز');
        expect(find.byType(CodeField), findsOneWidget);
        await app.stop();
      });

      testWidgets('shows the trace of a code that it does not know', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        for (final code in ['common.unexpected_error', 'trips.new_reason']) {
          app.server.instead[Operations.requestCode] = (request) =>
              request.refuse(code);
          await app.sendNumber();
          expect(find.text('حدث خطأ غير متوقع'), findsOneWidget);
          expect(find.textContaining(PlayedServer.traceId), findsOneWidget);
        }

        app.server.instead[Operations.requestCode] = (_) =>
            PlayedAnswer.page(502, '<html>Bad gateway</html>');
        await app.sendNumber();
        expect(find.text('حدث خطأ غير متوقع'), findsOneWidget);
        expect(find.textContaining('html'), findsNothing);
        await app.stop();
      });

      testWidgets('offers the help once when the home cannot be read', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        await app.signIn();
        for (final operation in [
          Operations.getRiderProfile,
          Operations.getDriverProfile,
        ]) {
          app.server.instead[operation] = (request) =>
              request.refuse('common.unexpected_error');
        }
        app.server.settings[Settings.supportPhone.key] = '+963112345678';
        await app.start();

        expect(find.textContaining(PlayedServer.traceId), findsOneWidget);
        expect(find.byType(HelpButton), findsOneWidget);
        await app.stop();
      });

      testWidgets('leaves nothing of the code when the number is changed', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        await app.sendNumber();
        await app.tap('تغيير الرقم');
        expect(find.byType(CodeField), findsNothing);
        await app.sendNumber('0933000111');

        expect(find.textContaining('+963933000111'), findsOneWidget);
        expect(app.server.of(Operations.requestCode), hasLength(2));
        await app.stop();
      });

      testWidgets('changes its texts and its direction at once', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        await tester.enterText(find.byType(PhoneField), '0944');
        await app.switchLanguage();

        expect(find.text('Send the code'), findsOneWidget);
        expect(
          Directionality.of(tester.element(find.text('Send the code'))),
          TextDirection.ltr,
        );
        expect(find.text('0944'), findsOneWidget);

        await app.start();
        expect(find.text('Send the code'), findsOneWidget);
        await app.switchLanguage();
        expect(find.text('إرسال الرمز'), findsOneWidget);
        await app.stop();
      });

      testWidgets('has no memory and no help of the keyboard in its fields', (
        tester,
      ) async {
        final app = play(tester);
        await app.start();
        EditableText field() => tester.widget(find.byType(EditableText));
        void expectNoMemory() {
          expect(field().autofillHints, isNull);
          expect(field().autocorrect, isFalse);
          expect(field().enableSuggestions, isFalse);
          expect(field().enableIMEPersonalizedLearning, isFalse);
          expect(field().textDirection, TextDirection.ltr);
        }

        expectNoMemory();
        await app.sendNumber();
        expectNoMemory();
        expect(field().obscureText, isTrue);
        expect(field().enableInteractiveSelection, isFalse);
        expect(field().keyboardType, TextInputType.number);

        // Nothing that is painted holds a digit of it, also not for a moment.
        await tester.enterText(find.byType(CodeField), '4829');
        await tester.pump();
        expect(tester.widget<Opacity>(_overCode).opacity, 0);
        expect(find.byIcon(Icons.circle), findsNWidgets(4));
        expect(
          find.byWidgetPredicate(
            (widget) =>
                widget is RichText &&
                widget.text.toPlainText().contains(RegExp('[0-9]{2}')),
          ),
          // Only the number that the code was sent to, and the time that is left.
          findsNWidgets(2),
        );
        await app.stop();
      });
    });
  }
}

final _overCode = find.ancestor(
  of: find.byType(EditableText),
  matching: find.byType(Opacity),
);
