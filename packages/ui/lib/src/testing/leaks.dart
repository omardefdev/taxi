import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_ui/src/testing/checks.dart';
import 'package:taxi_ui/src/testing/played_app.dart';
import 'package:taxi_ui/src/testing/played_screens.dart';

/// Goes through an app, writes down everything that reaches the log, and searches it and the stores
/// for the phone number, the code, the name, the tokens and the data of events (PLAN-07 section 3.12,
/// PLAN-08 section 3.11). `PlayedApp` searches at the end of each test.
void testLeaks(PlayedAppOf played, List<PlayedScreen> screens) {
  for (final PlayedScreen(:name, :open) in screens) {
    testWidgets('$name leaves nothing in the log and in the stores', (
      tester,
    ) async {
      final app = played(tester);
      preparePhone(app, AppLanguage.arabic);
      await app.recorded(() => open(app));

      expect(app.lines, isNotEmpty);
      await app.stop();
    });
  }

  testWidgets('a session leaves nothing from its first to its last request', (
    tester,
  ) async {
    final app = played(tester);
    preparePhone(app, AppLanguage.arabic);
    app.server.name = 'ليلى حداد';
    await app.recorded(() async {
      await app.start();
      await app.sendNumber(PlayedApp.inArabicIndicDigits(PlayedApp.number));
      await app.sendCode('111111');
      await app.sendCode(PlayedApp.inArabicIndicDigits(PlayedServer.rightCode));
      app.server.expireAccess();
      await app.start();
      await app.openAccount();
      await app.switchLanguage();
      await app.leaveAndComeBack();
      await app.tap(app.texts.signOut);
    });

    // The first tokens and the ones of the refresh.
    expect(app.server.allTokens.toSet(), hasLength(4));
    for (final operation in [
      Operations.requestCode,
      Operations.verifyCode,
      Operations.refreshTokens,
      Operations.signOut,
    ]) {
      expect(
        app.lines,
        contains(startsWith('taxi: ${operation.id} ')),
        reason: 'The log was not collected',
      );
    }
    await app.stop();
  });

  testWidgets('a session with the channel leaves nothing', (tester) async {
    final app = played(tester);
    preparePhone(app, AppLanguage.arabic);
    app.server.name = 'ليلى حداد';
    final channel = app.phone.channel;
    await app.recorded(() async {
      await app.start();
      await app.signIn();
      channel.sendMessage(channel.send({'note': 'news of a trip'}));
      channel
        ..send({'code': 'news of a later version'}, type: 'TripCodeIssued')
        ..send({'note': 'news in another form', 'more': 7}, version: 2)
        ..send({'noted': 'news without its field'})
        ..sendMessage('news that is no message');
      // The access token ended while the app ran, so the hub refuses once.
      app.server.expireAccess();
      channel.drop();
      await tester.pump(const Duration(seconds: 2));
      await tester.pumpAndSettle();
      expect(app.core.channel.value, ChannelState.connected);
      channel.send({'note': 'news after the loss'});
      channel.refuseWith = 403;
      channel.drop();
      await tester.pump(const Duration(seconds: 2));
      await app.openAccount();
      await app.tap(app.texts.signOut);
    });

    final log = app.lines.join('\n');
    for (final line in [
      'event ChannelTested taken',
      'event ChannelTested repeated',
      'event TripCodeIssued unknown',
      'event ChannelTested notReadable',
      AppEvent.channelConnected.name,
      AppEvent.channelLost.name,
      AppEvent.channelRefused.name,
    ]) {
      expect(log, contains('taxi: $line'));
    }
    expect(log, isNot(contains('news')));
    expect(log, isNot(contains('/hubs/')));
    expect(channel.textsOfData, hasLength(5));
    await app.stop();
  });

  // The search itself, with one planted leak at a time.
  testWidgets('the search finds every leak', (tester) async {
    final app = played(tester);
    preparePhone(app, AppLanguage.arabic);
    app.server.name = 'ليلى حداد';
    await app.start();
    await app.signIn();
    final phone = app.phone;
    phone.channel.send({'note': 'news of a trip'});

    void search([List<String> lines = const []]) =>
        expectNoLeak(phone, lines: lines, secrets: app.secrets);
    final isFound = throwsA(isA<TestFailure>());

    search();
    for (final leak in [
      PlayedApp.number,
      PlayedApp.numberInFull,
      PlayedApp.inArabicIndicDigits(PlayedApp.number),
      // The code, the name, and what one app has of its own.
      ...app.secrets,
      ...phone.server.allTokens,
      phone.secure.values[SecretKey.deviceId]!,
      'news of a trip',
    ]) {
      expect(() => search(['taxi: {"value":"$leak"}']), isFound);
    }
    for (final leak in [
      PlayedApp.numberInFull,
      ...app.secrets,
      ...phone.server.allTokens,
      'news of a trip',
    ]) {
      final before = phone.plain.values[PlainKey.language]!;
      phone.plain.values[PlainKey.language] = leak;
      expect(search, isFound);
      phone.plain.values[PlainKey.language] = before;
    }
    final tokens = phone.secure.values[SecretKey.tokens]!;
    phone.secure.values[SecretKey.tokens] = '$tokens${PlayedApp.numberInFull}';
    expect(search, isFound);
    phone.secure.values[SecretKey.tokens] = tokens;
    await app.stop();
  });
}
