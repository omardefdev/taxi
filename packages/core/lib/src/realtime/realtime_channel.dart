import 'dart:async';

import 'package:clock/clock.dart';
import 'package:flutter/foundation.dart';
import 'package:taxi_core/src/client/realtime_events.dart';
import 'package:taxi_core/src/log/app_log.dart';
import 'package:taxi_core/src/network/api_base.dart';
import 'package:taxi_core/src/network/api_failure.dart';
import 'package:taxi_core/src/network/growing_pauses.dart';
import 'package:taxi_core/src/network/json_reader.dart';
import 'package:taxi_core/src/realtime/channel_connector.dart';
import 'package:taxi_core/src/realtime/channel_state.dart';
import 'package:taxi_core/src/realtime/realtime_event.dart';

/// The realtime channel of one app: one connection that comes back by itself, its state, and the
/// events without a repeated or an unknown one (PLAN-08 section 3.8).
final class RealtimeChannel {
  RealtimeChannel({
    required this._address,
    required this._connector,
    required this._tokens,
    required this._askServer,
  });

  /// An attempt that takes longer has failed.
  static const connectLimit = ApiBase.connectLimit;

  /// How many identifiers of events the phone remembers. A repeated event comes soon after the first.
  static const remembered = 200;

  /// The first event of every connection. The channel keeps it for itself.
  static const _openingEvent = 'ChannelOpened';

  final String _address;
  final ChannelConnector _connector;
  final AccessTokens _tokens;

  /// Any request that needs the session. The base and the session learn from its answer what the
  /// refusal of a connection does not say.
  final Future<void> Function() _askServer;

  final _state = ValueNotifier(ChannelState.closed);
  final _events = StreamController<RealtimeEvent>.broadcast();
  final _known = <String>{};
  _Opening? _opening;

  ValueListenable<ChannelState> get state => _state;

  /// The events, in the order in which they came. An event comes only while the state is connected.
  Stream<RealtimeEvent> get events => _events.stream;

  /// Opens the channel, or tries at once when it waits for its next attempt.
  void open() {
    if (_opening case final opening?) {
      opening.hurry();
      return;
    }
    final opening = _opening = _Opening();
    _state.value = ChannelState.connecting;
    unawaited(_stayConnected(opening));
  }

  void close() {
    _opening?.end();
    _opening = null;
    _state.value = ChannelState.closed;
  }

  void dispose() {
    _opening?.end();
    _opening = null;
    _state.dispose();
    unawaited(_events.close());
  }

  /// Connects again and again until the channel is closed.
  Future<void> _stayConnected(_Opening opening) async {
    final pauses = GrowingPauses();
    var isRenewed = false;
    while (!opening.isOver) {
      final token = _tokens.accessToken;
      if (token == null) {
        // The session is over, and whoever opened the channel closes it now.
        return;
      }
      try {
        await _connect(opening, token);
        isRenewed = false;
        final life = clock.stopwatch()..start();
        await opening.connection!.closed;
        // One that heard a sign of life was a good one. The pauses grow for a server that takes a phone
        // and lets it go at once, and not for one that was away before.
        if (life.elapsed >= Realtime.signOfLife) {
          pauses.reset();
        }
      } on ChannelRefused catch (refusal) {
        if (refusal.status == 401 && !isRenewed) {
          // Without an answer to the renewal this is a loss like any other one.
          isRenewed = await _renew(token);
          if (isRenewed) {
            continue;
          }
        } else if (const [401, 403, 404].contains(refusal.status)) {
          isRenewed = false;
          AppLog.event(AppEvent.channelRefused);
          _lose(opening);
          if (await _isAnswered()) {
            // A change of the session closes the channel, and the next opening tries again.
            await opening.wait();
            continue;
          }
        } else {
          // This status does not come from the server but from something before it.
          isRenewed = false;
        }
      } on ChannelNotReached {
        isRenewed = false;
      }
      _lose(opening);
      await opening.wait(pauses.next());
    }
  }

