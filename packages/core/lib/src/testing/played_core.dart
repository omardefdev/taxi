import 'package:taxi_core/src/app_kind.dart';
import 'package:taxi_core/src/app_version.dart';
import 'package:taxi_core/src/server_address.dart';
import 'package:taxi_core/src/taxi_core.dart';
import 'package:taxi_core/src/testing/memory_stores.dart';
import 'package:taxi_core/src/testing/played_channel.dart';
import 'package:taxi_core/src/testing/played_server.dart';

/// One phone of a test: its stores stay while the app starts again and again, and its server and the
/// realtime channel are played.
final class PlayedPhone {
  PlayedPhone(this.app);

  final AppKind app;
  final PlayedServer server = PlayedServer();
  late final PlayedChannel channel = PlayedChannel(server);
  final MemorySecureStore secure = MemorySecureStore();
  final MemoryPlainStore plain = MemoryPlainStore();

  /// Whether the phone has a network: for the requests and for the channel.
  // ignore: avoid_setters_without_getters, a test only switches it
  set hasNetwork(bool value) {
    server.isOnline = value;
    channel.isReachable = value;
    if (!value) {
      channel.drop();
    }
  }

  /// The installed version.
  AppVersion version = const AppVersion(1, 0, 0);

  /// Starts the app on this phone, as `TaxiCore.open` does on a real one.
  Future<TaxiCore> start() async {
    final core = TaxiCore(
      app: app,
      version: version,
      address: ServerAddress.read('https://api.test', isDebug: false),
      secure: secure,
      plain: plain,
      adapter: server,
      connector: channel,
    );
    await core.load();
    return core;
  }
}
