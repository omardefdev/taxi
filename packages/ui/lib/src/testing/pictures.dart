import 'dart:ui' as ui;

import 'package:flutter/rendering.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/start/app_parts.dart';
import 'package:taxi_ui/src/testing/played_app.dart';
import 'package:taxi_ui/src/testing/played_screens.dart';

/// Paints every screen of an app in both languages, and hands over the PNG of each. The phone has 360
/// by 780 points, and the texts have the size [textScale].
void paintScreens(
  AppParts parts, {
  required double textScale,
  required void Function(String name, List<int> png) onPicture,
}) {
  const size = Size(360, 780);
  const pixels = 2.0;
  for (final screen in playedScreens(parts.app)) {
    for (final language in AppLanguage.values) {
      final name = '${screen.name}-${language.code}';
      testWidgets(name, (tester) async {
        tester.view
          ..physicalSize = size * pixels
          ..devicePixelRatio = pixels;
        tester.platformDispatcher.textScaleFactorTestValue = textScale;
        addTearDown(tester.view.reset);
        addTearDown(tester.platformDispatcher.clearAllTestValues);
        final app = PlayedApp(tester, parts);
        preparePhone(app, language);
        await screen.open(app);

        final view = tester.binding.renderViews.single;
        await tester.runAsync(() async {
          final image = await (view.debugLayer! as OffsetLayer).toImage(
            Offset.zero & size * pixels,
          );
          final png = await image.toByteData(format: ui.ImageByteFormat.png);
          image.dispose();
          onPicture(name, png!.buffer.asUint8List());
        });
        await app.stop();
      });
    }
  }
}
