// Written by tools/client.py from api/realtime.v1.json. Never change it by hand:
//   python tools/client.py write

import 'package:taxi_core/src/client/taxi_client.dart'
    show DriverWish, GeoPoint, TripState;
import 'package:taxi_core/src/network/json_reader.dart';

/// What the server and the apps agree on about the realtime channel.
abstract final class Realtime {
  static const riderHub = '/hubs/rider';
  static const driverHub = '/hubs/driver';

  /// The one method that the server calls.
  static const clientMethod = 'ReceiveEvent';

  /// How often each side sends a sign of life when it has nothing else to say.
  static const signOfLife = Duration(seconds: 5);

  /// After this silence a side takes the connection for dead.
  static const deadAfter = Duration(seconds: 15);

  /// Every event that an app knows, by its name and its version, and how its data is read.
  static const events = <(String, int), JsonReader<Object>>{
    ('ChannelOpened', 1): ChannelOpened.fromJson,
    ('ChannelTested', 1): ChannelTested.fromJson,
    ('DriverLocationUpdated', 1): DriverLocationUpdated.fromJson,
    ('DriverStateChanged', 1): DriverStateChanged.fromJson,
    ('NotificationCreated', 1): NotificationCreated.fromJson,
    ('OfferCreated', 1): OfferCreated.fromJson,
    ('OfferWithdrawn', 1): OfferWithdrawn.fromJson,
    ('TripCodeRenewed', 1): TripCodeRenewed.fromJson,
    ('TripStatusChanged', 1): TripStatusChanged.fromJson,
  };
}

final class ChannelOpened {
  const ChannelOpened();

  factory ChannelOpened.fromJson(
    Object? json, [
    String place = 'ChannelOpened',
  ]) {
    JsonObject(json, place);
    return const ChannelOpened();
  }

  Map<String, Object?> toJson() => const {};
}

final class ChannelTested {
  const ChannelTested({required this.note});

  factory ChannelTested.fromJson(
    Object? json, [
    String place = 'ChannelTested',
  ]) {
    final object = JsonObject(json, place);
    return ChannelTested(note: object.required('note', readText));
  }

  final String note;

  Map<String, Object?> toJson() => {'note': note};
}

final class DriverLocationUpdated {
  const DriverLocationUpdated({
    required this.place,
    required this.directionDegrees,
    required this.at,
  });

  factory DriverLocationUpdated.fromJson(
    Object? json, [
    String place = 'DriverLocationUpdated',
  ]) {
    final object = JsonObject(json, place);
    return DriverLocationUpdated(
      place: object.required('place', GeoPoint.fromJson),
      directionDegrees: object.nullable('directionDegrees', readNumber),
      at: object.required('at', readTime),
    );
  }

  final GeoPoint place;
  final double? directionDegrees;
  final DateTime at;

  Map<String, Object?> toJson() => {
    'place': place.toJson(),
    'directionDegrees': directionDegrees,
    'at': at.toUtc().toIso8601String(),
  };
}

final class DriverStateChanged {
  const DriverStateChanged({
    required this.wish,
    required this.offlineAfterTrip,
    required this.isPresent,
    required this.holdsTrip,
  });

  factory DriverStateChanged.fromJson(
    Object? json, [
    String place = 'DriverStateChanged',
  ]) {
    final object = JsonObject(json, place);
    return DriverStateChanged(
      wish: object.required('wish', DriverWish.fromJson),
      offlineAfterTrip: object.required('offlineAfterTrip', readFlag),
      isPresent: object.required('isPresent', readFlag),
      holdsTrip: object.required('holdsTrip', readFlag),
    );
  }

  final DriverWish wish;
  final bool offlineAfterTrip;
  final bool isPresent;
  final bool holdsTrip;

  Map<String, Object?> toJson() => {
    'wish': wish.toJson(),
    'offlineAfterTrip': offlineAfterTrip,
    'isPresent': isPresent,
    'holdsTrip': holdsTrip,
  };
}

final class NotificationCreated {
  const NotificationCreated({
    required this.notificationId,
    required this.kind,
    required this.tripId,
  });

