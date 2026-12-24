/// What the tests of a screen with a map share: a map that the test plays, and an app that has it. No
/// app imports this library (APP-1).
library;

export 'package:taxi_maps/src/map_keeper.dart' show MapKeeper;
export 'package:taxi_maps/src/marker_picture.dart';
export 'package:taxi_maps/src/testing/played_map.dart';
export 'package:taxi_maps/src/testing/played_map_app.dart';
export 'package:taxi_maps/src/testing/played_map_screens.dart';
export 'package:taxi_maps/src/testing/test_map_screen.dart';
