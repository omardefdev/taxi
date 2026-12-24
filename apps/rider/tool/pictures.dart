import 'dart:io';

import 'package:taxi_ui/testing.dart';

import '../test/played_rider_app.dart';

/// Writes a picture of every screen into the folder of the build value PICTURES. tools/pictures.py
/// runs it.
Future<void> main() async {
  const folder = String.fromEnvironment('PICTURES');
  const percent = int.fromEnvironment('PERCENT', defaultValue: 100);
  await loadRealFonts();
  paintScreens(
    PlayedRiderApp.new,
    riderScreens,
    textScale: percent / 100,
    onPicture: (name, png) =>
        File('$folder/rider-$name.png').writeAsBytesSync(png),
  );
}