  /// One attempt. When it returns, the connection is open and the state says so.
  ///
  /// The server answers first and joins the connection to its receivers after that. Only its first event
  /// says that every change from now on arrives, so an app that reads the state after it misses none.
  Future<void> _connect(_Opening opening, String token) async {
    // A message can come before that event. The state changes first.
    final early = <Object?>[];
    final joined = Completer<void>();
    var isOpen = false;
    final attempt = _connector.connect(
      _address,
      accessToken: token,
      onMessage: (message) {
        if (opening.isOver) {
          return;
        }
        if (_saysOpen(message)) {
          if (!joined.isCompleted) {
            joined.complete();
          }
        } else {
          isOpen ? _take(message) : early.add(message);
        }
      },
    );
    await _join(opening, attempt, joined.future).timeout(
      connectLimit,
      onTimeout: () {
        attempt.then((late) => late.close()).ignore();
        throw const ChannelNotReached();
      },
    );
    isOpen = true;
    AppLog.event(AppEvent.channelConnected);
    _state.value = ChannelState.connected;
    early.forEach(_take);
  }

  /// Ends when the server has said that the connection is open.
  Future<void> _join(
    _Opening opening,
    Future<ChannelConnection> attempt,
    Future<void> joined,
  ) async {
    final connection = await attempt;
    if (opening.isOver) {
      connection.close().ignore();
      throw const ChannelNotReached();
    }
    opening.connection = connection;
    var isJoined = false;
    await Future.any([joined.then((_) => isJoined = true), connection.closed]);
    if (!isJoined || opening.isOver) {
      throw const ChannelNotReached();
    }
  }

  static bool _saysOpen(Object? message) {
    try {
      return RealtimeEnvelope.fromJson(message).type == _openingEvent;
    } on JsonMismatch {
      return false;
    }
  }

  void _lose(_Opening opening) {
    if (opening.isOver) {
      return;
    }
    if (_state.value != ChannelState.lost) {
      AppLog.event(AppEvent.channelLost);
    }
    _state.value = ChannelState.lost;
  }

  /// Whether there is a new token. Without an answer the next attempt asks again.
  Future<bool> _renew(String refused) async {
    try {
      return await _tokens.renew(refused) != null;
    } on ApiFailure {
      return false;
    }
  }

  /// Whether the server answered. Whatever it said, the session knows it by now.
  Future<bool> _isAnswered() async {
    try {
      await _askServer();
    } on NoAnswer {
      return false;
    } on ApiFailure {
      return true;
    }
    return true;
  }

  void _take(Object? message) {
    final RealtimeEnvelope envelope;
    try {
      envelope = RealtimeEnvelope.fromJson(message);
    } on JsonMismatch {
      AppLog.realtime(null, EventFate.notReadable);
      return;
    }
    AppLog.realtime(envelope.type, _pass(envelope));
  }

  EventFate _pass(RealtimeEnvelope envelope) {
    if (!_known.add(envelope.eventId)) {
      return EventFate.repeated;
    }
    if (_known.length > remembered) {
      _known.remove(_known.first);
    }
    final read = Realtime.events[(envelope.type, envelope.version)];
    if (read == null) {
      return EventFate.unknown;
    }
    try {
      _events.add(
        RealtimeEvent(
          eventId: envelope.eventId,
          occurredAt: envelope.occurredAt,
          tripId: envelope.tripId,
          sequence: envelope.sequence,
          data: read(envelope.data, envelope.type),
        ),
      );
    } on JsonMismatch {
      return EventFate.notReadable;
    }
    return EventFate.taken;
  }
}

/// The time from the opening of the channel to its closing.
final class _Opening {
  ChannelConnection? connection;
  bool isOver = false;
  Completer<void>? _waiting;

  /// Waits for a time, or for [hurry]. Without a time it waits only for [hurry].
  Future<void> wait([Duration? time]) async {
    if (isOver) {
      return;
    }
    final waiting = _waiting = Completer<void>();
    final timer = time == null ? null : Timer(time, hurry);
    await waiting.future;
    timer?.cancel();
  }

  /// Ends the wait for the next attempt.
  void hurry() {
    _waiting?.complete();
    _waiting = null;
  }

  void end() {
    isOver = true;
    hurry();
    connection?.close().ignore();
  }
}
