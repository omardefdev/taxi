import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'support.dart';

/// The notice of the lost channel (PLAN-08 section 3.10).
void main() {
  for (final parts in bothApps) {
    for (final (language, title, below) in [
      (
        AppLanguage.arabic,
        'انقطع الاتصال',
        'جارٍ إعادة الاتصال…\nقد تتأخر المعلومات المعروضة بضع ثوانٍ.',
      ),
      (
        AppLanguage.english,
        'Connection lost',
        'Reconnecting…\nWhat you see may be a few seconds late.',
      ),
    ]) {
      testWidgets('the ${parts.app.headerValue} app says in ${language.code} '
          'that the channel is lost, and then no more', (tester) async {
        final app = PlayedApp(tester, parts);
        preparePhone(app, language);
        app.server.name = 'ليلى حداد';
        await app.start();
        await app.signIn();
        expect(app.core.channel.value, ChannelState.connected);
        expect(find.byType(ConnectionNotice), findsNothing);

        app.phone.channel
          ..isReachable = false
          ..drop();
        await tester.pump();
        await tester.pump(const Duration(seconds: 4));
        expect(app.core.channel.value, ChannelState.lost);
        expect(find.byType(ConnectionNotice), findsNothing);

        await tester.pump(const Duration(seconds: 2));
        expect(find.text(title), findsOneWidget);
        expect(find.text(below), findsOneWidget);
        // The screen still works beside it.
        expect(find.text(app.texts.homeText), findsOneWidget);
        // More attempts change nothing on the screen.
        await tester.pump(const Duration(minutes: 2));
        expect(find.byType(ConnectionNotice), findsOneWidget);

        app.phone.channel.isReachable = true;
        await tester.pump(const Duration(seconds: 30));
        await tester.pump();
        expect(app.core.channel.value, ChannelState.connected);
        expect(find.byType(ConnectionNotice), findsNothing);
        await app.stop();
      });
    }

    testWidgets('a short loss shows nothing in the ${parts.app.headerValue} '
        'app', (tester) async {
      final app = PlayedApp(tester, parts)..server.name = 'ليلى حداد';
      await app.start();
      await app.signIn();
      for (var loss = 0; loss < 3; loss++) {
        app.phone.channel.drop();
        await tester.pump();
        expect(app.core.channel.value, ChannelState.lost);
        for (var second = 0; second < 40; second++) {
          await tester.pump(const Duration(seconds: 1));
          expect(find.byType(ConnectionNotice), findsNothing);
        }
        expect(app.core.channel.value, ChannelState.connected);
      }
      await app.stop();
    });

    testWidgets('the channel of the ${parts.app.headerValue} app closes in the '
        'background, and not for a question of the phone', (tester) async {
      final app = PlayedApp(tester, parts)..server.name = 'ليلى حداد';
      await app.start();
      await app.signIn();

      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.inactive);
      await tester.pump();
      expect(app.core.channel.value, ChannelState.connected);
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.hidden);
      await tester.pump();
      expect(app.core.channel.value, ChannelState.closed);
      expect(app.phone.channel.openConnections, 0);

      tester.binding
        ..handleAppLifecycleStateChanged(AppLifecycleState.inactive)
        ..handleAppLifecycleStateChanged(AppLifecycleState.resumed);
      await tester.pumpAndSettle();
      expect(app.core.channel.value, ChannelState.connected);
      await app.stop();
    });
  }
}
