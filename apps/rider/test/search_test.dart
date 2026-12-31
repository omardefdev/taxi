import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_rider/screens/pin_screen.dart';
import 'package:taxi_rider/state/place_names.dart';
import 'package:taxi_rider/state/place_search.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// The search while a person types, and the pin (AC-23-p and AC-23-q).
void main() {
  const cafe = PlayedRiderApp.cafe;
  const park = PlayedRiderApp.park;
  final cafeName = PlayedRiderApp.isolated(cafe.name);
  final parkName = PlayedRiderApp.isolated(park.name);

  for (final language in AppLanguage.values) {
    group('in ${language.name}', () {
      late PlayedRiderApp app;

      Future<void> open(WidgetTester tester, {int? leastLetters}) async {
        app = PlayedRiderApp(tester);
        preparePhone(app, language);
        app
          ..knowPlaces()
          ..keepAddress(
            AddressType.home,
            description: PlayedRiderApp.description,
          );
        if (leastLetters != null) {
          app.server.settings[Settings.searchMinLetters.key] = '$leastLetters';
        }
        await app.enter();
        await app.rest();
      }

      List<PlayedRequest> asked() => app.server.of(Operations.searchPlaces);

      Future<void> type(WidgetTester tester, String text) =>
          tester.enterText(app.field(app.texts.destination), text);

      Finder address() =>
          find.text(PlayedRiderApp.isolated(app.texts.homeAddress));

      testWidgets('one question goes out after the pause', (tester) async {
        await open(tester, leastLetters: 3);
        await app.tap(app.texts.whereTo);
        for (final short in ['ت', 'تج', ' تج ', '  ']) {
          await app.search(app.texts.destination, short);
          expect(asked(), isEmpty);
        }
        for (final text in ['تجر', 'تجري', 'تجريب', 'تجريبي']) {
          await type(tester, text);
          await tester.pump(PlaceSearch.pause ~/ 2);
          expect(asked(), isEmpty);
        }
        await tester.pump(PlaceSearch.pause);
        await tester.pumpAndSettle();
        expect(asked().single.uri.queryParameters['q'], 'تجريبي');
        // The same words are no new question.
        await app.search(app.texts.destination, 'تجريبي ');
        expect(asked(), hasLength(1));
        await app.stop();
      });

      testWidgets('an older answer never takes the place of a newer one', (
        tester,
      ) async {
        await open(tester);
        await app.tap(app.texts.whereTo);
        // The answers come together, and the first question is the older one.
        app.server.find = (text) =>
            PlacesFound(items: [text == 'قديم' ? cafe : park], complete: true);
        app.server.delay = const Duration(seconds: 2);
        await type(tester, 'قديم');
        await tester.pump(PlaceSearch.pause);
        app.server.delay = Duration.zero;
        await type(tester, 'جديد');
        await tester.pump(PlaceSearch.pause);
        await tester.pump();
        await tester.pump();
        expect(find.text(parkName), findsOneWidget);
        await tester.pump(const Duration(seconds: 2));
        await tester.pumpAndSettle();
        expect(asked(), hasLength(2));
        expect(find.text(parkName), findsOneWidget);
        expect(find.text(cafeName), findsNothing);
        await app.stop();
      });

      testWidgets('the position of the person goes with the question', (
        tester,
      ) async {
        await open(tester);
        await app.movePinTo(PlayedMapApp.startPlace);
        await app.tap(app.texts.whereTo);
        await app.search(app.texts.destination);
        expect(asked().last.uri.queryParameters, {
          'q': PlayedRiderApp.query,
          'lat': '${PlayedMapApp.startPlace.lat}',
          'lng': '${PlayedMapApp.startPlace.lng}',
        });

        // The own location comes before the middle of the map.
        app.location.block = null;
        await app.leaveAndComeBack();
        await app.findHere();
        await app.search(app.texts.destination, 'مقهى');
        expect(
          asked().last.uri.queryParameters['lat'],
          '${PlayedRiderApp.here.lat}',
        );
        await app.stop();
      });

      testWidgets('a result shows its name and its description', (
        tester,
      ) async {
        await open(tester);
        await app.tap(app.texts.whereTo);
        expect(address(), findsOneWidget);
        expect(find.text(app.texts.chooseOnMap), findsOneWidget);
        await app.search(app.texts.destination);
        expect(find.text(cafeName), findsOneWidget);
        expect(
          find.text(PlayedRiderApp.isolated(cafe.description!)),
          findsOneWidget,
        );
        expect(find.text(parkName), findsOneWidget);
        // Both stay within reach.
        expect(find.text(app.texts.chooseOnMap), findsOneWidget);
        expect(address(), findsOneWidget);

        // Without the text nothing is left of them.
        await app.search(app.texts.destination, '');
        expect(find.text(cafeName), findsNothing);
        await app.stop();
      });

      testWidgets('what was found stays until the next answer', (tester) async {
        await open(tester);
        await app.tap(app.texts.whereTo);
        await app.search(app.texts.destination);
        app.server.hold();
        await type(tester, 'مقهى');
        await tester.pump(PlaceSearch.pause);
        await tester.pump();
        expect(find.byType(LinearProgressIndicator), findsOneWidget);
        expect(find.text(cafeName), findsOneWidget);
        await app.stop();
      });

      testWidgets('each state keeps the pin and the addresses in reach', (
        tester,
      ) async {
        await open(tester);
        await app.tap(app.texts.whereTo);
        for (final (change, words) in <(void Function(), String)>[
          (
            () => app.server.find = PlayedServer.findNothing,
            app.texts.nothingFound,
          ),
          (
            () =>
                app.server.find = (_) =>
                    const PlacesFound(items: [cafe], complete: false),
            app.texts.searchNotAvailable,
          ),
          (
            () =>
                app.server.instead[Operations.searchPlaces] = (request) =>
                    request.refuse('common.unexpected_error'),
            app.texts.tryAgain,
          ),
          (() => app.server.isOnline = false, app.texts.noConnection),
        ]) {
          change();
          await app.search(app.texts.destination, words);
          expect(find.text(words).hitTestable(), findsWidgets);
          expect(address(), findsOneWidget);
          expect(find.text(app.texts.chooseOnMap), findsOneWidget);
          expect(
            find.text(cafeName),
            words == app.texts.searchNotAvailable
                ? findsOneWidget
                : findsNothing,
          );
        }
        app.server
          ..isOnline = true
          ..instead.clear()
          ..find = (_) => const PlacesFound(items: [park], complete: true);
        await app.tap(app.texts.tryAgain);
        expect(find.text(parkName), findsOneWidget);
        await app.stop();
      });

      testWidgets('the pin opens at the point of its field, and sets another', (
        tester,
      ) async {
        await open(tester);
        await app.movePinTo(PlayedMapApp.startPlace);
        await tester.tap(find.text(app.texts.pickupPoint));
        await tester.pumpAndSettle();
        await app.tap(app.texts.chooseOnMap);
        expect(app.map.start!.place, same(PlayedMapApp.startPlace));
        expect(find.byType(PinScreen), findsOneWidget);

        await app.movePinTo(PlayedMapApp.endPlace);
        expect(
          find.text(PlayedRiderApp.isolated(PlayedRiderApp.street.name!)),
          findsOneWidget,
        );
        // Without an answer it is a point as well.
        app.server.isOnline = false;
        await app.movePinTo(park.place);
        await app.giveUp();
        final unnamed = PlayedRiderApp.isolated(app.texts.pointOnMap);
        expect(find.text(unnamed), findsOneWidget);
        await app.tap(app.texts.takePoint);
        expect(
          tester
              .widget<TextField>(app.field(app.texts.pickupPoint))
              .controller!
              .text,
          app.texts.pointOnMap,
        );
        // The other field has the cursor now.
        await app.search(app.texts.destination, 'x');
        await app.giveUp();
        await app.stop();
      });

      testWidgets('an older name never comes to the pin after a newer one', (
        tester,
      ) async {
        await open(tester);
        await app.tap(app.texts.whereTo);
        await app.tap(app.texts.chooseOnMap);
        await app.rest();
        const older = AddressFound(name: 'اسم قديم', complete: true);
        app.server
          ..nameOf = ((point, _) =>
              point.lat == park.place.lat ? older : PlayedRiderApp.street)
          ..delay = const Duration(seconds: 2);
        app.map.restOver(park.place);
        await tester.pump(PinNaming.pause);
        app.server.delay = Duration.zero;
        app.map.restOver(PlayedMapApp.endPlace);
        await tester.pump(PinNaming.pause);
        await tester.pump(const Duration(seconds: 2));
        await tester.pumpAndSettle();
        expect(
          find.text(PlayedRiderApp.isolated(PlayedRiderApp.street.name!)),
          findsOneWidget,
        );
        expect(find.text(PlayedRiderApp.isolated(older.name!)), findsNothing);
        await app.stop();
      });

      testWidgets('the pin opens at the location, or at the first view', (
        tester,
      ) async {
        for (final isAllowed in [true, false]) {
          await open(tester);
          if (isAllowed) {
            app.location.block = null;
            await app.leaveAndComeBack();
            await app.findHere();
          }
          await app.tap(app.texts.whereTo);
          await app.tap(app.texts.chooseOnMap);
          expect(
            app.map.start!.place.lat,
            isAllowed
                ? PlayedRiderApp.here.lat
                : app.server.map!.firstPlace.lat,
          );
          // The way back takes nothing.
          await app.tapSign(
            MaterialLocalizations.of(tester.element(find.byType(PinScreen)))
                .backButtonTooltip,
          );
          expect(find.byType(PinScreen), findsNothing);
          expect(app.field(app.texts.destination), findsOneWidget);
          await app.stop();
        }
      });

      testWidgets('a result can be saved as an address', (tester) async {
        await open(tester);
        await app.tap(app.texts.whereTo);
        await app.search(app.texts.destination);
        await tester.tap(find.byTooltip(app.texts.saveAddress).first);
        await tester.pumpAndSettle();
        await app.tap(app.texts.saveAddress);
        expect(app.server.addresses, hasLength(2));
        expect(app.server.addresses.last.place.lat, cafe.place.lat);
        // The search is there as it was.
        expect(find.text(cafeName), findsOneWidget);
        await app.stop();
      });

      testWidgets('nothing of a search is left after its screen', (
        tester,
      ) async {
        await open(tester);
        await app.tap(app.texts.whereTo);
        await app.search(app.texts.destination);
        await tester.tap(find.byType(BackButton));
        await tester.pumpAndSettle();
        expect(find.byType(MainMapScreen), findsOneWidget);
        await app.tap(app.texts.whereTo);
        expect(find.text(cafeName), findsNothing);
        expect(find.byType(TaxiMap), findsNothing);
        await app.stop();
      });
    });
  }
}
