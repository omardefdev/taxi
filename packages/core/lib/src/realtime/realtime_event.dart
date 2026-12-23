/// One event of the server that this version of the app knows.
final class RealtimeEvent {
  const RealtimeEvent({
    required this.eventId,
    required this.occurredAt,
    required this.tripId,
    required this.sequence,
    required this.data,
  });

  final String eventId;
  final DateTime occurredAt;

  /// Null when the event is about no trip.
  final String? tripId;

  /// The version of the record that the event is about. A greater one is newer.
  final int sequence;

  /// One of the types in `realtime_events.dart`. A screen asks for the type that it knows:
  /// `if (event.data case ChannelTested(:final note))`.
  final Object data;
}
