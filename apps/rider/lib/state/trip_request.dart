import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_riverpod/misc.dart' show ProviderListenable;
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/state/open_trip.dart';
import 'package:taxi_rider/state/trip_estimate.dart';
import 'package:taxi_rider/state/trip_points.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The request of a trip (PLAN-24 sections 3.7 and 3.8). It goes out by a press of the rider alone.
final tripRequestProvider =
    NotifierProvider.autoDispose<TripRequester, TripRequest>(TripRequester.new);

/// The way from a search without a driver to a new request (PLAN-24 section 3.12): the places of that trip are the
/// trip points, its service type is the one to select, and the app lets the trip go. It requests nothing.
void requestTripAgain(
  T Function<T>(ProviderListenable<T> provider) read,
  TripAnswer trip,
) {
  read(tripPointsProvider.notifier).takeAgain(trip.pickup, trip.dropoff);
  read(tripEstimateProvider.notifier).prefer(trip.serviceType.id);
  read(openTripProvider.notifier).letGo();
}

final class TripRequest {
  const TripRequest({this.isSending = false, this.failure, this.limit});

  final bool isSending;

  /// Why the last request made no trip. Null after another choice of the rider.
  final ApiFailure? failure;

  /// Until when the rider may request nothing.
  final HeldBack? limit;
}

final class TripRequester extends Notifier<TripRequest> {
  /// The key of the last request, and the estimate that went with it. A new try with the same estimate has
  /// the same key, so the server makes one trip of both (F-05/AC-6).
  ({String estimateId, String key})? _sent;
  Timer? _limitEnds;

  @override
  TripRequest build() {
    ref
      ..onDispose(() => _limitEnds?.cancel())
      // Another point, another type or another estimate is another wish.
      ..listen(
        tripEstimateProvider.select((estimate) => estimate.selected?.id),
        (_, _) => _forget(),
      );
    return const TripRequest();
  }

  void _forget() {
    if (!state.isSending) {
      _sent = null;
      state = TripRequest(failure: state.limit?.refusal, limit: state.limit);
    }
  }

  /// Requests a trip with the estimate that the rider sees. Answers whether there is one now. The app follows
  /// it then.
  Future<bool> send() async {
    if (state.isSending ||
        state.limit != null ||
        ref.read(openTripProvider).isThere) {
      return false;
    }
    final estimate = ref.read(tripEstimateProvider.notifier).take();
    if (estimate == null) {
      return false;
    }
    final core = ref.read(coreProvider);
    final language = core.language.value;
    final key = _sent?.estimateId == estimate.id ? _sent!.key : newIdentifier();
    _sent = (estimateId: estimate.id, key: key);
    state = const TripRequest(isSending: true);
    try {
      final trip = await core.client.requestTrip(
        RequestTripBody(
          estimateId: estimate.id,
          paymentMethod: PaymentMethod.cash,
        ),
        idempotencyKey: key,
      );
      if (!ref.mounted) {
        return false;
      }
      _sent = null;
      ref.read(openTripProvider.notifier).follow(trip);
      state = const TripRequest();
      return true;
    } on Refusal catch (refusal) {
      if (ref.mounted) {
        await _learn(refusal, language);
      }
    } on ApiFailure catch (failure) {
      if (ref.mounted) {
        state = TripRequest(failure: failure);
      }
    }
    return false;
  }

  Future<void> _learn(Refusal refusal, AppLanguage language) async {
    final estimates = ref.read(tripEstimateProvider.notifier);
    switch (refusal.code) {
      case ErrorCodes.estimateExpired ||
          ErrorCodes.estimateUsed ||
          ErrorCodes.serviceTypeUnavailable:
        _sent = null;
        state = const TripRequest();
        estimates.askAgain(after: refusal);
      case ErrorCodes.outsideServiceArea:
        _sent = null;
        state = const TripRequest();
        estimates.refuse(refusal);
      case ErrorCodes.activeTripExists:
        await ref.read(openTripProvider.notifier).find();
        if (ref.mounted) {
          state = ref.read(openTripProvider).isThere
              ? const TripRequest()
              : TripRequest(failure: refusal);
        }
      default:
        final limit = HeldBack.by(refusal, language);
        state = TripRequest(failure: refusal, limit: limit);
        if (limit != null) {
          _limitEnds?.cancel();
          _limitEnds = Timer(limit.rest, () => state = const TripRequest());
        }
    }
  }
}
