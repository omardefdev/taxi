import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver/driver_app.dart';
import 'package:taxi_driver/location/driver_phone.dart';
import 'package:taxi_driver/location/location_providers.dart';
import 'package:taxi_driver_location/testing.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_ui/testing.dart';

/// The app of the driver on a phone that the test plays, with its location and its queue.
final class PlayedDriverApp extends PlayedMapApp implements DriverPhone {
  PlayedDriverApp(WidgetTester tester) : super(tester, driverApp);

  final PlayedLocationSource source = PlayedLocationSource();
  final MemoryPointStore store = MemoryPointStore();

  /// What the app asked of the phone, in its order.
  final List<String> asked = [];

  /// Where the played vehicle is. No digits of it are in the log or in a store, only in the queue.
  static const places = ['33.513', '36.276'];

  @override
  List<String> get secrets => [...super.secrets, ...places];

  @override
  List<Override> get overrides => [
    ...super.overrides,
    locationSourceProvider.overrideWithValue(source),
    pointStoreProvider.overrideWithValue(store),
    driverPhoneProvider.overrideWithValue(this),
  ];

  @override
  Future<void> askForNotifications() async =>
      asked.add('notifications after ${source.questions} of the location');

  @override
  Future<void> goToBack() async => asked.add('back');

  /// The driver signs in and switches the sending on.
  Future<void> send() async {
    server.name ??= 'سامر الخطيب';
    await start();
    await signIn();
    await tapSwitch();
  }

  Future<void> tapSwitch() => tap(texts.locationSending);

  /// The phone measures the place [count] times, one pace after the other.
  Future<void> drive(int count) async {
    for (var i = 0; i < count; i++) {
      await tester.pump(const Duration(seconds: 5));
      source.measureNow();
      await tester.pump();
    }
    await tester.pumpAndSettle();
  }
}

/// Every screen of the app of the driver in the states that look different.
final List<PlayedScreen> driverScreens = [
  ...playedScreens(AppKind.driver),
  _screen('home-location-on', (app) async {
    await app.send();
    await app.tap(app.texts.inTrip);
    await app.drive(3);
    app.phone.hasNetwork = false;
    await app.drive(1);
  }),
  for (final block in LocationBlock.values)
    _screen('home-location-${_nameOf(block)}', (app) async {
      app.source
        ..block = block
        ..answer = block;
      await app.send();
    }),
  ...playedMapScreens,
];

String _nameOf(LocationBlock block) => switch (block) {
  LocationBlock.permissionMissing => 'not-allowed',
  LocationBlock.onlyApproximate => 'approximate',
  LocationBlock.switchedOff => 'switched-off',
};

PlayedScreen _screen(
  String name,
  Future<void> Function(PlayedDriverApp app) open,
) => PlayedScreen(name, (app) => open(app as PlayedDriverApp));
