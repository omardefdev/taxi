import 'dart:async';

import 'package:taxi_ui/testing.dart';

/// Flutter runs it around every test file of this folder.
Future<void> testExecutable(FutureOr<void> Function() tests) async {
  await loadRealFonts();
  await tests();
}
