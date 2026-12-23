import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'support.dart';

void main() {
  for (final parts in bothApps) {
    group('the ${parts.app.headerValue} app', () {
      testWidgets(
        'below the minimum shows the update screen and nothing else',
        (tester) async {
          final app = PlayedApp(tester, parts)..server.name = 'ليلى حداد';
          app.phone.version = const AppVersion(1, 1, 9);
          await app.start();
          await app.signIn();
          expect(find.byType(TemporaryHomeScreen), findsOneWidget);

          app.server
            ..minimumVersion = '1.2.0'
            ..downloadUrl = 'https://taxi.test/app';
          await app.leaveAndComeBack();
          expect(find.text('تحديث التطبيق'), findsOneWidget);
          expect(find.textContaining('1.2.0'), findsOneWidget);
          expect(find.byType(TemporaryHomeScreen), findsNothing);
          await app.tap('تنزيل الإصدار الجديد');
          expect(app.links.opened, [Uri.parse('https://taxi.test/app')]);

          app.server.isOnline = false;
          await app.start();
          expect(find.text('تحديث التطبيق'), findsOneWidget);

          // The new version opens before any answer.
          app.phone.version = const AppVersion(1, 2, 0);
          await app.start();
          expect(find.byType(TemporaryHomeScreen), findsOneWidget);
          await app.stop();
        },
      );

      testWidgets('also goes to the update from the refusal of a request', (
        tester,
      ) async {
        final app = PlayedApp(tester, parts);
        await app.start();
        app.server.instead[Operations.requestCode] = (request) => request
            .refuse(ErrorCodes.appUpdateRequired, minimumVersion: '3.0.0');
        await app.sendNumber();

        expect(find.text('تحديث التطبيق'), findsOneWidget);
        expect(find.textContaining('3.0.0'), findsOneWidget);
        // Without an address there is no button that leads nowhere.
        expect(find.byType(MainButton), findsNothing);
        expect(find.text('اطلب أحدث إصدار من الشركة.'), findsOneWidget);
        await app.stop();
      });

      testWidgets('calls the number that the server names now', (tester) async {
        final app = PlayedApp(tester, parts)..server.name = 'ليلى حداد';
        await app.start();
        await app.signIn();
        expect(find.text('المساعدة'), findsNothing);

        app.server.settings['cfg.app.support_phone'] = '+963112345678';
        await app.leaveAndComeBack();
        await app.tap('المساعدة');
        app.server.settings['cfg.app.support_phone'] = '+963118765432';
        await app.leaveAndComeBack();
        app.links.isThere = false;
        await app.tap('المساعدة');

        expect(app.links.dialled, ['+963112345678', '+963118765432']);
        // A phone without a dialer shows the number.
        expect(
          find.text('اتصل بالرقم \u2066+963118765432\u2069'),
          findsOneWidget,
        );
        await app.stop();
      });

      testWidgets('begins with the numbers that the setting allows', (
        tester,
      ) async {
        final app = PlayedApp(tester, parts);
        app.server.settings
          ..['cfg.auth.phone_prefix'] = '+96393'
          ..['cfg.auth.otp_length'] = '8';
        await app.start();
        await app.sendNumber();
        expect(find.textContaining('0931234567'), findsOneWidget);

        await app.sendNumber('0933000111');
        final cells = tester.widget<CodeField>(find.byType(CodeField));
        expect(cells.length, 8);
        await app.stop();
      });
    });
  }
}
