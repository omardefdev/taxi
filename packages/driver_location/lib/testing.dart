/// What the tests share: a source of locations that the test plays, and a queue in the memory. No app
/// imports this library (APP-1).
library;

export 'package:taxi_driver_location/src/location_source.dart';
export 'package:taxi_driver_location/src/point_store.dart';
export 'package:taxi_driver_location/src/testing/memory_point_store.dart';
export 'package:taxi_driver_location/src/testing/played_location_source.dart';