  factory NotificationCreated.fromJson(
    Object? json, [
    String place = 'NotificationCreated',
  ]) {
    final object = JsonObject(json, place);
    return NotificationCreated(
      notificationId: object.required('notificationId', readText),
      kind: object.required('kind', readText),
      tripId: object.nullable('tripId', readText),
    );
  }

  final String notificationId;
  final String kind;
  final String? tripId;

  Map<String, Object?> toJson() => {
    'notificationId': notificationId,
    'kind': kind,
    'tripId': tripId,
  };
}

final class OfferCreated {
  const OfferCreated({required this.offerId, required this.deadline});

  factory OfferCreated.fromJson(Object? json, [String place = 'OfferCreated']) {
    final object = JsonObject(json, place);
    return OfferCreated(
      offerId: object.required('offerId', readText),
      deadline: object.required('deadline', readTime),
    );
  }

  final String offerId;
  final DateTime deadline;

  Map<String, Object?> toJson() => {
    'offerId': offerId,
    'deadline': deadline.toUtc().toIso8601String(),
  };
}

enum OfferResult {
  open('Open'),
  accepted('Accepted'),
  rejected('Rejected'),
  expired('Expired'),
  withdrawn('Withdrawn'),

  /// A value that this version of the app does not know. It is never sent.
  unknown('');

  const OfferResult(this.value);
  factory OfferResult.fromJson(Object? json, [String place = 'OfferResult']) {
    final value = readText(json, place);
    return values.firstWhere(
      (known) => known.value == value,
      orElse: () => unknown,
    );
  }

  /// As it stands in JSON.
  final String value;

  String toJson() => this == unknown
      ? throw StateError('An unknown OfferResult is never sent.')
      : value;
}

final class OfferWithdrawn {
  const OfferWithdrawn({required this.offerId, required this.result});

  factory OfferWithdrawn.fromJson(
    Object? json, [
    String place = 'OfferWithdrawn',
  ]) {
    final object = JsonObject(json, place);
    return OfferWithdrawn(
      offerId: object.required('offerId', readText),
      result: object.required('result', OfferResult.fromJson),
    );
  }

  final String offerId;
  final OfferResult result;

  Map<String, Object?> toJson() => {
    'offerId': offerId,
    'result': result.toJson(),
  };
}

final class RealtimeEnvelope {
  const RealtimeEnvelope({
    required this.eventId,
    required this.type,
    required this.version,
    required this.occurredAt,
    required this.tripId,
    required this.sequence,
    required this.data,
  });

  factory RealtimeEnvelope.fromJson(
    Object? json, [
    String place = 'RealtimeEnvelope',
  ]) {
    final object = JsonObject(json, place);
    return RealtimeEnvelope(
      eventId: object.required('eventId', readText),
      type: object.required('type', readText),
      version: object.required('version', readInteger),
      occurredAt: object.required('occurredAt', readTime),
      tripId: object.nullable('tripId', readText),
      sequence: object.required('sequence', readInteger),
      data: object.required('data', readAnything),
    );
  }

  final String eventId;
  final String type;
  final int version;
  final DateTime occurredAt;
  final String? tripId;
  final int sequence;
  final Object data;

  Map<String, Object?> toJson() => {
    'eventId': eventId,
    'type': type,
    'version': version,
    'occurredAt': occurredAt.toUtc().toIso8601String(),
    'tripId': tripId,
    'sequence': sequence,
    'data': data,
  };
}

final class TripCodeRenewed {
  const TripCodeRenewed();

  factory TripCodeRenewed.fromJson(
    Object? json, [
    String place = 'TripCodeRenewed',
  ]) {
    JsonObject(json, place);
    return const TripCodeRenewed();
  }

  Map<String, Object?> toJson() => const {};
}

final class TripStatusChanged {
  const TripStatusChanged({required this.state});

  factory TripStatusChanged.fromJson(
    Object? json, [
    String place = 'TripStatusChanged',
  ]) {
    final object = JsonObject(json, place);
    return TripStatusChanged(
      state: object.required('state', TripState.fromJson),
    );
  }

  final TripState state;

  Map<String, Object?> toJson() => {'state': state.toJson()};
}
