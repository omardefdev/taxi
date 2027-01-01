import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_ui/taxi_ui.dart';

import 'played_rider_app.dart';

/// The place of a trip that has a driver (S-R-09): what the sheet shows in each state, the trip code, the driver with
/// the vehicle, and the call (AC-25-h to AC-25-k).
void main() {
  const driver = PlayedDriver.first;

  /// What stands on the screen from its top to its bottom, without the credit of the map.
  List<String> words(PlayedRiderApp app) => [
    for (final text in app.tester.widgetList<Text>(find.byType(Text)))
      if ((text.data ?? text.textSpan!.toPlainText()) case final shown
          when !shown.contains('©'))
        shown,
  ];

  List<String> driverIn(Texts texts) => [
    DirectionOfText.own(driver.firstName!),
    texts.averageRating(DirectionOfText.leftToRight('4.8')),
  ];

  List<String> vehicleIn(Texts texts, AppLanguage language) {
    final vehicle = driver.vehicleIn(language.code);
    return [
      DirectionOfText.own(vehicle.typeName),
      vehicle.colourName,
      '${texts.plate}: ${DirectionOfText.leftToRight(driver.plate)}',
      texts.vehicleMark(DirectionOfText.own(driver.mark!)),
    ];
  }

  List<String> factsOf(PlayedRiderApp app, PlayedTrip trip) => [
    app.texts.serviceType(
      PlayedRiderApp.isolated(trip.type.nameIn(app.core.language.value.code)),
    ),
    app.texts.estimatedFare(amountText(app.texts, trip.type.fare)),
    app.texts.tripNumber(DirectionOfText.leftToRight('${trip.number}')),
  ];

  testInBoth('a driver who accepted', (app) async {
    final trip = await app.rideWith();
    final texts = app.texts;
    expect(words(app), [
      texts.tripAccepted,
      texts.arrivalTime(texts.minutes(9)),
      ...driverIn(texts),
      ...vehicleIn(texts, app.core.language.value),
      ...factsOf(app, trip),
      texts.cancelTrip,
      texts.help,
      texts.tripCode,
      trip.code,
      texts.callDriver,
      texts.tripCodeText,
    ]);
    expect(app.map.markers!.keys, unorderedEquals(['start', 'end', 'vehicle']));
    expect(app.map.line, isNotEmpty);
  });

  testInBoth('a driver who arrived', (app) async {
    final trip = await app.rideTo(TripState.arrived);
    final texts = app.texts;
    expect(words(app), [
      texts.tripArrived,
      texts.driverWaits,
      ...driverIn(texts),
      ...vehicleIn(texts, app.core.language.value),
      ...factsOf(app, trip),
      texts.cancelTrip,
      texts.help,
      texts.tripCode,
      trip.code,
      texts.callDriver,
      texts.tripCodeText,
    ]);
    expect(app.map.markers!.keys, unorderedEquals(['start', 'vehicle']));
    expect(app.map.line, isEmpty);
  });

  testInBoth('the ride has no code and no cancellation', (app) async {
    final trip = await app.rideTo(TripState.arrived);
    final code = trip.code!;
    app.trips.start(trip);
    await app.tester.pumpAndSettle();
    final texts = app.texts;
    // The last question for a way is not 15 seconds old.
    expect(words(app), [
      texts.tripInProgress,
      ...driverIn(texts),
      ...vehicleIn(texts, app.core.language.value),
      ...factsOf(app, trip),
      texts.help,
      texts.callDriver,
    ]);
    expect(PlayedRiderApp.withText(code), findsNothing);
    expect(app.map.markers!.keys, unorderedEquals(['end', 'vehicle']));
    // The planned line, until the way of the driver is known.
    expect(app.map.line, hasLength(3));
    await app.tester.pump(const Duration(seconds: 15));
    await app.tester.pumpAndSettle();
    expect(
      find.text(texts.timeToDestination(texts.minutes(9))),
      findsOneWidget,
    );
  });

  testInBoth('before the first place nobody knows where the driver is', (
    app,
  ) async {
    final trip = await app.rideWith(at: null);
    expect(find.text(app.texts.driverPlaceUnknown), findsOneWidget);
    expect(app.vehicle, isNull);
    expect(app.routes, 0);
    await app.drive(trip, PlayedRiderApp.nearby);
    expect(find.text(app.texts.driverPlaceUnknown), findsNothing);
    expect(app.vehicle, isNotNull);
    expect(app.routes, 1);
  });

  testInBoth('a driver without an average, and a vehicle without a mark', (
    app,
  ) async {
    await app.rideWith(driver: PlayedDriver.second);
    final texts = app.texts;
    expect(find.text(texts.newDriver), findsOneWidget);
    expect(
      PlayedRiderApp.withText(texts.averageRating('').trim()),
      findsNothing,
    );
    expect(PlayedRiderApp.withText(texts.vehicleMark('').trim()), findsNothing);
    expect(PlayedRiderApp.withText(PlayedDriver.second.plate), findsOneWidget);
  });

  testInBoth('the name of each colour with its dot, and an unknown one', (
    app,
  ) async {
    final trip = await app.rideWith();
    Iterable<Color?> dots() => app.tester
        .widgetList<DecoratedBox>(find.byType(DecoratedBox))
        .map((box) => box.decoration)
        .whereType<BoxDecoration>()
        .where((look) => look.shape == BoxShape.circle)
        .map((look) => look.color);
    final seen = <Color>{};
    for (final colour in VehicleColour.values.where(
      (colour) => colour != VehicleColour.unknown,
    )) {
      app.trips
        ..giveBack(trip)
        ..accept(
          trip,
          driver: PlayedDriver(
            firstName: 'سامر',
            average: 5,
            phone: null,
            plate: '000-${colour.index}',
            arabicType: 'نوع',
            englishType: 'Type',
            colour: colour,
            arabicColour: 'لون ${colour.index}',
            englishColour: 'Colour ${colour.index}',
            mark: null,
          ),
        );
      await app.tester.pumpAndSettle();
      expect(
        find.text(
          app.core.language.value == AppLanguage.arabic
              ? 'لون ${colour.index}'
              : 'Colour ${colour.index}',
        ),
        findsOneWidget,
      );
      expect(dots().single, VehicleColours.of(colour));
      expect(seen.add(dots().single!), isTrue);
    }
    expect(seen, hasLength(12));

    // A later version of the server has another one.
    app.server.instead[Operations.getTrip] = (request) {
      final answer = trip.toAnswer(request.language!).toJson();
      return PlayedAnswer.json({
        ...answer,
        'vehicle': {
          ...answer['vehicle']! as Map<String, Object?>,
          'colour': 'Turquoise',
          'colourName': 'لون 99',
        },
      });
    };
    app.trips.renewCode(trip);
    await app.tester.pumpAndSettle();
    expect(find.text('لون 99'), findsOneWidget);
    expect(dots(), isEmpty);
  });

  testInBoth('the code is large, from left to right, and the newest one', (
    app,
  ) async {
    final trip = await app.rideWith();
    void expectCode(String code) {
      expect(trip.code, code);
      final text = app.tester.widget<Text>(find.text(code));
      expect(text.textDirection, TextDirection.ltr);
      final context = app.tester.element(find.text(code));
      expect(text.style, Theme.of(context).textTheme.displaySmall);
      expect(
        text.style!.fontSize,
        greaterThan(Theme.of(context).textTheme.titleLarge!.fontSize!),
      );
      expect(
        find.bySemanticsLabel(
          '${app.texts.tripCode}: ${code.split('').join(' ')}',
        ),
        findsOneWidget,
      );
    }

    final semantics = app.tester.ensureSemantics();
    final first = trip.code!;
    expectCode(first);
    app.trips.renewCode(trip);
    await app.tester.pumpAndSettle();
    expect(find.text(first), findsNothing);
    final second = trip.code!;
    expectCode(second);

    app.trips.giveBack(trip);
    await app.tester.pumpAndSettle();
    expect(find.text(second), findsNothing);
    app.trips.accept(trip, driver: PlayedDriver.second);
    await app.tester.pumpAndSettle();
    expect(trip.code, isNot(second));
    expectCode(trip.code!);

    app.trips.setCode(trip, '48315976');
    app.trips.arrive(trip);
    await app.tester.pumpAndSettle();
    expectCode('48315976');
    semantics.dispose();
  });

  testInBoth('without a code the company helps', (app) async {
    final trip = await app.requestTrip();
    app.trips
      ..accept(trip)
      ..loseCode(trip);
    await app.tester.pumpAndSettle();
    final texts = app.texts;
    for (final move in [(_) {}, app.trips.arrive]) {
      move(trip);
      await app.tester.pumpAndSettle();
      expect(find.text(texts.codeNotShown), findsOneWidget);
      expect(find.text(texts.codeNotShownText), findsOneWidget);
      expect(find.text(texts.tripCode), findsNothing);
      expect(find.text(texts.tripCodeText), findsNothing);
      expect(find.text(texts.callDriver), findsOneWidget);
    }
    // The button of the notice stays in sight.
    await app.tester.tap(find.text(texts.help).last);
    await app.tester.pumpAndSettle();
    expect(app.links.dialled, ['+963112345678']);
    app.trips.renewCode(trip);
    await app.tester.pumpAndSettle();
    expect(find.text(texts.codeNotShown), findsNothing);
    expect(app.codeOf(trip), findsOneWidget);
  });

  testInBoth('the call opens the phone app with the number of the driver', (
    app,
  ) async {
    final trip = await app.rideWith();
    void expectNoNumber() {
      for (final part in ['955', '000731']) {
        expect(PlayedRiderApp.withText(part), findsNothing);
      }
    }

    for (final move in [
      (_) {},
      app.trips.arrive,
      app.trips.start,
      app.trips.end,
    ]) {
      move(trip);
      await app.tester.pumpAndSettle();
      expectNoNumber();
      app.links.dialled.clear();
      await app.tap(app.texts.callDriver);
      expect(app.links.dialled, [driver.phone]);
      expectNoNumber();
    }
    app.trips.complete(trip);
    await app.tester.pumpAndSettle();
    expect(find.text(app.texts.callDriver), findsNothing);
  });

  testInBoth('a phone without a phone app names the number for a moment', (
    app,
  ) async {
    await app.rideWith();
    app.links.isThere = false;
    await app.tap(app.texts.callDriver);
    final message = find.text(
      app.texts.callNumber(DirectionOfText.leftToRight(driver.phone!)),
    );
    expect(message, findsOneWidget);
    await app.tester.pump(const Duration(seconds: 5));
    await app.tester.pumpAndSettle();
    expect(message, findsNothing);
  });

  testInBoth('without a number there is no button that calls', (app) async {
    final trip = await app.requestTrip();
    app.trips.accept(
      trip,
      driver: PlayedDriver(
        firstName: null,
        average: driver.average,
        phone: null,
        plate: driver.plate,
        arabicType: driver.arabicType,
        englishType: driver.englishType,
        colour: driver.colour,
        arabicColour: driver.arabicColour,
        englishColour: driver.englishColour,
        mark: driver.mark,
      ),
    );
    await app.tester.pumpAndSettle();
    expect(app.codeOf(trip), findsOneWidget);
    expect(find.text(app.texts.callDriver), findsNothing);
    // And a driver without a name is «السائق».
    expect(find.text(app.texts.driver), findsOneWidget);
    app.trips
      ..arrive(trip)
      ..start(trip);
    await app.tester.pumpAndSettle();
    expect(find.text(app.texts.callDriver), findsNothing);
    expect(find.text(app.texts.help), findsOneWidget);
  });

  testInBoth('the help is hidden without the number of the company', (
    app,
  ) async {
    app.server.settings.remove(Settings.supportPhone.key);
    await app.rideWith();
    expect(find.text(app.texts.help), findsNothing);
    expect(find.text(app.texts.callDriver), findsOneWidget);
  });

  testInBoth('a trip that was given back has nothing of its driver', (
    app,
  ) async {
    final trip = await app.rideTo(TripState.arrived);
    final code = trip.code!;
    app.trips.giveBack(trip);
    await app.tester.pumpAndSettle();
    final texts = app.texts;
    expect(words(app), [
      texts.tripSearching,
      texts.searchingAgain,
      texts.searchTime('0:00'),
      ...factsOf(app, trip).take(2),
      texts.paymentInCash,
      factsOf(app, trip).last,
      texts.cancelTrip,
    ]);
    expect(PlayedRiderApp.withText(code), findsNothing);
    expect(app.map.markers!.keys, unorderedEquals(['start', 'end']));
    expect(app.map.line, hasLength(3));
  });

  testInBoth('the way back leads home, and the trip goes on', (app) async {
    final trip = await app.rideWith();
    await app.goBack();
    expect(find.text(app.texts.openTrip), findsOneWidget);
    expect(find.text(app.texts.tripAccepted), findsOneWidget);
    expect(app.codeOf(trip), findsNothing);
    await app.tap(app.texts.showTrip);
    expect(app.codeOf(trip), findsOneWidget);
  });

  testInBoth('the code and the call stay in sight on a small phone', (
    app,
  ) async {
    final tester = app.tester;
    tester.view
      ..physicalSize = const Size(360, 640)
      ..devicePixelRatio = 1;
    tester.platformDispatcher.textScaleFactorTestValue = 1.3;
    addTearDown(tester.view.reset);
    addTearDown(tester.platformDispatcher.clearAllTestValues);
    final trip = await app.rideWith();
    void expectInSight() {
      for (final part in [app.codeOf(trip), find.text(app.texts.callDriver)]) {
        expect(part.hitTestable(), findsOneWidget);
        final place = tester.getRect(part);
        expect(place.bottom, lessThanOrEqualTo(640));
        expect(place.left, greaterThanOrEqualTo(0));
        expect(place.right, lessThanOrEqualTo(360));
      }
    }

    for (final move in [(_) {}, app.trips.arrive]) {
      move(trip);
      await tester.pumpAndSettle();
      expectInSight();
      // What does not fit is reached, and hides neither of them.
      final help = find.text(app.texts.help);
      await tester.ensureVisible(help);
      await tester.pumpAndSettle();
      expect(help.hitTestable(), findsOneWidget);
      expectInSight();
      // No more than the sheet may take.
      final sheet = tester.getRect(
        find
            .ancestor(of: app.codeOf(trip), matching: find.byType(SafeArea))
            .first,
      );
      expect(sheet.height, lessThanOrEqualTo(640 * 0.6 + 1));
    }
  });
}
