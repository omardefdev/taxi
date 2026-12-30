import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

import 'played_driver_app.dart';

void main() {
  testWidgets('a new phone in French opens the sign-in in Arabic', (
    tester,
  ) async {
    tester.platformDispatcher.localesTestValue = const [Locale('fr', 'FR')];
    addTearDown(tester.platformDispatcher.clearAllTestValues);
    final app = PlayedDriverApp(tester);
    await app.start();

    expect(find.byType(PhoneField), findsOneWidget);
    expect(find.text('إرسال الرمز'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('إرسال الرمز'))),
      TextDirection.rtl,
    );
    await app.stop();
  });

  testWidgets('a known driver reaches the home, and signs out', (tester) async {
    final app = PlayedDriverApp(tester)..server.name = 'سامر الخطيب';
    await app.start();
    await app.signIn();

    expect(find.byType(TemporaryHomeScreen), findsOneWidget);
    expect(find.textContaining('سامر الخطيب'), findsOneWidget);
    expect(app.server.requests.map((request) => request.app).toSet(), {
      AppKind.driver,
    });

    await app.tap('الخروج');
    expect(find.byType(PhoneField), findsOneWidget);
    expect(app.server.tokens, isNull);
    await app.stop();
  });

  testWidgets('an unknown number shows whom to ask, and no registration', (
    tester,
  ) async {
    final app = PlayedDriverApp(tester);
    app.server
      ..isDriverKnown = false
      ..settings['cfg.app.support_phone'] = '+963112345678';
    await app.start();
    await app.sendNumber();

    expect(find.textContaining('تواصل مع الشركة'), findsOneWidget);
    expect(find.byType(PhoneField), findsOneWidget);
    expect(find.text('إكمال التسجيل'), findsNothing);
    await app.tap('المساعدة');
    expect(app.links.dialled, ['+963112345678']);

    // Another number begins again.
    await tester.enterText(find.byType(PhoneField), '0933');
    await tester.pump();
    expect(find.textContaining('تواصل مع الشركة'), findsNothing);
    await app.stop();
  });

  testWidgets('a driver gets no profile and no deletion, also after a block', (
    tester,
  ) async {
    final app = PlayedDriverApp(tester)..server.name = 'سامر الخطيب';
    await app.start();
    await app.signIn();
    for (final words in ['الملف الشخصي', 'حذف الحساب']) {
      expect(find.text(words), findsNothing);
    }
    app.server.isBlocked = true;
    await app.start();
    expect(find.text('الحساب موقوف'), findsOneWidget);
    expect(find.text('حذف الحساب'), findsNothing);
    await app.stop();
  });

  testWidgets('a driver never comes to a registration', (tester) async {
    final app = PlayedDriverApp(tester)..server.name = 'سامر الخطيب';
    await app.start();
    await app.signIn();
    app.server.instead[Operations.getDriverProfile] = (request) =>
        request.refuse(ErrorCodes.consentRequired);
    await app.start();

    expect(find.byType(TemporaryHomeScreen), findsOneWidget);
    expect(find.textContaining('التسجيل غير مكتمل'), findsOneWidget);
    await app.stop();
  });

  testWidgets(
    'the language of the account and the one of the app are the same',
    (tester) async {
      final app = PlayedDriverApp(tester)
        ..server.name = 'Samer Khatib'
        ..server.language = Language.en;
      await app.start();
      await app.signIn();
      expect(find.textContaining('Hello'), findsOneWidget);

      await app.switchLanguage();
      expect(find.textContaining('أهلاً'), findsOneWidget);
      expect(app.server.language, Language.ar);

      await app.tap('الخروج');
      await app.switchLanguage();
      await app.signIn();
      expect(app.server.of(Operations.requestCode).last.language, 'en');
      expect(app.server.language, Language.en);
      expect(find.textContaining('Hello'), findsOneWidget);
      await app.stop();
    },
  );
}
