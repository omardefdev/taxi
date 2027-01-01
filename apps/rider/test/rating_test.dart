import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_rider/components/rating_form.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_ui/taxi_ui.dart';

import 'played_rider_app.dart';

/// The completed trip and its rating (the second part of S-R-11, AC-25-p and AC-25-q).
void main() {
  const comment = 'تعليق من اختبار';

  List<PlayedRequest> sent(PlayedRiderApp app) =>
      app.server.of(Operations.rateTrip);

  bool canSend(PlayedRiderApp app) => app.button.onPressed != null;

  /// How many stars are full.
  int stars(PlayedRiderApp app) =>
      app.tester.widget<Stars>(find.byType(Stars)).count;

  /// What the rider said of a criterion, or null.
  bool? mark(PlayedRiderApp app, String criterion) {
    bool isOn(String words) => app.tester
        .widget<IconButton>(
          find.ancestor(
            of: find.byTooltip(words),
            matching: find.byType(IconButton),
          ),
        )
        .isSelected!;
    final texts = app.texts;
    final (good, bad) = (
      isOn(texts.markedGood(criterion)),
      isOn(texts.markedBad(criterion)),
    );
    expect(good && bad, isFalse);
    return good
        ? true
        : bad
        ? false
        : null;
  }

  Future<void> fill(PlayedRiderApp app) async {
    final texts = app.texts;
    await app.giveStars(4);
    await app.tapSign(texts.markedGood(texts.safeDriving));
    await app.tapSign(texts.markedBad(texts.goodTreatment));
    await app.tapSign(texts.markedGood(texts.punctuality));
    await app.tester.enterText(app.field(texts.comment), comment);
    await app.tester.pumpAndSettle();
  }

  void expectFilled(PlayedRiderApp app) {
    final texts = app.texts;
    expect(stars(app), 4);
    expect(mark(app, texts.safeDriving), isTrue);
    expect(mark(app, texts.goodTreatment), isFalse);
    expect(mark(app, texts.cleanVehicle), isNull);
    expect(mark(app, texts.punctuality), isTrue);
    expect(find.text(comment), findsOneWidget);
    expect(canSend(app), isTrue);
  }

  void expectRated(PlayedRiderApp app, int count) {
    expect(find.text(app.texts.ratingThanks), findsOneWidget);
    expect(stars(app), count);
    expect(find.byType(RatingForm), findsNothing);
    expect(find.text(app.texts.sendRating), findsNothing);
    expect(find.text(app.texts.notNow), findsNothing);
    expect(find.text(app.texts.backToMap), findsOneWidget);
  }

  /// The app follows no trip any more.
  Future<void> expectHome(PlayedRiderApp app) async {
    await app.rest();
    expect(find.byType(MainMapScreen), findsOneWidget);
    expect(find.text(app.texts.lastTrip), findsNothing);
    expect(find.text(app.texts.openTrip), findsNothing);
  }

  testInBoth('a completed trip is paid, and has its number', (app) async {
    final trip = await app.rideTo(TripState.completed);
    final texts = app.texts;
    expect(app.words.where((text) => !text.contains('©')).take(5), [
      texts.tripCompleted,
      texts.tripPaid,
      texts.finalFare(amountText(texts, playedFinalFare.total)),
      texts.invoiceNumber(DirectionOfText.leftToRight('5301')),
      texts.rateTrip,
    ]);
    expect(find.text(texts.callDriver), findsNothing);
    expect(
      PlayedRiderApp.withText(trip.driver!.phone!.substring(4)),
      findsNothing,
    );
    expect(app.map.markers!.keys, unorderedEquals(['start', 'end']));
  });

  testInBoth('the received amount stands there when it is another one', (
    app,
  ) async {
    const received = Money(amount: '25000.00', currency: 'SYP');
    await app.rideTo(TripState.completed, received: received);
    final texts = app.texts;
    expect(
      find.text(texts.collectedCash(amountText(texts, received))),
      findsOneWidget,
    );
    expect(
      find.text(texts.finalFare(amountText(texts, playedFinalFare.total))),
      findsOneWidget,
    );
  });

  testInBoth('a criterion is good, not good or left out', (app) async {
    await app.rideTo(TripState.completed);
    final texts = app.texts;
    expect(stars(app), 0);
    expect(canSend(app), isFalse);
    for (final criterion in [
      texts.safeDriving,
      texts.goodTreatment,
      texts.cleanVehicle,
      texts.punctuality,
    ]) {
      expect(find.text(criterion), findsOneWidget);
      expect(mark(app, criterion), isNull);
      await app.tapSign(texts.markedGood(criterion));
      expect(mark(app, criterion), isTrue);
      await app.tapSign(texts.markedBad(criterion));
      expect(mark(app, criterion), isFalse);
      await app.tapSign(texts.markedBad(criterion));
      expect(mark(app, criterion), isNull);
    }
    expect(find.text(texts.ratingIsFinal), findsOneWidget);
    // Without a star nothing goes out.
    expect(canSend(app), isFalse);
    for (final count in [1, 5, 2]) {
      await app.giveStars(count);
      expect(stars(app), count);
      expect(canSend(app), isTrue);
    }
    expect(sent(app), isEmpty);
  });

  testInBoth('a rating with everything', (app) async {
    final trip = await app.rideTo(TripState.completed);
    await fill(app);
    expectFilled(app);
    await app.press();
    expect(sent(app).single.uri.path, endsWith('/trips/${trip.id}/rating'));
    expect(sent(app).single.body, {
      'stars': 4,
      'criteria': [
        {'criterion': 'SafeDriving', 'isGood': true},
        {'criterion': 'GoodTreatment', 'isGood': false},
        {'criterion': 'Punctuality', 'isGood': true},
      ],
      'comment': comment,
    });
    expectRated(app, 4);
    await app.tap(app.texts.backToMap);
    await expectHome(app);
  });

  testInBoth('a rating of a star alone', (app) async {
    await app.rideTo(TripState.completed);
    await app.giveStars(1);
    await app.tester.enterText(app.field(app.texts.comment), '  ');
    await app.tester.pumpAndSettle();
    await app.press();
    final body = sent(app).single.body! as Map<String, Object?>;
    expect(body['stars'], 1);
    expect(body['criteria'] ?? const <Object>[], isEmpty);
    expect(body['comment'], isNull);
    expectRated(app, 1);
  });

  testInBoth('nothing says "rated" before the server does', (app) async {
    await app.rideTo(TripState.completed);
    await app.giveStars(5);
    app.server.hold();
    final button = find.byType(MainButton);
    await app.tester.tap(button);
    await app.tester.pump();
    await app.tester.pump(const Duration(seconds: 1));
    expect(find.text(app.texts.ratingThanks), findsNothing);
    expect(app.button.isBusy, isTrue);
    await app.tester.tap(button);
    await app.tester.pump();
    app.server.letGo();
    await app.tester.pumpAndSettle();
    expect(sent(app), hasLength(1));
    expectRated(app, 5);
  });

  testInBoth('a second try after a lost answer stores no second rating', (
    app,
  ) async {
    final trip = await app.rideTo(TripState.completed);
    await app.giveStars(4);
    app.server.losesAnswerTo.add(Operations.rateTrip);
    await app.press();
    expect(find.text(app.texts.noConnection), findsOneWidget);
    expect(find.text(app.texts.ratingThanks), findsNothing);
    expect(trip.rating!.stars, 4);
    app.server.losesAnswerTo.clear();
    await app.giveStars(2);
    final before = app.readings;
    await app.press();
    expect(sent(app), hasLength(2));
    expect(app.readings, before + 1);
    // What the server has, and not what was tried last.
    expect(trip.rating!.stars, 4);
    expectRated(app, 4);
  });

  testInBoth('a time that has ended leaves no form', (app) async {
    final trip = await app.rideTo(TripState.completed);
    await app.giveStars(3);
    trip.ratingEndsAt = app.server.now;
    await app.press();
    expect(
      find.text(
        app.core.language.value == AppLanguage.arabic
            ? 'انتهت مدة التقييم'
            : 'The time for a rating is over',
      ),
      findsOneWidget,
    );
    expect(find.byType(RatingForm), findsNothing);
    expect(find.text(app.texts.sendRating), findsNothing);
    expect(trip.rating, isNull);
    await app.tap(app.texts.backToMap);
    await expectHome(app);
  });

  testInBoth('a comment that the server refuses', (app) async {
    final trip = await app.rideTo(TripState.completed);
    await app.giveStars(5);
    final field = app.field(app.texts.comment);
    await app.tester.enterText(field, 'س' * 501);
    await app.tester.pumpAndSettle();
    await app.tester.ensureVisible(find.text(app.texts.tripCompleted));
    await app.press();
    final words = find.text(
      app.core.language.value == AppLanguage.arabic
          ? 'القيمة المسموحة من 0 إلى 500.'
          : 'The value must be 0 to 500.',
    );
    // The sheet shows what is wrong, wherever it was.
    expect(field.hitTestable(), findsOneWidget);
    expect(words.hitTestable(), findsOneWidget);
    expect(find.byType(Notice), findsNothing);
    expect(stars(app), 5);
    expect(trip.rating, isNull);
    await app.tester.enterText(field, comment);
    await app.tester.pumpAndSettle();
    await app.press();
    expect(trip.rating!.comment, comment);
    expectRated(app, 5);
  });

  testInBoth('without an answer the form stays as the rider filled it', (
    app,
  ) async {
    final trip = await app.rideTo(TripState.completed);
    await fill(app);
    app.server.isOnline = false;
    await app.press();
    expect(find.text(app.texts.noConnection), findsOneWidget);
    expect(trip.rating, isNull);
    expectFilled(app);
    app.server.isOnline = true;
    await app.press();
    expect(find.text(app.texts.noConnection), findsNothing);
    expectRated(app, 4);
  });

  testInBoth('"not now" leaves the rating out', (app) async {
    for (final isButton in [true, false]) {
      final trip = app.trips.all.isEmpty
          ? await app.rideTo(TripState.completed)
          : await _another(app);
      await app.giveStars(2);
      isButton ? await app.tap(app.texts.notNow) : await app.goBack();
      await expectHome(app);
      expect(trip.rating, isNull);
      expect(app.canRequest, isTrue);
    }
    expect(sent(app), isEmpty);
  });

  testInBoth('a trip without a time for its rating has no form', (app) async {
    app.trips.ratingWindow = Duration.zero;
    await app.rideTo(TripState.completed);
    expect(find.byType(RatingForm), findsNothing);
    expect(find.text(app.texts.sendRating), findsNothing);
    expect(find.text(app.texts.notNow), findsNothing);
    expect(find.text(app.texts.tripPaid), findsOneWidget);
    await app.tap(app.texts.backToMap);
    await expectHome(app);
  });

  testInBoth('the comment stays in sight above a keyboard', (app) async {
    final tester = app.tester;
    tester.view
      ..physicalSize = const Size(360, 640)
      ..devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await app.rideTo(TripState.completed);
    await app.giveStars(3);
    final field = app.field(app.texts.comment);
    await tester.ensureVisible(field);
    await tester.tap(field);
    await tester.pumpAndSettle();
    tester.view.viewInsets = const FakeViewPadding(bottom: 290);
    await tester.pumpAndSettle();
    await tester.enterText(field, comment);
    await tester.pumpAndSettle();
    final place = tester.getRect(field);
    expect(field.hitTestable(), findsOneWidget);
    expect(place.top, greaterThanOrEqualTo(0));
    expect(place.bottom, lessThanOrEqualTo(640 - 290));
  });
}

/// Requests the next trip of the same rider, up to its end.
Future<PlayedTrip> _another(PlayedRiderApp app) async {
  await app.tap(app.texts.requestTrip);
  final trip = app.trips.all.last;
  app.trips
    ..accept(trip)
    ..arrive(trip)
    ..start(trip)
    ..end(trip)
    ..complete(trip);
  await app.tester.pumpAndSettle();
  return trip;
}
