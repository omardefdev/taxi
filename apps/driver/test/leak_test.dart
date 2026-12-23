import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/testing.dart';

import 'played_driver_app.dart';

void main() {
  testLeaks(PlayedDriverApp.new, driverScreens);

  // `PlayedDriverApp` knows the coordinates and searches at the end (AC-09-q).
  testWidgets('a session with the sending leaves no coordinate', (
    tester,
  ) async {
    final app = PlayedDriverApp(tester);
    await app.recorded(() async {
      await app.send();
      await app.tap(app.texts.inTrip);
      await app.drive(3);
      await app.leave();
      app.phone.hasNetwork = false;
      await app.drive(4);
      expect(app.store.points, isNotEmpty);
      app.phone.hasNetwork = true;
      await app.drive(12);
      await app.comeBack();
      app.phone.hasNetwork = false;
      await app.drive(2);
      expect(app.store.points, isNotEmpty);
      await app.tap(app.texts.signOut);
    });

    expect(app.store.points, isEmpty);
    expect(app.store.words, isEmpty);
    expect(app.server.points, hasLength(19));
    for (final line in [
      '${Operations.sendLocations.id} ',
      AppEvent.locationSendingOn.name,
      AppEvent.locationSendingOff.name,
    ]) {
      expect(
        app.lines.join('\n'),
        contains(line),
        reason: 'The log was not collected',
      );
    }
    await app.stop();
  });
}
