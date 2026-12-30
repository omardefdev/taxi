import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_rider/rider_app.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

/// The app of the rider on a phone that the test plays, with its map.
final class PlayedRiderApp extends PlayedMapApp {
  PlayedRiderApp(WidgetTester tester) : super(tester, riderApp);

  static const name = 'ليلى حداد';

  /// Also what was typed before the server had it, or after a deletion, and the text of a document.
  @override
  List<String> get secrets => [
    ...super.secrets,
    name,
    for (final PlayedDocument(:arabic, :english) in server.documents.values)
      for (final text in [arabic, english]) ...text.split('\n\n'),
  ];

  MainButton get button => tester.widget(find.byType(MainButton));

  Future<void> typeName(String typed) async {
    await tester.enterText(find.byType(EditableText), typed);
    await tester.pump();
  }

  Future<void> giveName([String typed = name]) async {
    await typeName(typed);
    await tap(texts.goOn);
  }

  /// Agrees to the document on the screen.
  Future<void> agree() => tap(texts.accept);

  /// Signs a rider in who said the name and accepted [accepted] on another day.
  Future<void> continueRegistration({
    String? name = name,
    List<DocumentType> accepted = const [],
  }) async {
    server
      ..name = name
      ..accountState = AccountState.registering
      ..accepted.addAll({for (final type in accepted) type: 1});
    await start();
    await signIn();
  }

  /// Signs a rider in who is registered.
  Future<void> enter() async {
    server.name = name;
    await start();
    await signIn();
  }

  Future<void> openProfile() => tap(texts.profile);

  Future<void> openDeletion() => tap(texts.deleteAccount);

  /// Staff block the account, and the app hears of it at the next request.
  Future<void> beBlocked() async {
    await enter();
    server.isBlocked = true;
    await start();
  }

  Future<void> typeDeletionCode([String typed = PlayedServer.rightCode]) async {
    await tester.enterText(find.byType(CodeField), typed);
    await tester.pump();
    await tap(texts.deleteForGood);
  }
}

/// Every screen of the app of the rider in the states that look different.
final List<PlayedScreen> riderScreens = [
  ...playedScreens(riderApp.app),
  ...playedMapScreens,
  _screen('registration-offline', (app) async {
    await app.continueRegistration();
    app.server.isOnline = false;
    await app.start();
  }),
  _screen('registration-error', (app) async {
    app.server.instead[Operations.getRiderConsents] = _fail;
    await app.continueRegistration();
  }),
  _screen('terms', (app) => app.continueRegistration()),
  _screen(
    'privacy-policy',
    (app) => app.continueRegistration(accepted: [DocumentType.terms]),
  ),
  _screen('terms-loading', (app) async {
    app.server.instead[Operations.getDocument] = _fail;
    await app.continueRegistration();
    app.server.hold();
    await app.tester.tap(find.text(app.texts.tryAgain));
    await app.tester.pump();
  }),
  _screen('terms-offline', (app) async {
    app.server.instead[Operations.getDocument] = (request) {
      app.server.isOnline = false;
      return request.refuse(ErrorCodes.temporarilyUnavailable);
    };
    await app.continueRegistration();
    await app.tap(app.texts.tryAgain);
  }),
  _screen('terms-error', (app) async {
    app.server.instead[Operations.getDocument] = _fail;
    await app.continueRegistration();
  }),
  _screen('terms-missing', (app) async {
    app.server.documents.clear();
    await app.continueRegistration();
  }),
  _screen('terms-changed', (app) async {
    await app.continueRegistration();
    app.server.documents[DocumentType.terms] = secondTerms;
    await app.agree();
  }),
  _screen('profile', (app) async {
    await app.enter();
    await app.openProfile();
  }),
  _screen('profile-refused', (app) async {
    await app.enter();
    await app.openProfile();
    await app.typeName('x');
    await app.tap(app.texts.saveName);
  }),
  _screen('profile-loading', (app) async {
    app.server.instead[Operations.getRiderProfile] = _fail;
    await app.enter();
    await app.openProfile();
    app.server.hold();
    await app.tester.tap(find.text(app.texts.tryAgain).last);
    await app.tester.pump();
  }),
  _screen('profile-error', (app) async {
    app.server.instead[Operations.getRiderProfile] = _fail;
    await app.enter();
    await app.openProfile();
  }),
  _screen('profile-offline', (app) async {
    await app.enter();
    await app.openProfile();
    app.server.isOnline = false;
    await app.typeName('ليلى');
    await app.tap(app.texts.saveName);
  }),
  _screen('deletion', (app) async {
    await app.enter();
    await app.openProfile();
    await app.openDeletion();
  }),
  _screen('deletion-offline', (app) async {
    await app.enter();
    await app.openProfile();
    await app.openDeletion();
    app.server.isOnline = false;
    await app.tap(app.texts.sendCode);
  }),
  _screen('deletion-limit', (app) async {
    app.server.instead[Operations.requestDeletionCode] = _limit;
    await _askForDeletion(app);
  }),
  _screen('deletion-code', _askForDeletion),
  _screen('deletion-code-wrong', (app) async {
    await _askForDeletion(app);
    await app.typeDeletionCode('111111');
  }),
  _screen('deletion-code-ended', (app) async {
    await app.enter();
    await app.openProfile();
    await app.openDeletion();
    app.server.newCodeInSeconds = 165;
    await app.tap(app.texts.sendCode);
    await app.tester.pump(const Duration(seconds: 121));
    await app.tester.pumpAndSettle();
  }),
  _screen('deletion-sending', (app) async {
    await _askForDeletion(app);
    app.server.hold();
    await app.tester.enterText(find.byType(CodeField), PlayedServer.rightCode);
    await app.tester.pump();
    await app.tester.tap(find.text(app.texts.deleteForGood));
    await app.tester.pump();
  }),
  _screen('deletion-open-trip', (app) async {
    app.server.hasOpenTrip = true;
    await _askForDeletion(app);
    await app.typeDeletionCode();
  }),
  _screen('deletion-blocked', (app) async {
    await app.beBlocked();
    await app.openDeletion();
  }),
  _screen('deletion-blocked-code', (app) async {
    await app.beBlocked();
    await app.openDeletion();
    await app.sendNumber();
  }),
  _screen('phone-account-deleted', (app) async {
    await _askForDeletion(app);
    await app.typeDeletionCode();
  }),
];

/// The version that comes into force while a rider reads the first one.
const secondTerms = PlayedDocument(
  2,
  arabic: 'النص الثاني للشروط.',
  english: 'The second text of the terms.',
  isSample: false,
);

PlayedAnswer _fail(PlayedRequest request) =>
    request.refuse('common.unexpected_error');

PlayedAnswer _limit(PlayedRequest request) => request.refuse(
  ErrorCodes.rateLimited,
  retryAfter: const Duration(minutes: 7, seconds: 30),
);

Future<void> _askForDeletion(PlayedRiderApp app) async {
  await app.enter();
  await app.openProfile();
  await app.openDeletion();
  await app.tap(app.texts.sendCode);
}

PlayedScreen _screen(String name, Future<void> Function(PlayedRiderApp) open) =>
    PlayedScreen(name, (app) => open(app as PlayedRiderApp));
