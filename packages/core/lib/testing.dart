/// What the tests of every member share: a server that the test plays, and stores in the memory.
/// No app imports this library (APP-1).
library;

export 'package:taxi_core/src/network/api_base.dart';
export 'package:taxi_core/src/realtime/channel_connector.dart';
export 'package:taxi_core/src/realtime/realtime_channel.dart';
export 'package:taxi_core/src/session/device_identifier.dart';
export 'package:taxi_core/src/session/session.dart';
export 'package:taxi_core/src/settings/settings_reader.dart';
export 'package:taxi_core/src/store/stores.dart';
export 'package:taxi_core/src/testing/driven_line.dart';
export 'package:taxi_core/src/testing/lines_of_log.dart';
export 'package:taxi_core/src/testing/live_server.dart';
export 'package:taxi_core/src/testing/lossy_connection.dart';
export 'package:taxi_core/src/testing/memory_stores.dart';
export 'package:taxi_core/src/testing/played_channel.dart';
export 'package:taxi_core/src/testing/played_core.dart';
export 'package:taxi_core/src/testing/played_driver.dart';
export 'package:taxi_core/src/testing/played_server.dart';
export 'package:taxi_core/src/testing/played_texts.dart';
export 'package:taxi_core/src/testing/played_trips.dart';
