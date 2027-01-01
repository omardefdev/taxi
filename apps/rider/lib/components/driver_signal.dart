import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/state/driver_place.dart';
import 'package:taxi_rider/state/driver_way.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// How long the driver still needs to the next point of the trip (PLAN-25 section 3.8), or that nobody knows where the
/// driver is. Nothing while the signal is lost, and nothing without an answer of the route service.
class DrivingTime extends ConsumerWidget {
  const DrivingTime(this.state, {super.key});

  final TripState state;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    if (ref.watch(driverPlaceProvider) == null) {
      return Text(texts.driverPlaceUnknown);
    }
    final way = ref.watch(driverWayProvider);
    if (way == null || ref.watch(isSignalLostProvider)) {
      return const SizedBox.shrink();
    }
    final duration = durationText(texts, way.seconds);
    return Text(
      state == TripState.inProgress
          ? texts.timeToDestination(duration)
          : texts.arrivalTime(duration),
      style: Theme.of(context).textTheme.titleMedium,
    );
  }
}

/// Says that the vehicle on the map stands where it was seen last, and since when (PLAN-25 section 3.9).
class LostSignalNotice extends ConsumerWidget {
  const LostSignalNotice(this.place, {super.key});

  final DriverPlace place;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    return Notice(
      title: texts.signalLost,
      icon: Icons.location_disabled,
      children: [
        RunningTime(
          since: ref.watch(serverTimeProvider).onPhone(place.at),
          builder: (context, passed) =>
              Text(texts.lastPlaceOfDriver(timeText(passed))),
        ),
      ],
    );
  }
}
