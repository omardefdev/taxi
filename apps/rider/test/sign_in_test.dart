import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_rider/screens/registration_screen.dart';
import 'package:taxi_rider/screens/welcome_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

void main() {
  testWidgets('a new phone in French opens in Arabic, from right to left', (
    tester,
  ) async {
    tester.platformDispatcher.localesTestValue = const [Locale('fr', 'FR')];
    addTearDown(tester.platformDispatcher.clearAllTestValues);
    final app = PlayedRiderApp(tester);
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

  testWidgets('a new rider signs in, registers and reaches the home', (
    tester,
  ) async {
    final app = PlayedRiderApp(tester);
    await app.start();
    await app.tap('متابعة');
    await app.signIn();

    expect(find.byType(RegistrationScreen), findsOneWidget);
    expect(find.text('إكمال التسجيل'), findsOneWidget);
    await app.giveName();
    await app.agree();
    await app.agree();

    expect(find.byType(MainMapScreen), findsOneWidget);
    expect(app.server.name, 'ليلى حداد');
    expect(app.server.of(Operations.requestCode).single.body, {
      'phone': PlayedApp.numberInFull,
    });

    // The next start goes to the home at once.
    await app.start();
    expect(find.byType(MainMapScreen), findsOneWidget);
    await app.stop();
  });

  testWidgets('a known rider reaches the home, and signs out', (tester) async {
    final app = PlayedRiderApp(tester)..server.name = 'ليلى حداد';
    await app.start();
    await app.tap('متابعة');
    await app.signIn();
    expect(find.byType(MainMapScreen), findsOneWidget);

    await app.openProfile();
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
    final app = PlayedRiderApp(tester);
    await app.start();
    await app.tap('متابعة');
    await app.signIn();
    expect(find.byType(RegistrationScreen), findsOneWidget);

    app.server.isOnline = false;
    await app.start();
    expect(find.byType(RegistrationScreen), findsOneWidget);

    // Only the server knows which step is missing.
    expect(find.text('لا يوجد اتصال'), findsOneWidget);
    app.server.isOnline = true;
    await app.tap('إعادة المحاولة');
    await app.giveName();
    await app.agree();
    await app.agree();
    expect(find.byType(MainMapScreen), findsOneWidget);
    await app.stop();
  });

  testWidgets('a rider who finished on another phone goes on to the home', (
    tester,
  ) async {
    final app = PlayedRiderApp(tester);
    await app.start();
    await app.tap('متابعة');
    await app.signIn();
    app.server
      ..name = 'ليلى حداد'
      ..accountState = AccountState.active;
    await app.start();

    expect(find.byType(MainMapScreen), findsOneWidget);
    await app.stop();
  });

  testWidgets('a refused name shows the words of the server below the field', (
    tester,
  ) async {
    final app = PlayedRiderApp(tester);
    await app.start();
    await app.tap('متابعة');
    await app.signIn();

    await app.giveName('  ');
    expect(find.text('اكتب اسمك.'), findsOneWidget);
    expect(app.server.of(Operations.registerRider), isEmpty);

    await app.giveName('x');
    expect(find.textContaining('من 2 إلى 60'), findsOneWidget);
    expect(find.byType(FailureNotice), findsNothing);
    await app.stop();
  });

  testWidgets('a missing registration opens it, from whichever request', (
    tester,
  ) async {
    final app = PlayedRiderApp(tester)..server.name = 'ليلى حداد';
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
      final app = PlayedRiderApp(tester)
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
      expect(find.text('Where to?'), findsOneWidget);
      await app.stop();
    },
  );

  testWidgets('without a choice the app takes the language of the account', (
    tester,
  ) async {
    final app = PlayedRiderApp(tester)
      ..server.name = 'Layla Haddad'
      ..server.language = Language.en;
    await app.start();
    await app.tap('متابعة');
    await app.signIn();

    expect(find.text('Where to?'), findsOneWidget);
    expect(app.server.language, Language.en);
    await app.stop();
  });
}
