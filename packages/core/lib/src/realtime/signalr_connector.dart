import 'dart:async';
import 'dart:io';

import 'package:signalr_netcore/signalr_client.dart';
import 'package:taxi_core/src/client/realtime_events.dart';
import 'package:taxi_core/src/realtime/channel_connector.dart';

/// The connection of the phone. This is the only file that names the package (D-004).
///
/// The package gets no logger, because it would write the address and the messages into it.
final class SignalRConnector implements ChannelConnector {
  const SignalRConnector();

  @override
  Future<ChannelConnection> connect(
    String address, {
    required String accessToken,
    required void Function(Object? message) onMessage,
  }) async {
    final hub =
        HubConnectionBuilder()
            .withUrl(
              address,
              options: HttpConnectionOptions(
                transport: HttpTransportType.WebSockets,
                skipNegotiation: true,
                accessTokenFactory: () async => accessToken,
              ),
            )
            // Without a list of its own the package connects again by itself, four times.
            .withAutomaticReconnect(retryDelays: const [])
            .build()
          ..keepAliveIntervalInMilliseconds = Realtime.signOfLife.inMilliseconds
          ..serverTimeoutInMilliseconds = Realtime.deadAfter.inMilliseconds
          ..on(Realtime.clientMethod, (arguments) {
            onMessage(arguments?.firstOrNull);
          });
    final connection = _SignalRConnection(hub);
    try {
      await hub.start();
    } on WebSocketException catch (failure) {
      throw switch (failure.httpStatusCode) {
        final status? => ChannelRefused(status),
        null => const ChannelNotReached(),
      };
      // The package throws errors, exceptions and texts.
      // ignore: avoid_catches_without_on_clauses
    } catch (_) {
      throw const ChannelNotReached();
    }
    return connection;
  }
}

final class _SignalRConnection implements ChannelConnection {
  _SignalRConnection(this._hub) {
    _hub.onclose(({error}) {
      if (!_closed.isCompleted) {
        _closed.complete();
      }
    });
  }

  final HubConnection _hub;
  final _closed = Completer<void>();

  @override
  Future<void> get closed => _closed.future;

  @override
  Future<void> close() => _hub.stop();
}
