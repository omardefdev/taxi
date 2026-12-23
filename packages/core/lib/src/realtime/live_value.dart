import 'dart:async';

import 'package:clock/clock.dart';
import 'package:flutter/foundation.dart';
import 'package:taxi_core/src/network/api_failure.dart';
import 'package:taxi_core/src/realtime/channel_state.dart';
import 'package:taxi_core/src/realtime/realtime_event.dart';

/// What an event means for a live value.
sealed class LiveChange<T extends Object> {
  const LiveChange();
}

/// The event is about something else.
final class Unrelated<T extends Object> extends LiveChange<T> {
  const Unrelated();
}

/// The event says the whole change.
final class ChangedTo<T extends Object> extends LiveChange<T> {
  const ChangedTo(this.value);

  final T value;
}

/// The event says that something changed, and the server knows what.
final class ReadAgain<T extends Object> extends LiveChange<T> {
  const ReadAgain();
}

/// What a screen shows of a live value.
final class LiveReading<T extends Object> {
  const LiveReading({this.value, this.failure});

  /// The newest state that the app knows. Null until the first reading has succeeded.
  final T? value;

  /// Why the last reading failed. Null after one that succeeded.
  final ApiFailure? failure;
}

/// A state of the server that the app reads through REST and keeps current through events (PLAN-08
/// section 3.9). `TaxiCore.live` makes one, and the screen that shows it closes it.
///
/// 1. It reads at its start.
/// 2. An event for it changes it, or makes it read again.
/// 3. While the channel is not connected it reads again and again.
/// 4. After the channel has connected it reads once before it trusts an event.
/// 5. It never goes back: an event or a reading that is older than its state is dropped.
final class LiveValue<T extends Object> {
  LiveValue({
    required this._channel,
    required Stream<RealtimeEvent> events,
    required this._interval,
    required this._read,
    required this._sequenceOf,
    required this._change,
  }) {
    _events = events.listen(_onEvent);
    _channel.addListener(_onChannel);
    unawaited(_readNow());
  }

  final ValueListenable<ChannelState> _channel;
  late final StreamSubscription<RealtimeEvent> _events;

  /// The pause between two readings without the channel. It can change at any time.
  final Duration Function() _interval;
  final Future<T> Function() _read;
  final int Function(T value) _sequenceOf;
  final LiveChange<T> Function(T value, RealtimeEvent event) _change;

  final _current = ValueNotifier(LiveReading<T>());
  final _sinceReading = clock.stopwatch();
  final _early = <RealtimeEvent>[];
  Timer? _next;
  bool _isReading = false;
  bool _isReadingAgain = false;

  /// Whether a reading began and ended since the channel connected. Then events are enough.
  bool _isTrusted = false;
  bool _isClosed = false;

  ValueListenable<LiveReading<T>> get current => _current;

  void close() {
    _isClosed = true;
    _next?.cancel();
    _channel.removeListener(_onChannel);
    unawaited(_events.cancel());
    _current.dispose();
  }

  void _onChannel() {
    _isTrusted = false;
    switch (_channel.value) {
      case ChannelState.connecting || ChannelState.connected:
        unawaited(_readNow());
      case ChannelState.lost || ChannelState.closed:
        _planNext();
    }
  }

  void _onEvent(RealtimeEvent event) {
    if (_isTrusted) {
      _apply(event);
    } else {
      // The reading that is under way may be older than the event.
      _early.add(event);
    }
  }

  void _apply(RealtimeEvent event) {
    final value = _current.value.value!;
    switch (_change(value, event)) {
      case Unrelated():
        break;
      case _ when event.sequence < _sequenceOf(value):
        break;
      case ChangedTo(value: final next):
        _current.value = LiveReading(value: next);
      case ReadAgain():
        unawaited(_readNow());
    }
  }

  /// Reads now, or once more after the reading that is under way.
  Future<void> _readNow() async {
    if (_isReading) {
      _isReadingAgain = true;
      return;
    }
    _isReading = true;
    try {
      do {
        _isReadingAgain = false;
        await _readOnce();
      } while (_isReadingAgain && !_isClosed);
    } finally {
      _isReading = false;
      if (!_isClosed) {
        _planNext();
      }
    }
    if (_isTrusted) {
      final early = [..._early];
      _early.clear();
      // An event can ask for a new reading. That one knows the rest.
      early.takeWhile((_) => _isTrusted).forEach(_apply);
    }
  }

  Future<void> _readOnce() async {
    _next?.cancel();
    _isTrusted = false;
    // The server answers with everything that has happened until now.
    _early.clear();
    _sinceReading
      ..reset()
      ..start();
    try {
      final value = await _read();
      if (_isClosed) {
        return;
      }
      final before = _current.value.value;
      _current.value = LiveReading(
        value: before == null || _sequenceOf(value) >= _sequenceOf(before)
            ? value
            : before,
      );
      // When the channel connected in the meantime, one more reading is asked for already.
      _isTrusted = _channel.value == ChannelState.connected && !_isReadingAgain;
    } on ApiFailure catch (failure) {
      if (!_isClosed) {
        _current.value = LiveReading(
          value: _current.value.value,
          failure: failure,
        );
      }
    }
  }

  /// The next reading, counted from the start of the last one. There is none while events are enough,
  /// and none while the app is in the background.
  void _planNext() {
    _next?.cancel();
    if (_isTrusted || _isReading || _channel.value == ChannelState.closed) {
      return;
    }
    final rest = _interval() - _sinceReading.elapsed;
    _next = Timer(
      rest.isNegative ? Duration.zero : rest,
      () => unawaited(_readNow()),
    );
  }
}
