import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/rider_app.dart';
import 'package:taxi_rider/screens/registration_screen.dart';
import 'package:taxi_rider/screens/welcome_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

void main() {
  Future<void> giveName(PlayedApp app, String name) async {
    await app.tester.enterText(find.byType(EditableText), name);
    await app.tester.pump();
    await app.tap(app.texts.goOn);
  }

  testWidgets('a new phone in French opens in Arabic, from right to left', (
    tester,
  ) async {
    tester.platformDispatcher.localesTestValue = const [Locale('fr', 'FR')];
    addTearDown(tester.platformDispatcher.clearAllTestValues);
    final app = PlayedApp(tester, riderApp);
    await app.start();

    expect(find.byType(WelcomeScreen), findsOneWidget);
    expect(find.text('أهلاً بك'), findsOneWidget);
    expect(find.text('متابعة'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('متابعة'))),
      TextDirection.rtl,
    );
    await app.stop();
  });

  testWidgets('a new rider signs in, gives the name and reaches the home', (
    tester,
  ) async {
    final app = PlayedApp(tester, riderApp);
    await app.start();
    await app.tap('متابعة');
    await app.signIn();

    expect(find.byType(RegistrationScreen), findsOneWidget);
    expect(find.text('إكمال التسجيل'), findsOneWidget);
    await giveName(app, 'ليلى حداد');

    expect(find.byType(TemporaryHomeScreen), findsOneWidget);
    expect(find.textContaining('ليلى حداد'), findsOneWidget);
    expect(app.server.of(Operations.requestCode).single.body, {
      'phone': PlayedApp.numberInFull,
    });

    // The next start goes to the home at once.
    await app.start();
    expect(find.byType(TemporaryHomeScreen), findsOneWidget);
    await app.stop();
  });

  testWidgets('a known rider reaches the home, and signs out', (tester) async {
    final app = PlayedApp(tester, riderApp)..server.name = 'ليلى حداد';
    await app.start();
    await app.tap('متابعة');
    await app.signIn();
    expect(find.byType(TemporaryHomeScreen), findsOneWidget);

    await app.tap('الخروج');
    expect(find.byType(PhoneField), findsOneWidget);
    expect(find.textContaining('انتهت الجلسة'), findsNothing);
    expect(app.server.tokens, isNull);

    // The first screen is for a new phone only.
    await app.start();
    expect(find.byType(WelcomeScreen), findsNothing);
    await app.stop();
  });

  testWidgets('a rider who closed the app continues with the registration', (
    tester,
  ) async {
    final app = PlayedApp(tester, riderApp);
    await app.start();
    await app.tap('متابعة');
    await app.signIn();
    expect(find.byType(RegistrationScreen), findsOneWidget);

    app.server.isOnline = false;
    await app.start();
    expect(find.byType(RegistrationScreen), findsOneWidget);

    app.server.isOnline = true;
    await tester.pump(const Duration(seconds: 3));
    await giveName(app, 'ليلى حداد');
    expect(find.byType(TemporaryHomeScreen), findsOneWidget);
    await app.stop();
  });

  testWidgets('a rider who finished on another phone goes on to the home', (
    tester,
  ) async {
    final app = PlayedApp(tester, riderApp);
    await app.start();
    await app.tap('متابعة');
    await app.signIn();
    app.server.name = 'ليلى حداد';
    await app.start();

    expect(find.byType(TemporaryHomeScreen), findsOneWidget);
    await app.stop();
  });

  testWidgets('a refused name shows the words of the server below the field', (
    tester,
  ) async {
    final app = PlayedApp(tester, riderApp);
    await app.start();
    await app.tap('متابعة');
    await app.signIn();

    await giveName(app, '  ');
    expect(find.text('اكتب اسمك.'), findsOneWidget);
    expect(app.server.of(Operations.registerRider), isEmpty);

    await giveName(app, 'x');
    expect(find.textContaining('من 2 إلى 60'), findsOneWidget);
    expect(find.byType(FailureNotice), findsNothing);
    await app.stop();
  });

  testWidgets('a missing registration opens it, from whichever request', (
    tester,
  ) async {
    final app = PlayedApp(tester, riderApp)..server.name = 'ليلى حداد';
    await app.start();
    await app.tap('متابعة');
    await app.signIn();
    app.server.instead[Operations.getRiderProfile] = (request) =>
        request.refuse(ErrorCodes.consentRequired);
    await app.start();

    expect(find.byType(RegistrationScreen), findsOneWidget);

    // The way back to the sign-in.
    await app.tap('الدخول برقم آخر');
    expect(find.byType(PhoneField), findsOneWidget);
    await app.stop();
  });

  testWidgets(
    'the language chosen first is the one of the SMS and the account',
    (tester) async {
      final app = PlayedApp(tester, riderApp)
        ..server.name = 'Layla Haddad'
        ..server.language = Language.ar;
      await app.start();
      await app.tap('English');

      expect(find.text('Welcome'), findsOneWidget);
      expect(
        Directionality.of(tester.element(find.text('Welcome'))),
        TextDirection.ltr,
      );
      await app.tap('Continue');
      await app.signIn();

      expect(app.server.of(Operations.requestCode).single.language, 'en');
      expect(app.server.language, Language.en);
      expect(find.textContaining('Hello'), findsOneWidget);
      await app.stop();
    },
  );

  testWidgets('without a choice the app takes the language of the account', (
    tester,
  ) async {
    final app = PlayedApp(tester, riderApp)
      ..server.name = 'Layla Haddad'
      ..server.language = Language.en;
    await app.start();
    await app.tap('متابعة');
    await app.signIn();

    expect(find.textContaining('Hello'), findsOneWidget);
    expect(app.server.language, Language.en);
    await app.stop();
  });
}
