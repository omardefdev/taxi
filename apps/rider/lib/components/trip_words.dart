import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The state of a trip in words, as `docs/spec/05-trip-lifecycle.md` calls it.
String stateText(Texts texts, TripAnswer trip) => switch (trip.state) {
  TripState.requested => texts.tripRequested,
  TripState.searching => texts.tripSearching,
  TripState.accepted => texts.tripAccepted,
  TripState.arrived => texts.tripArrived,
  TripState.inProgress => texts.tripInProgress,
  TripState.awaitingPayment => texts.tripAwaitingPayment,
  TripState.completed => texts.tripCompleted,
  TripState.cancelled =>
    trip.cancellation?.cancelledBy == TripActorKind.staff
        ? texts.tripCancelledByStaff
        : texts.tripCancelled,
  TripState.noDriverFound => texts.noDriverFound,
  // A later version of the server has more states than this app.
  TripState.unknown => texts.openTrip,
};

/// What the rider asked for, and the number that names the trip to the support.
class TripFacts extends StatelessWidget {
  const TripFacts(this.trip, {this.hasPayment = false, super.key});

  final TripAnswer trip;

  /// Whether the payment method stands there too.
  final bool hasPayment;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.tiny,
      children: [
        Text(texts.serviceType(DirectionOfText.own(trip.serviceType.name))),
        Text(texts.estimatedFare(amountText(texts, trip.estimatedFare))),
        if (hasPayment && trip.paymentMethod == PaymentMethod.cash)
          Text(texts.paymentInCash),
        Text(texts.tripNumber(DirectionOfText.leftToRight('${trip.number}'))),
      ],
    );
  }
}
