import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver/location/driver_phone.dart';
import 'package:taxi_driver/location/location_part.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_driver_app.dart';

/// The part of the temporary home for the location (AC-09-o). `screens_test.dart` looks at the size
/// and the direction of each of its states.
void main() {
  for (final language in AppLanguage.values) {
    PlayedDriverApp played(WidgetTester tester) {
      final app = PlayedDriverApp(tester);
      preparePhone(app, language);
      return app;
    }

    group('in ${language.name}', () {
      testWidgets('the words stand there before the first question', (
        tester,
      ) async {
        final app = played(tester)..server.name = 'سامر الخطيب';
        app.source.block = LocationBlock.permissionMissing;
        await app.start();
        await app.signIn();

        expect(find.text(app.texts.locationSendingText), findsOneWidget);
        expect(find.text(app.texts.locationIsNotSent), findsOneWidget);
        expect(app.source.questions, 0);
        expect(app.source.requests, isEmpty);

        await app.tapSwitch();
        // First the location, and then the notification, because it belongs to the start.
        expect(app.source.questions, 1);
        expect(app.asked, ['notifications after 1 of the location']);
        expect(find.text(app.texts.locationIsSent), findsOneWidget);
        expect(app.source.requests, hasLength(1));
        await app.stop();
      });

      testWidgets('it shows the numbers and the mode, and no coordinate', (
        tester,
      ) async {
        final app = played(tester);
        await app.send();
        await app.tap(app.texts.inTrip);
        await app.drive(3);
        expect(find.text(app.texts.pointsRecorded(3)), findsOneWidget);
        expect(find.text(app.texts.pointsSent(3)), findsOneWidget);
        expect(find.text(app.texts.pointsWaiting(0)), findsOneWidget);

        app.phone.hasNetwork = false;
        await app.drive(2);
        expect(find.text(app.texts.pointsRecorded(5)), findsOneWidget);
        expect(find.text(app.texts.pointsSent(3)), findsOneWidget);
        expect(find.text(app.texts.pointsWaiting(2)), findsOneWidget);
        for (final place in PlayedDriverApp.places) {
          expect(find.textContaining(place), findsNothing);
        }

        await app.tap(app.texts.outsideTrip);
        expect(app.source.requests, hasLength(1));
        await app.drive(3);
        expect(find.text(app.texts.pointsRecorded(6)), findsOneWidget);
        await app.stop();
      });

      for (final block in LocationBlock.values) {
        testWidgets('${block.name} shows its reason and the way out', (
          tester,
        ) async {
          final app = played(tester);
          app.source
            ..block = block
            ..answer = block;
          await app.send();

          final title = switch (block) {
            LocationBlock.permissionMissing =>
              app.texts.locationPermissionMissing,
            LocationBlock.onlyApproximate => app.texts.preciseLocationMissing,
            LocationBlock.switchedOff => app.texts.locationSwitchedOff,
          };
          expect(find.text(title), findsOneWidget);
          expect(find.text(app.texts.locationIsSent), findsNothing);
          expect(app.source.requests, isEmpty);

          await app.tap(app.texts.openPhoneSettings);
          expect(app.source.openedSettings, [block]);
          await app.leave();
          app.source.block = null;
          await app.comeBack();
          expect(find.text(title), findsNothing);
          expect(find.text(app.texts.locationIsSent), findsOneWidget);
          await app.stop();
        });
      }

      testWidgets('the notification speaks the language of the app', (
        tester,
      ) async {
        final app = played(tester);
        await app.send();
        final texts = app.texts;
        expect(app.source.running!.notice.title, texts.locationSending);
        expect(app.source.running!.notice.text, texts.locationIsSent);

        await app.switchLanguage();
        expect(app.texts, isNot(texts));
        expect(app.source.running!.notice.title, app.texts.locationSending);
        await app.stop();
      });
    });
  }

  testWidgets('a refused location brings no question about notifications', (
    tester,
  ) async {
    final app = PlayedDriverApp(tester);
    app.source
      ..block = LocationBlock.permissionMissing
      ..answer = LocationBlock.permissionMissing;
    await app.send();
    expect(app.source.questions, 1);
    expect(app.asked, isEmpty);
    await app.stop();
  });

  testWidgets('the back button ends the app only while the sending is off', (
    tester,
  ) async {
    var ends = 0;
    tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
      SystemChannels.platform,
      (call) async {
        ends += call.method == 'SystemNavigator.pop' ? 1 : 0;
        return null;
      },
    );
    final app = PlayedDriverApp(tester);
    await app.send();
    app.asked.clear();

    await tester.binding.handlePopRoute();
    await tester.pumpAndSettle();
    expect(app.asked, ['back']);
    expect(ends, 0);
    expect(find.byType(LocationPart), findsOneWidget);
    expect(app.source.running, isNotNull);

    await app.tapSwitch();
    expect(app.source.running, isNull);
    await tester.binding.handlePopRoute();
    await tester.pumpAndSettle();
    expect(app.asked, ['back']);
    expect(ends, 1);
    await app.stop();
  });

  testWidgets('the sending goes on after a new start, on every screen', (
    tester,
  ) async {
    final app = PlayedDriverApp(tester);
    await app.send();
    await app.drive(1);
    // Nobody is asked again, and the wish of the driver holds.
    app.asked.clear();
    await app.start();
    expect(app.source.running, isNotNull);
    expect(app.asked, isEmpty);

    // A hidden app goes on with the sending and with the channel.
    await app.leave();
    await app.drive(6);
    expect(app.core.channel.value, ChannelState.connected);
    expect(app.server.points, hasLength(greaterThan(1)));
    await app.comeBack();

    await app.tap(app.texts.signOut);
    expect(find.byType(PhoneField), findsOneWidget);
    expect(app.source.running, isNull);
    expect(app.store.points, isEmpty);
    expect(app.store.words, isEmpty);
    await app.stop();
  });

  testWidgets('a required update ends the sending and keeps the wish', (
    tester,
  ) async {
    final app = PlayedDriverApp(tester);
    await app.send();
    app.server.minimumVersion = '2.0.0';
    await app.leaveAndComeBack();

    expect(find.text(app.texts.updateApp), findsWidgets);
    expect(app.source.running, isNull);
    expect(app.store.words, isNotEmpty);
    await app.stop();
  });

  group('the Android part of the app', () {
    const channel = MethodChannel('dev.taxi.driver/phone');
    final messenger =
        TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger;
    tearDown(() => messenger.setMockMethodCallHandler(channel, null));

    test('gets the two calls by their names', () async {
      final calls = <String>[];
      messenger.setMockMethodCallHandler(channel, (call) async {
        calls.add(call.method);
        return null;
      });
      await const AndroidDriverPhone().askForNotifications();
      await const AndroidDriverPhone().goToBack();
      expect(calls, ['ask_for_notifications', 'go_to_back']);
    });

    test('is missing on iOS, and nothing happens', () async {
      await const AndroidDriverPhone().askForNotifications();
      await const AndroidDriverPhone().goToBack();
    });
  });
}
