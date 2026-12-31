import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_ui/src/state/providers.dart';
import 'package:taxi_ui/src/testing/played_app.dart';

/// One screen in one of its states, and how the app comes there.
final class PlayedScreen {
  const PlayedScreen(this.name, this.open);

  /// Also the name of its picture.
  final String name;
  final Future<void> Function(PlayedApp app) open;
}

/// Every screen of PLAN-07 section 3.9 in the states that look different. The tests go through all
/// of them in both languages, and the pictures too.
List<PlayedScreen> playedScreens(AppKind app) => [
  if (app == AppKind.rider)
    PlayedScreen('welcome', (app) async {
      app.phone.plain.values.remove(PlainKey.welcomed);
      await app.start();
    }),
  PlayedScreen('phone', (app) => app.start()),
  PlayedScreen('phone-wrong', (app) async {
    await app.start();
    await app.sendNumber('0112345');
  }),
  PlayedScreen('phone-session-ended', (app) async {
    app.server.name = _name;
    await _signedIn(app);
    app.server.endSession();
    await app.start();
  }),
  PlayedScreen('phone-offline', (app) async {
    await app.start();
    app.server.isOnline = false;
    await app.sendNumber();
  }),
  PlayedScreen('phone-limit', (app) async {
    await app.start();
    app.server.instead[Operations.requestCode] = (request) => request.refuse(
      ErrorCodes.rateLimited,
      retryAfter: const Duration(minutes: 7, seconds: 30),
    );
    await app.sendNumber();
  }),
  if (app == AppKind.driver)
    PlayedScreen('phone-unknown-driver', (app) async {
      app.server.isDriverKnown = false;
      await app.start();
      await app.sendNumber();
    }),
  PlayedScreen('code', (app) async {
    await app.start();
    await app.sendNumber();
    await app.tester.enterText(find.byType(EditableText), '482');
    await app.tester.pumpAndSettle();
  }),
  PlayedScreen('code-wrong', (app) async {
    await app.start();
    await app.sendNumber();
    await app.sendCode('111111');
  }),
  PlayedScreen('code-ended', (app) async {
    app.server.newCodeInSeconds = 165;
    await app.start();
    await app.sendNumber();
    await app.tester.pump(const Duration(seconds: 121));
    await app.tester.pumpAndSettle();
  }),
  if (app == AppKind.rider) ...[
    PlayedScreen('registration', (app) async {
      await app.start();
      await app.signIn();
    }),
    PlayedScreen('registration-refused', (app) async {
      await app.start();
      await app.signIn();
      await app.tester.enterText(find.byType(EditableText), 'x');
      await app.tap(app.texts.goOn);
    }),
  ],
  PlayedScreen('blocked', (app) async {
    app.server
      ..name = _name
      ..isBlocked = true;
    await app.start();
    await app.signIn();
  }),
  PlayedScreen('update', (app) async {
    app.server
      ..minimumVersion = '1.2.0'
      ..downloadUrl = 'https://taxi.test/app';
    await app.start();
  }),
  PlayedScreen('home', (app) async {
    app.server.name = _name;
    await _signedIn(app);
  }),
  PlayedScreen('home-channel-lost', (app) async {
    app.server.name = _name;
    await _signedIn(app);
    app.phone.channel
      ..isReachable = false
      ..drop();
    await app.tester.pump();
    await app.tester.pump(LateChannel.patience);
    await app.tester.pumpAndSettle();
  }),
  PlayedScreen('home-offline', (app) async {
    app.server.name = _name;
    await _signedIn(app);
    app.phone.hasNetwork = false;
    await app.start();
    await app.tester.pump(const Duration(seconds: 3));
    await app.tester.pump(LateChannel.patience);
    await app.tester.pumpAndSettle();
  }),
  // The main map of the rider shows nothing of the profile.
  if (app == AppKind.driver)
    PlayedScreen('home-unexpected', (app) async {
      app.server.name = _name;
      await _signedIn(app);
      app.server.instead[Operations.getDriverProfile] = (request) =>
          request.refuse('common.unexpected_error');
      await app.start();
    }),
];

const _name = 'ليلى حداد';

Future<void> _signedIn(PlayedApp app) async {
  await app.start();
  await app.signIn();
}

/// A phone on which this language was chosen before, and whose support has a number.
void preparePhone(PlayedApp app, AppLanguage language) {
  app.phone.plain.values
    ..[PlainKey.language] = language.code
    ..[PlainKey.welcomed] = 'yes';
  app.server
    ..language = language.inInterface
    ..settings[Settings.supportPhone.key] = '+963112345678';
}
