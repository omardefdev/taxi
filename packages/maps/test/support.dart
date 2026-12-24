import 'package:flutter_test/flutter_test.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

/// The home of an app with nothing but a map, and what the test wants on it.
class Wanted {
  final TaxiMapController controller = TaxiMapController();
  MapView? opening;
  List<MapMarker> markers = const [];
  List<GeoPoint> line = const [];
  EdgeInsetsDirectional covered = EdgeInsetsDirectional.zero;
  bool hasPin = false;

  /// The places at which the map came to rest.
  final List<GeoPoint> rests = [];
}

/// Opens an app in [language] whose home is a map with what [wanted] says.
Future<PlayedMapApp> openMap(
  WidgetTester tester,
  Wanted wanted, {
  AppLanguage language = AppLanguage.arabic,
  void Function(PlayedMapApp app)? before,
}) async {
  tester.view
    ..physicalSize = const Size(400, 800)
    ..devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final app = PlayedMapApp(
    tester,
    AppParts(app: AppKind.rider, home: (_) => _Home(wanted)),
  );
  preparePhone(app, language);
  app.server.name = 'ليلى حداد';
  before?.call(app);
  await app.start();
  await app.sendNumber();
  // The first map may stay without an end, and then nothing settles.
  await tester.enterText(find.byType(CodeField), PlayedServer.rightCode);
  await tester.pump();
  await tester.tap(find.text(app.texts.signIn).last);
  await pumpALittle(tester);
  return app;
}

/// Some frames, for a map that is still loading: its bar never stands still.
Future<void> pumpALittle(WidgetTester tester) async {
  for (var i = 0; i < 20; i++) {
    await tester.pump(const Duration(milliseconds: 50));
  }
}

/// Changes what the test wants, as a screen does.
Future<void> change(WidgetTester tester, void Function() what) async {
  tester.state<_HomeState>(find.byType(_Home)).change(what);
  await pumpALittle(tester);
}

class _Home extends StatefulWidget {
  const _Home(this.wanted);

  final Wanted wanted;

  @override
  State<_Home> createState() => _HomeState();
}

class _HomeState extends State<_Home> {
  void change(void Function() what) => setState(what);

  @override
  Widget build(BuildContext context) {
    final wanted = widget.wanted;
    return Scaffold(
      appBar: AppBar(actions: const [LanguageSwitch()]),
      body: TaxiMap(
        controller: wanted.controller,
        opening: wanted.opening,
        markers: wanted.markers,
        line: wanted.line,
        covered: wanted.covered,
        hasPin: wanted.hasPin,
        onRest: wanted.rests.add,
      ),
    );
  }
}
