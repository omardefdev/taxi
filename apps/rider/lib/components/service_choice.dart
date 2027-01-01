import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/rider_places.dart';
import 'package:taxi_rider/state/trip_estimate.dart';
import 'package:taxi_rider/state/trip_request.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// What stands in the way of a request: an estimate that is missing or has ended, and a request that made no
/// trip (PLAN-24 sections 3.5, 3.6 and 3.8). Empty while nothing does.
class RequestNotice extends ConsumerWidget {
  const RequestNotice({required this.onRequest, super.key});

  /// Sends the last request once more.
  final VoidCallback onRequest;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final estimate = ref.watch(tripEstimateProvider);
    final TripRequest(:failure, :limit) = ref.watch(tripRequestProvider);
    void askAgain() => ref.read(tripEstimateProvider.notifier).askAgain();
    final notices = [
      if (failure != null)
        _FailureOrLimit(
          failure,
          limit: limit,
          onTryAgain: estimate.selected == null ? null : onRequest,
        ),
      switch (estimate) {
        EstimateFailed(
          failure: Refusal(
                code: ErrorCodes.outsideServiceArea ||
                    ErrorCodes.routeNotFound ||
                    ErrorCodes.validationFailed,
              ) &&
              final refusal,
        ) =>
          _OtherPoint(refusal),
        EstimateFailed(:final failure, :final limit) => _FailureOrLimit(
          failure,
          limit: limit,
          onTryAgain: askAgain,
        ),
        EstimateShown(choice: null) => Notice(
          title: texts.noServiceType,
          text: texts.otherPickupText,
          icon: Icons.wrong_location_outlined,
          children: const [_ChangePickup()],
        ),
        EstimateShown(hasEnded: true) => Notice(
          title: texts.estimateEnded,
          text: texts.estimateEndedText,
          icon: Icons.timer_off_outlined,
          children: [
            OutlinedButton(onPressed: askAgain, child: Text(texts.newEstimate)),
          ],
        ),
        EstimateShown(
          after: Refusal(
            code: ErrorCodes.serviceTypeUnavailable,
            :final problem,
          ),
        ) =>
          Notice(title: problem.title, text: problem.detail),
        EstimateShown(after: Refusal()) => Notice(
          title: texts.estimateIsNew,
          text: texts.estimateIsNewText,
        ),
        _ => null,
      },
    ].nonNulls.toList();
    return notices.isEmpty
        ? const SizedBox.shrink()
        : Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            spacing: Gaps.small,
            children: notices,
          );
  }
}

/// The server takes no trip between these points.
class _OtherPoint extends StatelessWidget {
  const _OtherPoint(this.refusal);

  final Refusal refusal;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final Refusal(:code, :problem) = refusal;
    final isPickup = code == ErrorCodes.outsideServiceArea;
    return Notice(
      title: problem.title,
      // What is wrong with one field says more than that one is wrong.
      text:
          problem.errors?.values
              .expand((field) => field)
              .firstOrNull
              ?.message ??
          problem.detail,
      icon: Icons.wrong_location_outlined,
      isProblem: true,
      children: [
        Text(isPickup ? texts.otherPickupText : texts.otherPointText),
        if (isPickup) const _ChangePickup(),
      ],
    );
  }
}

class _ChangePickup extends StatelessWidget {
  const _ChangePickup();

  @override
  Widget build(BuildContext context) => OutlinedButton(
    onPressed: () => context.push(RiderPlaces.searchPickup).ignore(),
    child: Text(Texts.of(context).changePickup),
  );
}

class _FailureOrLimit extends ConsumerWidget {
  const _FailureOrLimit(
    this.failure, {
    required this.limit,
    required this.onTryAgain,
  });

  final ApiFailure failure;
  final HeldBack? limit;
  final VoidCallback? onTryAgain;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final language = ref.watch(languageProvider);
    return switch (limit) {
      // The words of the server have another language, and the limit still holds.
      HeldBack(language: final earlier, :final until)
          when earlier != language =>
        Countdown(
          until: until,
          builder: (context, pause) {
            final texts = Texts.of(context);
            return pause > Duration.zero
                ? Notice(
                    title: texts.tryAgainIn(timeText(pause)),
                    isProblem: true,
                  )
                : OutlinedButton(
                    onPressed: onTryAgain,
                    child: Text(texts.tryAgain),
                  );
          },
        ),
      final limit => FailureNotice(
        failure,
        until: limit?.until,
        onTryAgain: onTryAgain,
      ),
    };
  }
}

/// The service types with their estimated fares, and what holds for each of them (S-R-07, PLAN-24 sections 3.3
/// and 3.4).
class ServiceChoice extends ConsumerWidget {
  const ServiceChoice({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final isSending = ref.watch(
      tripRequestProvider.select((request) => request.isSending),
    );
    return switch (ref.watch(tripEstimateProvider)) {
      EstimateAwaited() => Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: Gaps.small,
        children: [
          Text(texts.estimateAwaited),
          LinearProgressIndicator(semanticsLabel: texts.loading),
        ],
      ),
      EstimateShown(:final answer, :final choice?, :final hasEnded) => Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: Gaps.small,
        children: [
          RadioGroup<String>(
            groupValue: choice.serviceTypeId,
            onChanged: (id) => ref
                .read(tripEstimateProvider.notifier)
                .select(
                  answer.items.firstWhere((type) => type.serviceTypeId == id),
                ),
            child: Column(
              children: [
                for (final type in answer.items)
                  _ServiceType(type, hasEnded: hasEnded, isOn: !isSending),
              ],
            ),
          ),
          Text(
            texts.plannedRoute(
              distanceText(texts, answer.distanceMetres),
              durationText(texts, answer.durationSeconds),
            ),
          ),
          Text(texts.paymentInCash),
          Text(texts.finalFareText),
        ],
      ),
      _ => const SizedBox.shrink(),
    };
  }
}

class _ServiceType extends StatelessWidget {
  const _ServiceType(this.type, {required this.hasEnded, required this.isOn});

  final FareEstimate type;

  /// An amount that no longer holds is not shown.
  final bool hasEnded;
  final bool isOn;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final theme = Theme.of(context).textTheme;
    return RadioListTile<String>(
      value: type.serviceTypeId,
      enabled: isOn && !hasEnded,
      contentPadding: EdgeInsetsDirectional.zero,
      title: Wrap(
        spacing: Gaps.small,
        crossAxisAlignment: WrapCrossAlignment.center,
        children: [
          Text(DirectionOfText.own(type.name), style: theme.titleMedium),
          Text(texts.passengers(type.capacity), style: theme.bodySmall),
        ],
      ),
      subtitle: hasEnded
          ? null
          : Text(texts.estimatedFare(amountText(texts, type.fare))),
    );
  }
}

/// The button of the request, with the amount that the rider agrees to. It stays in sight.
class RequestButton extends ConsumerWidget {
  const RequestButton({required this.onPressed, super.key});

  final VoidCallback onPressed;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final selected = ref.watch(
      tripEstimateProvider.select((estimate) => estimate.selected),
    );
    final TripRequest(:isSending, :limit) = ref.watch(tripRequestProvider);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.small,
      children: [
        if (selected != null)
          Text(
            texts.estimatedFare(amountText(texts, selected.fare)),
            style: Theme.of(context).textTheme.titleMedium,
          ),
        MainButton(
          label: texts.requestTrip,
          isBusy: isSending,
          onPressed: selected == null || limit != null ? null : onPressed,
        ),
      ],
    );
  }
}
