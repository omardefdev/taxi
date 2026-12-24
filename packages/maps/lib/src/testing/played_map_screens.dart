import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/src/map_keeper.dart';
import 'package:taxi_maps/src/testing/played_map_app.dart';
import 'package:taxi_ui/testing.dart';

/// The temporary map screen in the states that look different, for both apps. A plain area stands in
/// the place of the map.
final List<PlayedScreen> playedMapScreens = [
  _screen('map', (app) => app.openMap()),
  _screen('map-loading', (app) async {
    app.map.isReachable = false;
    await app.openMapWithoutEnd();
  }),
  _screen('map-not-shown', (app) async {
    app.map.isReachable = false;
    await app.openMapWithoutEnd();
    await app.tester.pump(MapKeeper.patience);
    await app.tester.pumpAndSettle();
  }),
  _screen('map-start', (app) async {
    await app.openMap();
    await app.setStart();
  }),
  _screen('map-route', (app) => app.openRoute()),
  _screen('map-no-route', (app) async {
    app.server.route = null;
    await app.openRoute();
  }),
  _screen('map-route-service-down', (app) async {
    app.server.instead[Operations.findRoute] = (request) =>
        request.refuse(ErrorCodes.temporarilyUnavailable);
    await app.openRoute();
  }),
];

PlayedScreen _screen(String name, Future<void> Function(PlayedMapApp) open) =>
    PlayedScreen(name, (app) => open(app as PlayedMapApp));

/// The way through the temporary map screen.
extension MapScreenSteps on PlayedMapApp {
  Future<void> openMap() async {
    await openMapWithoutEnd();
    await tester.pumpAndSettle();
  }

  /// For a map that does not arrive: its bar never stands still.
  Future<void> openMapWithoutEnd() async {
    server.name ??= 'ليلى حداد';
    await start();
    await signIn();
    final button = find.text(texts.map);
    await tester.ensureVisible(button);
    await tester.pumpAndSettle();
    await tester.tap(button);
    for (var i = 0; i < 20; i++) {
      await tester.pump(const Duration(milliseconds: 50));
    }
  }

  Future<void> setStart() async {
    map.restOver(PlayedMapApp.startPlace);
    await tester.pumpAndSettle();
    await tap(texts.startHere);
  }

  Future<void> setEnd() async {
    map.restOver(PlayedMapApp.endPlace);
    await tester.pumpAndSettle();
    await tap(texts.endHere);
  }

  Future<void> openRoute() async {
    await openMap();
    await setStart();
    await setEnd();
  }
}
