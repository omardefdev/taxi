import 'package:taxi_driver_location/src/location_source.dart';
import 'package:taxi_driver_location/src/recording.dart';

/// Whether points are recorded now (PLAN-09 section 3.10).
sealed class SendingState {
  const SendingState();
}

/// Nobody wants the sending.
final class SendingOff extends SendingState {
  const SendingOff();
}

/// Points are recorded.
final class SendingOn extends SendingState {
  const SendingOn();
}

/// Somebody wants the sending, and it cannot run.
final class SendingBlocked extends SendingState {
  const SendingBlocked(this.reason);

  final LocationBlock reason;
}

/// What a screen shows of the sending. It has no coordinate.
final class SendingStatus {
  const SendingStatus({
    this.isWanted = false,
    this.state = const SendingOff(),
    this.mode = SendingMode.outsideTrip,
    this.recorded = 0,
    this.sent = 0,
    this.waiting = 0,
    this.dropped = 0,
    this.refused = 0,
  });

  /// The wish of the driver. It outlives the end of the app, and the state follows it when it can.
  final bool isWanted;
  final SendingState state;
  final SendingMode mode;

  /// The points that were recorded since the app or the session began, and those that the server took.
  final int recorded;
  final int sent;

  /// The points that wait on the phone.
  final int waiting;

  /// The points that were too old before the server was reached.
  final int dropped;

  /// How often the server refused a batch for a reason that nobody expects.
  final int refused;

  SendingStatus copyWith({
    bool? isWanted,
    SendingState? state,
    SendingMode? mode,
    int? recorded,
    int? sent,
    int? waiting,
    int? dropped,
    int? refused,
  }) => SendingStatus(
    isWanted: isWanted ?? this.isWanted,
    state: state ?? this.state,
    mode: mode ?? this.mode,
    recorded: recorded ?? this.recorded,
    sent: sent ?? this.sent,
    waiting: waiting ?? this.waiting,
    dropped: dropped ?? this.dropped,
    refused: refused ?? this.refused,
  );
}
