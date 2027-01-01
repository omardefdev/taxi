import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_ui/taxi_ui.dart';

import 'played_rider_app.dart';

/// The payment (the first part of S-R-11): what the rider pays to the driver in cash (AC-25-o).
void main() {
  Money pounds(String amount) => Money(amount: amount, currency: 'SYP');

  int hundredths(Money money) => int.parse(money.amount.replaceFirst('.', ''));

  List<String> words(PlayedRiderApp app) => [
    for (final text in app.words)
      if (!text.contains('©')) text,
  ];

  testInBoth('the final fare with its parts, and nothing to press for it', (
    app,
  ) async {
    await app.rideTo(TripState.awaitingPayment);
    final texts = app.texts;
    String amount(String amount) => amountText(texts, pounds(amount));
    expect(words(app), [
      texts.tripAwaitingPayment,
      texts.payDriver,
      texts.finalFare(amount('25500.00')),
      texts.estimatedFare(amount('25000.00')),
      texts.flagFall,
      amount('5000.00'),
      texts.fareOfDistance(texts.kilometres('7.9')),
      amount('17437.50'),
      texts.fareOfTime(texts.minutes(26)),
      amount('3120.00'),
      // The minimum added nothing.
      texts.rounding,
      amount('-57.50'),
      texts.finalFareFollows,
      texts.driverConfirms,
      texts.help,
      texts.callDriver,
    ]);
    expect(texts.payDriver, switch (app.core.language.value) {
      AppLanguage.arabic => 'ادفع للسائق نقداً',
      AppLanguage.english => 'Pay the driver in cash',
    });
    // The two buttons that call and the way back, and none for the payment.
    expect(find.byType(MainButton), findsNothing);
    expect(
      find.byWidgetPredicate((widget) => widget is ButtonStyleButton),
      findsNWidgets(3),
    );
    expect(app.map.markers!.keys, unorderedEquals(['start', 'end']));
    expect(app.map.line, hasLength(3));
  });

  testInBoth('a fare of the minimum without a rounding', (app) async {
    await app.rideTo(TripState.awaitingPayment, fare: smallestFare);
    final texts = app.texts;
    expect(find.text(texts.upToMinimum), findsOneWidget);
    expect(find.text(amountText(texts, pounds('7669.75'))), findsOneWidget);
    expect(find.text(texts.rounding), findsNothing);
    expect(
      find.text(texts.fareOfDistance(texts.metres('834'))),
      findsOneWidget,
    );
    expect(find.text(texts.fareOfTime(texts.minutes(4))), findsOneWidget);
  });

  for (final (name, total) in [
    ('higher than', '31000.00'),
    ('lower than', '19500.00'),
    ('the same as', '25000.00'),
  ]) {
    testInBoth('a final fare $name the estimate', (app) async {
      await app.rideTo(
        TripState.awaitingPayment,
        fare: FinalFareAnswer(
          total: pounds(total),
          flagFall: pounds(total),
          distance: pounds('0.00'),
          time: pounds('0.00'),
          minimum: pounds('0.00'),
          rounding: pounds('0.00'),
          distanceMetres: 1200,
          durationSeconds: 300,
          distanceMethod: DistanceMethod.matched,
        ),
      );
      final texts = app.texts;
      final last = find.text(texts.finalFare(amountText(texts, pounds(total))));
      final first = find.text(
        texts.estimatedFare(amountText(texts, pounds('25000.00'))),
      );
      expect(last, findsOneWidget);
      expect(first, findsOneWidget);
      expect(
        app.tester.getTopLeft(first).dy,
        greaterThan(app.tester.getTopLeft(last).dy),
      );
      expect(find.text(texts.finalFareFollows), findsOneWidget);
      // Both parts of a ride stay, whatever they cost.
      expect(
        find.text(texts.fareOfDistance(texts.kilometres('1.2'))),
        findsOneWidget,
      );
      expect(find.text(texts.fareOfTime(texts.minutes(5))), findsOneWidget);
    });
  }

  test('the parts of a played fare add up to it', () {
    for (final fare in [playedFinalFare, smallestFare]) {
      expect(
        [
          fare.flagFall,
          fare.distance,
          fare.time,
          fare.minimum,
          fare.rounding,
        ].map(hundredths).reduce((sum, part) => sum + part),
        hundredths(fare.total),
      );
    }
  });

  testInBoth('the payment ends by the word of the driver alone', (app) async {
    final trip = await app.rideTo(TripState.awaitingPayment);
    await app.tester.pump(const Duration(minutes: 2));
    await app.tester.pumpAndSettle();
    expect(find.text(app.texts.tripAwaitingPayment), findsOneWidget);
    expect(find.text(app.texts.tripPaid), findsNothing);
    app.trips.complete(trip);
    await app.tester.pumpAndSettle();
    expect(find.text(app.texts.tripPaid), findsOneWidget);
    expect(find.text(app.texts.payDriver), findsNothing);
  });
}
