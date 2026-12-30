import 'package:flutter/foundation.dart';
import 'package:taxi_core/src/network/api_operation.dart';

/// What an app writes down beside its requests. An entry has no value, so nothing can leak into it.
enum AppEvent {
  secureStoreNotReadable,
  secureStoreNotWritten,
  plainStoreNotReadable,
  plainStoreNotWritten,
  settingNotReadable,

  /// The server named a map whose address or first view this app does not take.
  mapRefused,
  sessionOpened,
  sessionRefreshed,
  sessionEnded,
  signedOut,
  accountDeleted,
  accountBlocked,
  updateRequired,
  channelConnected,
  channelLost,
  channelRefused,
  locationSendingOn,
  locationSendingBlocked,
  locationSendingOff,

  /// The server refused a batch of points for a reason that nobody expects.
  locationsRefused,

  /// Points left the queue of the phone by their age.
  locationsTooOld,
  locationQueueFailed,
}

/// What became of an event of the realtime channel.
enum EventFate {
  taken,

  /// It has come before.
  repeated,

  /// This version of the app does not know it, or knows only an older form of it.
  unknown,
  notReadable,
}

/// The one place that writes to the log of the phone (APP-5), in every build.
///
/// It takes no free text: no body, no header, no phone number, no name, no code and no token. What
/// comes from the server is written only when it has the form of an error code or of a trace.
abstract final class AppLog {
  static final _code = RegExp(r'^[a-z_]{1,40}\.[a-z_]{1,60}$');
  static final _trace = RegExp(r'^[0-9a-f]{32}$');
  static final _type = RegExp(r'^[A-Za-z]{1,60}$');
  static final _place = RegExp(r'^[A-Za-z_.\[\]]{1,120}$');

  /// One line for one request that was sent.
  static void request(
    ApiOperation operation, {
    required Duration took,
    int? status,
    String? code,
    String? traceId,
    String? unreadableAt,
  }) => _write(
    [
      operation.id,
      status == null ? 'no answer' : '$status',
      '${took.inMilliseconds} ms',
      if (code != null && _code.hasMatch(code)) code,
      if (traceId != null && _trace.hasMatch(traceId)) 'trace $traceId',
      if (unreadableAt != null)
        _place.hasMatch(unreadableAt)
            ? 'not readable at $unreadableAt'
            : 'not readable',
    ].join(' '),
  );

  static void event(AppEvent event) => _write(event.name);

  /// One line for one event of the channel: its type, and never its data.
  static void realtime(String? type, EventFate fate) => _write(
    [
      'event',
      if (type != null && _type.hasMatch(type)) type,
      fate.name,
    ].join(' '),
  );

  /// A failure that nobody expected: its type and where it happened. Its message stays out, because
  /// it may repeat what a person typed or what the server sent.
  static void failure(Object error, StackTrace? stack) =>
      _write('unexpected ${error.runtimeType}\n${stack ?? ''}'.trimRight());

  /// From now on every failure that no code catches goes through [failure]. Without this Flutter
  /// writes the message of the failure to the log itself.
  static void takeUncaught() {
    FlutterError.onError = (details) =>
        failure(details.exception, details.stack);
    PlatformDispatcher.instance.onError = (error, stack) {
      failure(error, stack);
      return true;
    };
  }

  static void _write(String line) => debugPrint('taxi: $line');
}
