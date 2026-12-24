import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/src/map_view.dart';
import 'package:taxi_maps/src/route_line.dart';
import 'package:taxi_maps/src/taxi_map.dart';
import 'package:taxi_maps/src/temporary/map_part.dart';
import 'package:taxi_maps/src/testing/played_map_app.dart';
import 'package:taxi_maps/src/testing/played_map_screens.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

/// Goes through the temporary map screen of an app as a person does, in both languages (AC-12-j).
void testMapScreen(PlayedMapApp Function(WidgetTester tester) played) {
  const start = PlayedMapApp.startPlace;
  const end = PlayedMapApp.endPlace;

  for (final language in AppLanguage.values) {
    group('the map in ${language.name}', () {
      late PlayedMapApp app;

      void prepare(WidgetTester tester) {
        app = played(tester);
        preparePhone(app, language);
      }

      testWidgets('opens from the home, and leads back to it', (tester) async {
        prepare(tester);
        await app.openMap();

        expect(app.map.style, endsWith('/style/taxi-${language.code}'));
        expect(find.textContaining('33.500000, 36.300000'), findsOneWidget);
        expect(find.byType(MapPart), findsNothing);
        await tester.tap(find.byType(BackButton));
        await tester.pumpAndSettle();
        expect(find.byType(MapPart), findsOneWidget);
        await app.stop();
      });

      testWidgets('shows the route between two places, and clears it', (
        tester,
      ) async {
        prepare(tester);
        await app.openMap();
        await app.setStart();
        expect(find.textContaining('33.527184, 36.291357'), findsOneWidget);
        expect(app.map.markers!.keys, ['start']);
        expect(app.server.of(Operations.findRoute), isEmpty);

        await app.setEnd();
        expect(app.server.of(Operations.findRoute), hasLength(1));
        final line = readRouteLine(PlayedServer.sampleLine)!;
        expect(app.map.line, hasLength(line.length));
        expect(app.map.markers!['start']!.place, same(start));
        expect(app.map.markers!['end']!.place, same(end));
        // The whole of the line and of both markers.
        final whole = MapView.whole([start, ...line, end])
            .cameraFor(tester.getSize(find.byType(TaxiMap)));
        expect(app.map.camera!.place.lat, whole.place.lat);
        expect(app.map.camera!.place.lng, whole.place.lng);
        expect(app.map.camera!.zoom, whole.zoom);
        final (length, time) = switch (language) {
          AppLanguage.arabic => ('طول المسار: 4.4 كم', 'زمن المسار: 9 د'),
          AppLanguage.english => (
            'Length of the route: 4.4 km',
            'Time of the route: 9 min',
          ),
        };
        expect(find.text(length), findsOneWidget);
        expect(find.text(time), findsOneWidget);

        await app.tap(app.texts.clear);
        expect(app.map.markers, isEmpty);
        expect(app.map.line, isEmpty);
        expect(find.text(length), findsNothing);
        await app.stop();
      });

      testWidgets('another end asks for another route', (tester) async {
        prepare(tester);
        await app.openRoute();
        app.map.restOver(start);
        await tester.pumpAndSettle();
        await app.tap(app.texts.endHere);

        expect(app.server.of(Operations.findRoute), hasLength(2));
        expect(app.map.markers!['end']!.place, same(start));
        await app.stop();
      });

      testWidgets('without a road it says so, and the map stays', (
        tester,
      ) async {
        prepare(tester);
        app.server.route = null;
        await app.openRoute();

        expect(
          find.text(switch (language) {
            AppLanguage.arabic => 'لا يوجد طريق',
            AppLanguage.english => 'There is no road',
          }),
          findsOneWidget,
        );
        expect(find.text(app.texts.tryAgain), findsNothing);
        expect(app.map.markers!.keys, ['start', 'end']);
        expect(app.map.line, isEmpty);
        expect(app.map.camera!.place, same(end));

        // The words of the server go with their language.
        await app.switchLanguage();
        expect(find.byType(FailureNotice), findsNothing);
        expect(app.map.markers!.keys, ['start', 'end']);
        await app.stop();
      });

      testWidgets('while the service is down it says so, and tries again', (
        tester,
      ) async {
        prepare(tester);
        app.server.instead[Operations.findRoute] = (request) =>
            request.refuse(ErrorCodes.temporarilyUnavailable);
        await app.openRoute();

        final words = playedTexts[ErrorCodes.temporarilyUnavailable]!.title;
        expect(
          find.text(switch (language) {
            AppLanguage.arabic => words.$1,
            AppLanguage.english => words.$2,
          }),
          findsOneWidget,
        );
        expect(app.map.markers!.keys, ['start', 'end']);
        expect(app.map.camera!.place, same(end));

        app.server.instead.clear();
        await app.tap(app.texts.tryAgain);
        expect(find.byType(FailureNotice), findsNothing);
        expect(app.map.line, isNotEmpty);
        await app.stop();
      });

      testWidgets('a map that is not there leaves the rest working', (
        tester,
      ) async {
        prepare(tester);
        app.server.map = null;
        await app.openMap();

        expect(find.text(app.texts.mapNotShown), findsOneWidget);
        // There is no pin, so nothing can be set.
        final button = tester.widget<OutlinedButton>(
          find.widgetWithText(OutlinedButton, app.texts.startHere),
        );
        expect(button.onPressed, isNull);
        await app.stop();
      });
    });
  }
}
