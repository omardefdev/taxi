import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_rider/screens/cancellation_screen.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_rider/screens/trip_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';

import 'played_rider_app.dart';

/// «إلغاء الرحلة» (S-R-10), in the search and with a driver (AC-25-n).
void main() {
  /// The reasons on the screen, in their order.
  List<String> reasons(PlayedRiderApp app) => [
    for (final tile in app.tester.widgetList<RadioListTile<CancellationReason>>(
      find.byType(RadioListTile<CancellationReason>),
    ))
      (tile.title! as Text).data!,
  ];

  CancellationReason? chosen(PlayedRiderApp app) => app.tester
      .widget<RadioGroup<CancellationReason>>(
        find.byType(RadioGroup<CancellationReason>),
      )
      .groupValue;

  bool canSend(PlayedRiderApp app) => app.button.onPressed != null;

  List<PlayedRequest> sent(PlayedRiderApp app) =>
      app.server.of(Operations.cancelTrip);

  void expectNotCancelled(PlayedRiderApp app) {
    expect(find.text(app.texts.tripCancelled), findsNothing);
    expect(find.byType(MainMapScreen), findsNothing);
  }

  testInBoth('three reasons in the search, and none is chosen', (app) async {
    await app.requestTrip();
    await app.openCancellation();
    final texts = app.texts;
    expect(reasons(app), [
      texts.riderChangedMind,
      texts.riderWrongAddress,
      texts.riderOther,
    ]);
    expect(chosen(app), isNull);
    expect(canSend(app), isFalse);
    expect(sent(app), isEmpty);
  });

  testInBoth('five reasons with a driver', (app) async {
    final trip = await app.rideWith();
    final texts = app.texts;
    final all = [
      texts.riderChangedMind,
      texts.riderDriverLate,
      texts.riderWrongAddress,
      texts.riderDriverAsked,
      texts.riderOther,
    ];
    for (final move in [(_) {}, app.trips.arrive]) {
      move(trip);
      await app.tester.pumpAndSettle();
      await app.openCancellation();
      expect(reasons(app), all);
      expect(chosen(app), isNull);
      expect(canSend(app), isFalse);
      await app.tap(texts.keepTrip);
      expect(find.byType(TripScreen), findsOneWidget);
    }
    expect(sent(app), isEmpty);
  });

  testInBoth('each reason goes out as it was chosen', (app) async {
    await app.chooseBoth();
    final texts = app.texts;
    final search = [
      (texts.riderChangedMind, 'rider_changed_mind'),
      (texts.riderWrongAddress, 'rider_wrong_address'),
    ];
    for (final (isHeld, words, reason) in [
      for (final (words, reason) in search) (false, words, reason),
      for (final (words, reason) in [
        ...search,
        (texts.riderDriverLate, 'rider_driver_late'),
        (texts.riderDriverAsked, 'rider_driver_asked'),
      ])
        (true, words, reason),
    ]) {
      await app.tap(texts.requestTrip);
      final trip = app.trips.all.last;
      if (isHeld) {
        app.trips.accept(trip);
        await app.tester.pumpAndSettle();
      }
      await app.openCancellation();
      await app.tap(words);
      expect(canSend(app), isTrue);
      await app.press();
      await app.rest();
      expect(sent(app).last.uri.path, endsWith('/trips/${trip.id}/cancel'));
      expect(sent(app).last.body, {'reason': reason});
      expect(trip.state, TripState.cancelled);
      expect(find.byType(MainMapScreen), findsOneWidget);
    }
    expect(sent(app), hasLength(6));
  });

  testInBoth('another reason needs its words', (app) async {
    final trip = await app.rideWith();
    await app.openCancellation();
    final field = app.field(app.texts.ownReason);
    expect(field, findsNothing);
    await app.tap(app.texts.riderOther);
    expect(field, findsOneWidget);
    expect(canSend(app), isFalse);
    await app.tester.enterText(field, '   ');
    await app.tester.pump();
    expect(canSend(app), isFalse);

    // The server says what it does not take, and the words stand at the field.
    await app.tester.enterText(field, 'س' * 201);
    await app.tester.pump();
    await app.press();
    expect(trip.state, TripState.accepted);
    expectNotCancelled(app);
    expect(find.byType(Notice), findsNothing);
    expect(
      find.text(
        app.core.language.value == AppLanguage.arabic
            ? 'القيمة المسموحة من 1 إلى 200.'
            : 'The value must be 1 to 200.',
      ),
      findsOneWidget,
    );
    await app.tester.enterText(field, '  سبب للاختبار ');
    await app.tester.pumpAndSettle();
    expect(find.textContaining('200'), findsNothing);
    await app.press();
    await app.rest();
    expect(sent(app).last.body, {
      'reason': 'rider_other',
      'text': 'سبب للاختبار',
    });
    expect(trip.state, TripState.cancelled);
  });

  testInBoth('words of a reason that is no more chosen stay here', (app) async {
    await app.rideWith();
    await app.openCancellation();
    await app.tap(app.texts.riderOther);
    await app.tester.enterText(app.field(app.texts.ownReason), 'كلمات');
    await app.tap(app.texts.riderDriverLate);
    await app.press();
    await app.rest();
    expect(sent(app).single.body, {'reason': 'rider_driver_late'});
  });

  for (final isHeld in [false, true]) {
    testInBoth('a cancellation leads home with both points, '
        '${isHeld ? 'with a driver' : 'in the search'}', (app) async {
      final trip = isHeld ? await app.rideWith() : await app.requestTrip();
      final estimates = app.estimates;
      await app.openCancellation();
      await app.tap(app.texts.riderChangedMind);
      await app.press();
      await app.rest();
      final texts = app.texts;
      expect(trip.state, TripState.cancelled);
      expect(find.byType(CancellationScreen), findsNothing);
      expect(find.byType(TripScreen), findsNothing);
      expect(find.byType(MainMapScreen), findsOneWidget);
      expect(find.text(texts.openTrip), findsNothing);
      expect(find.text(texts.lastTrip), findsNothing);
      for (final name in [
        PlayedRiderApp.cafe.name,
        PlayedRiderApp.street.name!,
      ]) {
        expect(find.text(PlayedRiderApp.isolated(name)), findsOneWidget);
      }
      // A new estimate, and nothing that is requested by itself.
      expect(app.estimates, estimates + 1);
      expect(app.canRequest, isTrue);
      expect(app.server.of(Operations.requestTrip), hasLength(1));
    });
  }

  testInBoth('nothing is cancelled before the server said so', (app) async {
    final trip = await app.rideWith();
    await app.openCancellation();
    await app.tap(app.texts.riderChangedMind);
    app.server.hold();
    await app.tester.tap(find.byType(MainButton));
    await app.tester.pump();
    await app.tester.pump(const Duration(seconds: 1));
    expect(app.button.isBusy, isTrue);
    expectNotCancelled(app);
    // Neither another reason nor a second press counts meanwhile.
    await app.tester.tap(find.text(app.texts.riderDriverLate));
    await app.tester.tap(find.byType(MainButton));
    await app.tester.pump();
    // "Keep the trip" would promise what may no longer hold.
    await app.tester.tap(find.text(app.texts.keepTrip));
    await app.tester.pump();
    await app.tester.pump(const Duration(seconds: 1));
    await app.tester.pump();
    expect(find.byType(CancellationScreen), findsOneWidget);
    app.server.letGo();
    await app.rest();
    expect(sent(app).single.body, {'reason': 'rider_changed_mind'});
    expect(trip.state, TripState.cancelled);
    expect(find.byType(MainMapScreen), findsOneWidget);
  });

  for (final hasChannel in [true, false]) {
    testInBoth('a ride that began in the same moment goes on, '
        '${hasChannel ? 'with' : 'without'} the channel', (app) async {
      final trip = await app.rideTo(TripState.arrived);
      if (!hasChannel) {
        app.phone.channel
          ..isReachable = false
          ..drop();
        await app.tester.pump();
      }
      await app.openCancellation();
      await app.tap(app.texts.riderChangedMind);
      app.server.instead[Operations.cancelTrip] = (request) {
        app.trips.start(trip);
        return request.refuse(ErrorCodes.invalidTransition);
      };
      final before = app.readings;
      await app.press();
      expect(app.readings, greaterThan(before));
      expect(find.text(app.texts.cancellationTooLate), findsOneWidget);
      expect(find.text(app.texts.tripInProgress), findsOneWidget);
      expect(find.byType(RadioListTile<CancellationReason>), findsNothing);
      expectNotCancelled(app);
      await app.tap(app.texts.showTrip);
      expect(find.byType(TripScreen), findsOneWidget);
      expect(find.text(app.texts.tripInProgress), findsOneWidget);
      expect(find.text(app.texts.cancelTrip), findsNothing);
      expect(app.codeOf(trip), findsNothing);
    });
  }

  testInBoth('a ride that begins before the press sends nothing', (app) async {
    final trip = await app.rideTo(TripState.arrived);
    await app.openCancellation();
    await app.tap(app.texts.riderChangedMind);
    app.trips.start(trip);
    await app.tester.pumpAndSettle();
    expect(find.text(app.texts.cancellationTooLate), findsOneWidget);
    expect(sent(app), isEmpty);
  });

  testInBoth('a driver who comes or goes changes the reasons', (app) async {
    final trip = await app.requestTrip();
    await app.openCancellation();
    await app.tap(app.texts.riderWrongAddress);
    app.trips.accept(trip);
    await app.tester.pumpAndSettle();
    expect(reasons(app), hasLength(5));
    expect(chosen(app), CancellationReason.riderWrongAddress);
    await app.tap(app.texts.riderDriverLate);
    app.trips.giveBack(trip);
    await app.tester.pumpAndSettle();
    expect(reasons(app), hasLength(3));
    expect(chosen(app), isNull);
    expect(canSend(app), isFalse);
  });

  testInBoth('a driver who gives the trip back in the same moment does not '
      'save it', (app) async {
    final trip = await app.rideWith();
    await app.openCancellation();
    await app.tap(app.texts.riderDriverLate);
    app.server.hold();
    await app.tester.tap(find.byType(MainButton));
    await app.tester.pump();
    app.trips.giveBack(trip);
    await app.tester.pump();
    app.server.letGo();
    await app.rest();
    expect(trip.state, TripState.cancelled);
    expect(find.byType(MainMapScreen), findsOneWidget);
    expect(find.text(app.texts.lastTrip), findsNothing);
  });

  testInBoth('without an answer the trip stays as it was', (app) async {
    final trip = await app.rideWith();
    await app.openCancellation();
    await app.tap(app.texts.riderDriverAsked);
    app.server.isOnline = false;
    await app.press();
    expect(find.text(app.texts.noConnection), findsOneWidget);
    expect(trip.state, TripState.accepted);
    expectNotCancelled(app);
    expect(chosen(app), CancellationReason.riderDriverAsked);
    app.server.isOnline = true;
    await app.press();
    await app.rest();
    expect(trip.state, TripState.cancelled);
    expect(find.byType(MainMapScreen), findsOneWidget);
  });

  testInBoth('the way back cancels nothing', (app) async {
    final trip = await app.rideWith();
    for (final isButton in [true, false]) {
      await app.openCancellation();
      await app.tap(app.texts.riderChangedMind);
      isButton ? await app.tap(app.texts.keepTrip) : await app.goBack();
      expect(find.byType(CancellationScreen), findsNothing);
      expect(find.byType(TripScreen), findsOneWidget);
      expect(app.codeOf(trip), findsOneWidget);
    }
    expect(sent(app), isEmpty);
    expect(trip.state, TripState.accepted);
  });

  testInBoth('a trip that somebody else cancelled says so', (app) async {
    final trip = await app.rideWith();
    await app.openCancellation();
    app.trips.cancelByStaff(trip);
    await app.tester.pumpAndSettle();
    expect(find.text(app.texts.tripCancelledByStaff), findsOneWidget);
    expect(find.text(app.texts.cancellationTooLate), findsNothing);
    await app.tap(app.texts.showTrip);
    expect(find.text(app.texts.tripCancelledByStaff), findsOneWidget);
    await app.tap(app.texts.backToMap);
    await app.rest();
    expect(find.byType(MainMapScreen), findsOneWidget);
  });
}
