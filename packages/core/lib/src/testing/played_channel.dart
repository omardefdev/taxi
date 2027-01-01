import 'dart:async';

import 'package:clock/clock.dart';
import 'package:taxi_core/src/client/realtime_events.dart';
import 'package:taxi_core/src/realtime/channel_connector.dart';
import 'package:taxi_core/src/testing/played_server.dart';

/// The hubs of a [PlayedServer]. They take the place of the package, so everything above it is the
/// real code. They accept whom the real hubs accept.
final class PlayedChannel implements ChannelConnector {
  PlayedChannel(this._server) {
    _server.trips
      ..onChange = ((trip) => send(
        TripStatusChanged(state: trip.state).toJson(),
        type: 'TripStatusChanged',
        sequence: trip.sequence,
        tripId: trip.id,
      ))
      ..onCode = ((trip) => send(
        const TripCodeRenewed().toJson(),
        type: 'TripCodeRenewed',
        sequence: trip.sequence,
        tripId: trip.id,
      ))
      // The sequence of a place is its moment, and no version of the trip.
      ..onPlace = ((trip, place) => send(
        place.toJson(),
        type: 'DriverLocationUpdated',
        sequence: place.at.microsecondsSinceEpoch,
        tripId: trip.id,
      ));
  }

  final PlayedServer _server;

  /// Whether a WebSocket passes. REST has a field of its own, because it often passes alone.
  bool isReachable = true;

  /// How long every attempt takes.
  Duration delay = Duration.zero;

  /// A status in place of the one that the real server would answer.
  int? refuseWith;

  /// Messages that come before the phone knows that the connection is open.
  final List<Object?> early = [];

  /// Whether the server says at once that a new connection receives everything. Otherwise [join] does.
  bool joinsAtOnce = true;

  /// Every text in the data of an event that was sent. None may be in the log or in a store.
  final List<String> textsOfData = [];

  /// Every attempt, in its order.
  final List<PlayedAttempt> attempts = [];

  final _open = <_PlayedConnection>[];
  int _sent = 0;

  int get openConnections => _open.length;

  @override
  Future<ChannelConnection> connect(
    String address, {
    required String accessToken,
    required void Function(Object? message) onMessage,
  }) async {
    attempts.add(PlayedAttempt(address, accessToken, clock.now()));
    if (delay > Duration.zero) {
      await Future<void>.delayed(delay);
    }
    if (!isReachable) {
      throw const ChannelNotReached();
    }
    final isRider = address.endsWith(Realtime.riderHub);
    final status =
        refuseWith ??
        switch (_server) {
          _ when _server.isBlocked => 403,
          _ when !_server.takes(accessToken) => 401,
          _ when isRider && _server.name == null => 403,
          _ => null,
        };
    if (status != null) {
      throw ChannelRefused(status);
    }
    final connection = _PlayedConnection(onMessage, _open.remove);
    _open.add(connection);
    early.forEach(onMessage);
    if (joinsAtOnce) {
      onMessage(_opened());
    }
    return connection;
  }

  /// The open connections receive everything from now on, and the server says so.
  void join() => sendMessage(_opened());

  /// The first event of a connection. It has an identifier of its own, as every one.
  Map<String, Object?> _opened() => RealtimeEnvelope(
    eventId: 'played-opening-${attempts.length}',
    type: 'ChannelOpened',
    version: 1,
    occurredAt: _server.now,
    tripId: null,
    sequence: 0,
    data: const ChannelOpened().toJson(),
  ).toJson();

  /// Every open connection closes, as after a loss of the network.
  void drop() {
    for (final connection in [..._open]) {
      connection.end();
    }
  }

  /// Sends an event to every open connection, as the real server writes it, and returns its message.
  Map<String, Object?> send(
    Map<String, Object?> data, {
    String type = 'ChannelTested',
    int version = 1,
    int sequence = 1,
    String? tripId,
  }) {
    final message = messageOf(
      data,
      type: type,
      version: version,
      sequence: sequence,
      tripId: tripId,
    );
    sendMessage(message);
    return message;
  }

  /// A new message with an identifier of its own.
  Map<String, Object?> messageOf(
    Map<String, Object?> data, {
    String type = 'ChannelTested',
    int version = 1,
    int sequence = 1,
    String? tripId,
  }) {
    textsOfData.addAll(data.values.whereType<String>());
    return RealtimeEnvelope(
      eventId: 'played-event-${++_sent}',
      type: type,
      version: version,
      occurredAt: _server.now,
      tripId: tripId,
      sequence: sequence,
      data: data,
    ).toJson();
  }

  /// Sends a message of any form, also one that came before.
  void sendMessage(Object? message) {
    for (final connection in [..._open]) {
      connection.onMessage(message);
    }
  }
}

/// One attempt of a phone to connect.
final class PlayedAttempt {
  const PlayedAttempt(this.address, this.accessToken, this.at);

  final String address;
  final String accessToken;
  final DateTime at;
}

final class _PlayedConnection implements ChannelConnection {
  _PlayedConnection(this.onMessage, this._onEnd);

  final void Function(Object? message) onMessage;
  final void Function(_PlayedConnection connection) _onEnd;
  final _closed = Completer<void>();

  void end() {
    if (!_closed.isCompleted) {
      _onEnd(this);
      _closed.complete();
    }
  }

  @override
  Future<void> get closed => _closed.future;

  @override
  Future<void> close() async => end();
}
