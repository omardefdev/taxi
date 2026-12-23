import 'dart:convert';

import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';

/// Gives the tests the fonts of the apps. Without it every letter of a test is the same square, and
/// no test could see that a text is cut.
Future<void> loadRealFonts() async {
  TestWidgetsFlutterBinding.ensureInitialized();
  final families = jsonDecode(await rootBundle.loadString('FontManifest.json'));
  for (final family
      in (families as List<Object?>).cast<Map<String, Object?>>()) {
    final name = family['family']! as String;
    // The tests of this package see its font without the name of the package.
    for (final known in {
      name,
      if (!name.contains('/')) 'packages/taxi_ui/$name',
    }) {
      final loader = FontLoader(known);
      for (final font
          in (family['fonts']! as List<Object?>).cast<Map<String, Object?>>()) {
        loader.addFont(rootBundle.load(font['asset']! as String));
      }
      await loader.load();
    }
  }
}
