import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The open trip that the app follows, «الرحلة المفتوحة» (PLAN-24 section 3.9): one at most, and the newest one of
/// the server.
///
/// It lives in the memory alone. The main map holds it, so it goes with the sign-out, with the account and
/// with the end of the app. Its state comes from the server alone.
final openTripProvider =
    NotifierProvider.autoDispose<OpenTripFollower, FollowedTrip>(
      OpenTripFollower.new,
    );

final class FollowedTrip {
  const FollowedTrip({this.trip, this.failure});

  /// As the server told it last. Null while the app follows none. A trip that has ended stays until its rider
  /// leaves its place.
  final TripAnswer? trip;

  /// Why the last reading of the trip failed. Null after one that succeeded.
  final ApiFailure? failure;

  bool get isThere => trip != null;

  bool get hasEnded => trip?.hasEnded ?? false;
}

extension StateOfTrip on TripAnswer {
  bool get hasEnded => switch (state) {
    TripState.completed ||
    TripState.cancelled ||
    TripState.noDriverFound => true,
    _ => false,
  };

  bool get isSearching =>
      state == TripState.requested || state == TripState.searching;

  /// Whether the rider may cancel it: in the search, and until the ride begins.
  bool get canBeCancelled => switch (state) {
    TripState.searching || TripState.accepted || TripState.arrived => true,
    _ => false,
  };

  /// Whether the rider may see where the driver is (RL-5).
  bool get isFollowed => switch (state) {
    TripState.accepted || TripState.arrived || TripState.inProgress => true,
    _ => false,
  };

  /// Whether a driver took the trip and gave it back. The first search begins at the moment of the request.
  bool get isSearchingAgain => switch (moments.searchingAt) {
    final since? => isSearching && since.isAfter(moments.requestedAt),
    null => false,
  };
}

final class OpenTripFollower extends Notifier<FollowedTrip> {
  LiveValue<TripAnswer>? _live;
  int _question = 0;

  /// Whether the channel went away since the app has asked for the open trips.
  bool _wasAway = false;

  TaxiCore get _core => ref.read(coreProvider);

  @override
  FollowedTrip build() {
    final core = ref.watch(coreProvider);
    final events = core.events.listen(_onEvent);
    core.channel.addListener(_onChannel);
    core.language.addListener(_readAgain);
    ref.onDispose(() {
      _question++;
      events.cancel().ignore();
      core.channel.removeListener(_onChannel);
      core.language.removeListener(_readAgain);
      _close();
    });
    find().ignore();
    return const FollowedTrip();
  }

  /// Asks the server for the open trips, and follows the newest one. Only the answer to the newest question
  /// counts, and an answer without a trip changes nothing: a trip ends by its own state. Nobody waits for it
  /// (N-38), so a failure is no news: the next moment asks again.
  Future<void> find() async {
    final question = ++_question;
    _wasAway = false;
    try {
      final CurrentTripsAnswer(:items) = await _core.client.listCurrentTrips();
      if (ref.mounted && question == _question && items.isNotEmpty) {
        follow(items.first);
      }
    } on ApiFailure {
      // The core has written it into the log.
    }
  }

  /// Follows [trip] from now on, as the server has just told it.
  void follow(TripAnswer trip) {
    if (state.trip?.id != trip.id) {
      state = FollowedTrip(trip: trip);
      _readAgain();
    }
  }

  /// The rider cancels the trip for a reason. It stays as it is until the server has said yes. Answers whether it
  /// did: it says no when the trip went on in the same moment, and then the app reads what it is now.
  Future<bool> cancel(CancellationReason reason, {String? text}) async {
    final id = state.trip!.id;
    try {
      await _core.client.cancelTrip(
        CancelTripBody(reason: reason, text: text),
        id: id,
      );
    } on Refusal catch (refusal) {
      if (refusal.code != ErrorCodes.invalidTransition) {
        rethrow;
      }
      if (ref.mounted && state.trip?.id == id) {
        _readAgain();
      }
      return false;
    }
    if (ref.mounted && state.trip?.id == id) {
      letGo();
    }
    return true;
  }

  /// The rider rates the completed trip, once. When the server has a rating already, because the answer to the
  /// first try was lost, the trip shows that one.
  Future<void> rate(RateTripBody rating) async {
    final id = state.trip!.id;
    TripAnswer trip;
    try {
      trip = await _core.client.rateTrip(rating, id: id);
    } on Refusal catch (refusal) {
      if (refusal.code != ErrorCodes.alreadyRated) {
        rethrow;
      }
      trip = await _core.client.getTrip(id: id);
    }
    if (ref.mounted && state.trip?.id == id) {
      state = FollowedTrip(trip: trip);
    }
  }

  /// The rider has seen the end of the trip, or has cancelled it.
  void letGo() {
    _close();
    state = const FollowedTrip();
    find().ignore();
  }

  void _close() {
    _live?.close();
    _live = null;
  }

  /// A new live value reads the trip at its start.
  void _readAgain() {
    final FollowedTrip(:trip, :hasEnded) = state;
    _close();
    if (trip == null || hasEnded) {
      return;
    }
    final live = _live = _core.live<TripAnswer>(
      read: () => _core.client.getTrip(id: trip.id),
      sequenceOf: (trip) => trip.sequence,
      // The place of the driver comes whole with its event, and a notification changes no trip (PLAN-25
      // section 3.3).
      change: (trip, event) => switch (event.data) {
        TripStatusChanged() ||
        TripCodeRenewed() when event.tripId == trip.id => const ReadAgain(),
        _ => const Unrelated(),
      },
    );
    live.current.addListener(() => _onReading(live.current.value));
  }

  void _onReading(LiveReading<TripAnswer> reading) {
    final known = state.trip!;
    final read = reading.value;
    // Never back to an older state.
    final trip = read != null && read.sequence >= known.sequence ? read : known;
    state = FollowedTrip(trip: trip, failure: reading.failure);
    if (trip.hasEnded) {
      // Nothing more happens to it. The live value is just telling this, so it closes a moment later.
      scheduleMicrotask(_live!.close);
      _live = null;
    }
  }

  void _onEvent(RealtimeEvent event) {
    if (event.data is TripStatusChanged && event.tripId != state.trip?.id) {
      find().ignore();
    }
  }

  void _onChannel() {
    switch (_core.channel.value) {
      case ChannelState.lost || ChannelState.closed:
        _wasAway = true;
      case ChannelState.connected when _wasAway && !state.isThere:
        find().ignore();
      case ChannelState.connecting || ChannelState.connected:
        break;
    }
  }
}
