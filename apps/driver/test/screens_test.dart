import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver/driver_app.dart';
import 'package:taxi_ui/taxi_ui.dart';
import 'package:taxi_ui/testing.dart';

void main() {
  for (final language in AppLanguage.values) {
    for (final screen in playedScreens(driverApp.app)) {
      final name = '${screen.name} in ${language.name}';

      testWidgets('$name is whole at 130 percent on a small phone', (
        tester,
      ) async {
        tester.view
          ..physicalSize = const Size(360, 640)
          ..devicePixelRatio = 1;
        tester.platformDispatcher.textScaleFactorTestValue = 1.3;
        addTearDown(tester.view.reset);
        addTearDown(tester.platformDispatcher.clearAllTestValues);
        final app = PlayedApp(tester, driverApp);
        preparePhone(app, language);
        await screen.open(app);

        expect(
          Directionality.of(tester.element(find.byType(ScreenBody))),
          language.textDirection,
        );
        expectWholeTexts(tester);
        await expectUsable(tester);
        await app.stop();
      });
    }
  }
}
