import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_own_location/taxi_own_location.dart';
import 'package:taxi_rider/components/map_with_sheet.dart';
import 'package:taxi_rider/components/point_row.dart';
import 'package:taxi_rider/screens/main_map_screen.dart';
import 'package:taxi_rider/state/place_names.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

import 'played_rider_app.dart';

/// The home of the rider: the pin with its name, and the own location (AC-23-n and AC-23-o).
void main() {
  const pin = PlayedMapApp.startPlace;
  const other = PlayedMapApp.endPlace;
  const here = PlayedRiderApp.here;
  final street = PlayedRiderApp.isolated(PlayedRiderApp.street.name!);

  void expectMapAt(PlayedRiderApp app, GeoPoint place) {
    expect(app.map.camera!.place.lat, place.lat);
    expect(app.map.camera!.place.lng, place.lng);
  }

  for (final language in AppLanguage.values) {
    group('in ${language.name}', () {
      PlayedRiderApp play(WidgetTester tester) {
        final app = PlayedRiderApp(tester);
        preparePhone(app, language);
        return app;
      }

      String pointOnMap(PlayedRiderApp app) =>
          PlayedRiderApp.isolated(app.texts.pointOnMap);

      testWidgets('it can be used before any answer has come', (tester) async {
        final app = play(tester);
        await app.enter();
        app.server.hold();
        // The settings of before are on the phone, and nothing else is there.
        await app.start();
        expect(find.byType(MainMapScreen), findsOneWidget);
        expect(find.byType(MapPin), findsOneWidget);
        expect(find.text(pointOnMap(app)), findsOneWidget);
        await app.movePinTo(pin);
        expect(find.text(pointOnMap(app)), findsOneWidget);
        await app.tap(app.texts.whereTo);
        expect(app.field(app.texts.destination), findsOneWidget);
        await app.stop();
      });

      testWidgets('the name follows each rest of the map', (tester) async {
        final app = play(tester);
        app.knowPlaces();
        await app.enter();
        await app.rest();
        final before = app.server.of(Operations.findAddress).length;
        app.map.restOver(other);
        await tester.pump(PinNaming.pause ~/ 2);
        app.map.restOver(pin);
        await tester.pump(PinNaming.pause ~/ 2);
        expect(app.server.of(Operations.findAddress), hasLength(before));
        await tester.pump(PinNaming.pause ~/ 2);
        await tester.pumpAndSettle();

        final asked = app.server.of(Operations.findAddress).skip(before);
        expect(asked.single.uri.queryParameters, {
          'lat': '${pin.lat}',
          'lng': '${pin.lng}',
        });
        expect(find.text(street), findsOneWidget);
        expect(
          find.text(
            PlayedRiderApp.isolated(PlayedRiderApp.street.description!),
          ),
          findsOneWidget,
        );
        // The next point has none until its own answer.
        app.server.hold();
        await app.movePinTo(other);
        expect(find.text(street), findsNothing);
        expect(find.text(pointOnMap(app)), findsOneWidget);
        app.server.letGo();
        await tester.pumpAndSettle();
        expect(find.text(street), findsOneWidget);
        await app.stop();
      });

      testWidgets('an older name never takes the place of a newer one', (
        tester,
      ) async {
        final app = play(tester);
        const older = AddressFound(name: 'اسم قديم', complete: true);
        await app.enter();
        await app.rest();
        app.server.nameOf = (point, _) =>
            point.lat == other.lat ? older : PlayedRiderApp.street;
        final before = app.server.of(Operations.findAddress).length;
        app.server.delay = const Duration(seconds: 2);
        app.map.restOver(other);
        await tester.pump(PinNaming.pause);
        app.server.delay = Duration.zero;
        app.map.restOver(pin);
        await tester.pump(PinNaming.pause);
        await tester.pump();
        await tester.pump();
        expect(find.text(street), findsOneWidget);
        await tester.pump(const Duration(seconds: 2));
        await tester.pumpAndSettle();
        expect(app.server.of(Operations.findAddress), hasLength(before + 2));
        expect(find.text(street), findsOneWidget);
        expect(find.text(PlayedRiderApp.isolated(older.name!)), findsNothing);
        await app.stop();
      });

      testWidgets('without a name the point is a point on the map', (
        tester,
      ) async {
        final app = play(tester);
        await app.enter();
        for (final change in <void Function()>[
          () => app.server.nameOf = PlayedServer.nameNothing,
          () =>
              app.server.nameOf = (_, _) =>
                  const AddressFound(name: 'نصف جواب', complete: false),
          () =>
              app.server.instead[Operations.findAddress] = (request) =>
                  request.refuse('common.unexpected_error'),
          () => app.server.isOnline = false,
        ]) {
          app.server
            ..nameOf = ((_, _) => PlayedRiderApp.street)
            ..instead.remove(Operations.findAddress);
          await app.movePinTo(other);
          expect(find.text(street), findsOneWidget);
          change();
          await app.movePinTo(pin);
          await app.giveUp();
          expect(find.text(pointOnMap(app)), findsOneWidget);
          expect(find.byType(FailureNotice), findsNothing);
        }
        await app.stop();
      });

      testWidgets('it says what the location is for before the phone asks', (
        tester,
      ) async {
        final app = play(tester);
        await app.enter();
        expect(find.text(app.texts.ownLocationWhyText), findsOneWidget);
        expect(app.location.questions, 0);

        // A refusal leaves the button.
        await app.tap(app.texts.allowLocation);
        expect(app.location.questions, 1);
        app.location.answer(OwnLocationBlock.notAllowed);
        await tester.pumpAndSettle();
        expect(find.text(app.texts.ownLocationWhyText), findsOneWidget);

        // After the last one only the settings of the phone help.
        await app.tap(app.texts.allowLocation);
        app.location.answer(OwnLocationBlock.refusedForGood);
        await tester.pumpAndSettle();
        expect(find.text(app.texts.allowLocation), findsNothing);
        expect(find.text(app.texts.ownLocationRefusedText), findsOneWidget);
        await app.tap(app.texts.openPhoneSettings);
        expect(app.location.openedSettings, [OwnLocationBlock.refusedForGood]);

        // The rider allowed it there.
        app.location.block = null;
        await app.leaveAndComeBack();
        expect(find.byType(Notice), findsNothing);
        expect(find.byTooltip(app.texts.ownLocationAwaited), findsOneWidget);
        expect(app.location.questions, 2);
        await app.stop();
      });

      testWidgets('a location that is switched off has its way', (
        tester,
      ) async {
        final app = play(tester);
        app.location.block = OwnLocationBlock.switchedOff;
        await app.enter();
        expect(find.text(app.texts.locationSwitchedOff), findsOneWidget);
        await app.tap(app.texts.openPhoneSettings);
        expect(app.location.openedSettings, [OwnLocationBlock.switchedOff]);
        app.location.switchLocation(isOn: true);
        await tester.pumpAndSettle();
        expect(find.text(app.texts.locationSwitchedOff), findsNothing);
        await app.stop();
      });

      testWidgets('the first location moves the map and the pickup point', (
        tester,
      ) async {
        final app = play(tester);
        app.knowPlaces();
        app.location.block = null;
        await app.enter();
        await app.findHere();

        expectMapAt(app, here);
        expect(app.map.markers!['own']!.place.lat, here.lat);
        expect(
          app.server.of(Operations.findAddress).last.uri.queryParameters['lat'],
          '${here.lat}',
        );
        expect(find.text(street), findsOneWidget);
        expect(find.text(app.texts.moveMapText), findsNothing);

        // A later one moves the mark alone.
        app.location.find(33.55, 36.27);
        await app.rest();
        expect(app.map.markers!['own']!.place.lat, 33.55);
        expectMapAt(app, here);
        await app.stop();
      });

      testWidgets('one that is known only about moves the map alone', (
        tester,
      ) async {
        final app = play(tester);
        app.location.block = null;
        await app.enter();
        await app.findHere(accuracyMetres: 1500);
        expectMapAt(app, here);
        // No pickup point is set.
        expect(find.text(app.texts.moveMapText), findsOneWidget);

        // The accurate one after it counts.
        app.location.find(33.55, 36.27, accuracyMetres: 100);
        await app.rest();
        expect(app.map.camera!.place.lat, 33.55);
        expect(find.text(app.texts.moveMapText), findsNothing);
        await app.stop();
      });

      testWidgets('no location moves a map that the rider moved', (
        tester,
      ) async {
        for (final accuracy in [8.0, 1500.0]) {
          final app = play(tester);
          app.location.block = null;
          await app.enter();
          await app.movePinTo(pin);
          await app.findHere(accuracyMetres: accuracy);
          expectMapAt(app, pin);

          // Only the button does.
          await app.tapSign(app.texts.backToOwnLocation);
          await app.rest();
          expectMapAt(app, here);
          expect(
            find.text(app.texts.moveMapText),
            accuracy == 8 ? findsNothing : findsOneWidget,
          );
          await app.stop();
        }
      });

      testWidgets('a hidden app reads no location', (tester) async {
        final app = play(tester);
        app.location.block = null;
        await app.enter();
        expect(app.location.isRunning, isTrue);
        await app.leave();
        expect(app.location.isRunning, isFalse);
        await app.comeBack();
        expect(app.location.isRunning, isTrue);
        // Nor does another screen.
        await app.openProfile();
        expect(app.location.isRunning, isFalse);
        await tester.tap(find.byType(BackButton));
        await tester.pumpAndSettle();
        expect(app.location.isRunning, isTrue);
        await app.stop();
        expect(app.location.isRunning, isFalse);
      });

      testWidgets('a map that is not there leaves the rest', (tester) async {
        final app = play(tester);
        app.knowPlaces();
        app.server.map = null;
        await app.enter();
        expect(find.text(app.texts.mapNotShown), findsOneWidget);
        await app.tap(app.texts.whereTo);
        await app.search(app.texts.destination);
        await app.tap(PlayedRiderApp.isolated(PlayedRiderApp.cafe.name));
        expect(find.byType(MainMapScreen, skipOffstage: false), findsOneWidget);
        await app.stop();
      });

      testWidgets('without a connection it says so, and the pin still works', (
        tester,
      ) async {
        final app = play(tester);
        await app.enter();
        app.server.isOnline = false;
        await app.start();
        await app.giveUp();
        expect(find.text(app.texts.noConnection), findsOneWidget);
        // One notice at a time leaves room for the map.
        expect(find.text(app.texts.ownLocationWhy), findsNothing);
        await app.movePinTo(pin);
        await app.giveUp();
        expect(find.text(pointOnMap(app)), findsOneWidget);
        expect(find.text(app.texts.moveMapText), findsNothing);
        app.server.isOnline = true;
        await app.tap(app.texts.tryAgain);
        expect(find.text(app.texts.noConnection), findsNothing);
        expect(find.text(app.texts.ownLocationWhy), findsOneWidget);
        await app.stop();
      });

      testWidgets('another language asks for the name once more', (
        tester,
      ) async {
        final app = play(tester);
        app.server.nameOf = (_, language) =>
            AddressFound(name: 'name in $language', complete: true);
        await app.enter();
        await app.movePinTo(pin);
        final before = language.code;
        expect(
          find.text(PlayedRiderApp.isolated('name in $before')),
          findsOneWidget,
        );
        final asked = app.server.of(Operations.findAddress).length;
        await app.openProfile();
        await app.switchLanguage();
        await tester.tap(find.byType(BackButton));
        await app.rest();
        final now = app.core.language.value.code;
        expect(now, isNot(before));
        expect(
          find.text(PlayedRiderApp.isolated('name in $now')),
          findsOneWidget,
        );
        expect(app.server.of(Operations.findAddress), hasLength(asked + 1));
        expectMapAt(app, pin);
        await app.stop();
      });

      testWidgets('the pin stands in the middle of what the sheet leaves', (
        tester,
      ) async {
        final app = play(tester);
        await app.enter();
        double pinAt() => tester.getBottomLeft(find.byType(MapPin)).dy;
        double middle() {
          final covered = tester.widget<TaxiMap>(find.byType(TaxiMap)).covered;
          final size = tester.getSize(find.byType(TaxiMap));
          return covered.top + (size.height - covered.vertical) / 2;
        }

        expect(pinAt(), moreOrLessEquals(middle(), epsilon: 1));
        final before = middle();
        // The sheet becomes lower with the notice.
        await app.tap(app.texts.allowLocation);
        app.location.answer(null);
        await tester.pumpAndSettle();
        expect(middle(), greaterThan(before));
        expect(pinAt(), moreOrLessEquals(middle(), epsilon: 1));
        expect(find.byType(MapWithSheet), findsOneWidget);
        expect(find.byType(PointRow), findsOneWidget);
        await app.stop();
      });
    });
  }
}
