import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_maps/taxi_maps.dart';
import 'package:taxi_rider/state/open_trip.dart';
import 'package:taxi_rider/state/trip_points.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The estimates for the trip points of now (PLAN-24 sections 3.3 to 3.6). They live in the memory alone.
///
/// The app asks when both points are there, when one of them or the language changes, and when the rider asks.
/// It never asks by itself because an estimate has ended.
final tripEstimateProvider =
    NotifierProvider.autoDispose<TripEstimateKeeper, TripEstimate>(
      TripEstimateKeeper.new,
    );

sealed class TripEstimate {
  const TripEstimate();

  /// What a request goes out with. Null while there is nothing to request.
  FareEstimate? get selected => null;
}

/// The trip points are not both there, or the app follows a trip.
final class NoEstimate extends TripEstimate {
  const NoEstimate();
}

/// The answer is on its way.
final class EstimateAwaited extends TripEstimate {
  const EstimateAwaited();
}

final class EstimateShown extends TripEstimate {
  const EstimateShown(
    this.answer, {
    required this.line,
    required this.choice,
    this.after,
    this.hasEnded = false,
  });

  final FareEstimates answer;

  /// The places of the planned route. Empty when the app cannot read them.
  final List<GeoPoint> line;

  /// Null when no service type is offered.
  final FareEstimate? choice;

  /// Why the server refused a request with the estimate of before. Null when it refused none.
  final Refusal? after;

  /// Whether the end is over, in the time of the server. The amounts hold no longer.
  final bool hasEnded;

  @override
  FareEstimate? get selected => hasEnded ? null : choice;
}

/// There is no estimate, and why.
final class EstimateFailed extends TripEstimate {
  const EstimateFailed(this.failure, {this.limit});

  final ApiFailure failure;

  /// Until when the app may not ask again.
  final HeldBack? limit;
}

final class TripEstimateKeeper extends Notifier<TripEstimate> {
  late GeoPoint _pickup;
  late GeoPoint _destination;
  int _question = 0;
  Timer? _end;
  HeldBack? _limit;

  /// The service type that stays selected as long as an answer has it.
  String? _wanted;

  TaxiCore get _core => ref.read(coreProvider);

  @override
  TripEstimate build() {
    ref
      ..onDispose(_stop)
      // The names of the service types have the language of the question.
      ..watch(languageProvider)
      ..listen(serverTimeProvider, (_, _) => _endInTime())
      // A phone that slept may have missed the moment.
      ..listen(isInFrontProvider, (_, _) => _endInTime());
    final (pickup, destination) = ref.watch(
      tripPointsProvider.select(
        (points) => (points.pickup?.point, points.destination?.point),
      ),
    );
    final isTripThere = ref.watch(
      openTripProvider.select((followed) => followed.isThere),
    );
    if (pickup == null || destination == null || isTripThere) {
      return const NoEstimate();
    }
    _pickup = pickup;
    _destination = destination;
    return _ask();
  }

  /// The rider wants a new one. [after] is why the server refused a request with the one of before.
  void askAgain({Refusal? after}) {
    if (state is! NoEstimate) {
      state = _ask(after: after);
    }
  }

  /// The server refused a request because of the points themselves.
  void refuse(Refusal refusal) {
    _stop();
    state = EstimateFailed(refusal);
  }

  void select(FareEstimate type) {
    if (state case EstimateShown(
      hasEnded: false,
      :final answer,
      :final line,
      :final after,
    )) {
      _wanted = type.serviceTypeId;
      state = EstimateShown(answer, line: line, choice: type, after: after);
    }
  }

  /// The next answer selects this type when it has it.
  void prefer(String serviceTypeId) => _wanted = serviceTypeId;

  /// The estimate of the selected type, when it has not ended in this moment.
  FareEstimate? take() {
    _endInTime();
    return state.selected;
  }

  void _stop() {
    _question++;
    _end?.cancel();
  }

  TripEstimate _ask({Refusal? after}) {
    _stop();
    if (_limit case final limit? when !limit.isOver) {
      return EstimateFailed(limit.refusal, limit: limit);
    }
    _limit = null;
    _answer(_question, after).ignore();
    return const EstimateAwaited();
  }

  /// Only the answer for the two points of now counts.
  Future<void> _answer(int question, Refusal? after) async {
    final language = _core.language.value;
    try {
      final answer = await _core.client.estimateFares(
        EstimateFaresBody(pickup: _pickup, dropoff: _destination),
      );
      if (ref.mounted && question == _question) {
        final choice =
            answer.items
                .where((type) => type.serviceTypeId == _wanted)
                .firstOrNull ??
            answer.items.firstOrNull;
        _wanted = choice?.serviceTypeId ?? _wanted;
        state = EstimateShown(
          answer,
          line: readRouteLine(answer.line) ?? const [],
          choice: choice,
          after: after,
        );
        _endInTime();
      }
    } on ApiFailure catch (failure) {
      if (!ref.mounted) {
        return;
      }
      final limit = failure is Refusal ? HeldBack.by(failure, language) : null;
      // It holds for every two points, so the answer to an older question tells it too.
      _limit = limit ?? _limit;
      if (question == _question) {
        state = EstimateFailed(failure, limit: limit);
      }
    }
  }

  /// Ends the estimate that is shown, now or at its moment in the time of the server.
  void _endInTime() {
    _end?.cancel();
    if (state case EstimateShown(
      hasEnded: false,
      :final answer,
      :final line,
      :final choice?,
    )) {
      final rest = answer.endsAt.difference(_core.serverTime.value.now);
      if (rest > Duration.zero) {
        _end = Timer(rest, _endInTime);
      } else {
        state = EstimateShown(
          answer,
          line: line,
          choice: choice,
          hasEnded: true,
        );
      }
    }
  }
}
