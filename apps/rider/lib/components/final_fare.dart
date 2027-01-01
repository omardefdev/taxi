import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// What the rider pays after the ride, in cash and to the driver alone (PLAN-25 section 3.11, F-09). There is no button
/// for it: the driver confirms the payment.
class PaymentPart extends StatelessWidget {
  const PaymentPart(this.trip, {super.key});

  final TripAnswer trip;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final fare = trip.finalFare;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.small,
      children: [
        Text(texts.payDriver, style: Theme.of(context).textTheme.titleMedium),
        if (fare != null) FinalFare(fare),
        Text(texts.estimatedFare(amountText(texts, trip.estimatedFare))),
        if (fare != null) ...[const Divider(height: 1), _PartsOfFare(fare)],
        Text(texts.finalFareFollows),
        Text(texts.driverConfirms),
      ],
    );
  }
}

class FinalFare extends StatelessWidget {
  const FinalFare(this.fare, {super.key});

  final FinalFareAnswer fare;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    return Text(
      texts.finalFare(amountText(texts, fare.total)),
      style: Theme.of(context).textTheme.titleLarge,
    );
  }
}

/// The parts that add up to the final fare (F-09 section 3).
class _PartsOfFare extends StatelessWidget {
  const _PartsOfFare(this.fare);

  final FinalFareAnswer fare;

  /// The minimum and the rounding are often nothing, and then they say nothing.
  static bool _isNothing(Money part) => !part.amount.contains(_notZero);
  static final _notZero = RegExp('[1-9]');

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final FinalFareAnswer(
      :flagFall,
      :distance,
      :time,
      :minimum,
      :rounding,
      :distanceMetres,
      :durationSeconds,
    ) = fare;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.tiny,
      children: [
        for (final (name, part) in [
          (texts.flagFall, flagFall),
          (texts.fareOfDistance(distanceText(texts, distanceMetres)), distance),
          (texts.fareOfTime(durationText(texts, durationSeconds)), time),
          if (!_isNothing(minimum)) (texts.upToMinimum, minimum),
          if (!_isNothing(rounding)) (texts.rounding, rounding),
        ])
          MergeSemantics(
            // A long amount goes below its name, and never into two lines beside it.
            child: Wrap(
              alignment: WrapAlignment.spaceBetween,
              spacing: Gaps.medium,
              children: [Text(name), Text(amountText(texts, part))],
            ),
          ),
      ],
    );
  }
}

/// What a completed trip says of its money (PLAN-25 section 3.12). The invoice itself has a place of its own later.
class PaidPart extends StatelessWidget {
  const PaidPart(this.trip, {super.key});

  final TripAnswer trip;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final TripAnswer(:finalFare, :collectedCash, :invoiceNumber) = trip;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.tiny,
      children: [
        Text(texts.tripPaid),
        if (finalFare != null) FinalFare(finalFare),
        if (collectedCash case CollectedCashAnswer(:final received)
            when received.amount != finalFare?.total.amount)
          Text(texts.collectedCash(amountText(texts, received))),
        if (invoiceNumber != null)
          Text(
            texts.invoiceNumber(DirectionOfText.leftToRight('$invoiceNumber')),
          ),
      ],
    );
  }
}
