/// Opens one connection to a hub. Everything that can be wrong lives above it, in `RealtimeChannel`,
/// where a test plays the connections.
abstract interface class ChannelConnector {
  /// Opens a connection with the token in the header, never in the address. [onMessage] gets every
  /// message of the hub, as JSON. Throws a [ChannelRefused] when the server answered and said no,
  /// and a [ChannelNotReached] for everything else.
  Future<ChannelConnection> connect(
    String address, {
    required String accessToken,
    required void Function(Object? message) onMessage,
  });
}

/// One open connection. It is never opened again.
abstract interface class ChannelConnection {
  /// Ends when the connection has closed, whoever closed it. It never fails.
  Future<void> get closed;

  Future<void> close();
}

/// The server did not open the connection. The status is all that a WebSocket learns of the answer.
final class ChannelRefused implements Exception {
  const ChannelRefused(this.status);

  final int status;

  @override
  String toString() => 'ChannelRefused with $status';
}

/// No connection. The reason stays out, because it could hold the address.
final class ChannelNotReached implements Exception {
  const ChannelNotReached();
}
