import 'dart:ui' as ui;

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_maps/testing.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The pictures of the markers, as the library gets them.
void main() {
  testWidgets('each kind has a picture of its own', (tester) async {
    await tester.runAsync(() async {
      final seen = <String>{};
      for (final kind in MarkerKind.values) {
        final picture = MarkerPicture(
          kind,
          TaxiTheme.light.colorScheme,
          pixels: 2.5,
        );
        final png = await picture.png();
        final codec = await ui.instantiateImageCodec(png);
        final image = (await codec.getNextFrame()).image;
        expect((image.width, image.height), (80, 80), reason: kind.name);

        final colors = (await image.toByteData())!;
        int alphaAt(int x, int y) => colors.getUint8((y * 80 + x) * 4 + 3);
        // The middle is painted, and the corners are not.
        expect(alphaAt(40, 40), 255, reason: kind.name);
        for (final (x, y) in const [(0, 0), (79, 0), (0, 79), (79, 79)]) {
          expect(alphaAt(x, y), 0, reason: kind.name);
        }
        seen.add(String.fromCharCodes(colors.buffer.asUint8List()));
        image.dispose();
        codec.dispose();
      }
      expect(seen, hasLength(MarkerKind.values.length));
    });
  });
}
