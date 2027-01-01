import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// Who drives, and with which vehicle (PLAN-25 section 3.7), so that the rider gets into the right one.
class DriverCard extends StatelessWidget {
  const DriverCard(this.trip, {super.key});

  final TripAnswer trip;

  @override
  Widget build(BuildContext context) {
    final TripAnswer(:driver, :vehicle) = trip;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.small,
      children: [
        if (driver != null) _Driver(driver),
        if (vehicle != null) _Vehicle(vehicle),
      ],
    );
  }
}

class _Driver extends StatelessWidget {
  const _Driver(this.driver);

  final TripDriverAnswer driver;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final TripDriverAnswer(:firstName, :averageRating) = driver;
    return _Part(
      icon: Icons.person_outline,
      title: firstName == null ? texts.driver : DirectionOfText.own(firstName),
      children: [
        // Fewer than five ratings say nothing, and the server sends none then (F-11/BR-7).
        Text(
          averageRating == null
              ? texts.newDriver
              : texts.averageRating(
                  DirectionOfText.leftToRight(averageRating.toStringAsFixed(1)),
                ),
        ),
      ],
    );
  }
}

class _Vehicle extends StatelessWidget {
  const _Vehicle(this.vehicle);

  final TripVehicleAnswer vehicle;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final TripVehicleAnswer(:plate, :typeName, :colour, :colourName, :mark) =
        vehicle;
    return _Part(
      icon: Icons.local_taxi_outlined,
      title: DirectionOfText.own(typeName),
      children: [
        Row(
          spacing: Gaps.small,
          children: [
            if (VehicleColours.of(colour) case final dot?) _Dot(dot),
            Flexible(child: Text(colourName)),
          ],
        ),
        Text.rich(
          TextSpan(
            text: '${texts.plate}: ',
            children: [
              TextSpan(
                text: DirectionOfText.leftToRight(plate),
                style: Theme.of(context).textTheme.titleMedium,
              ),
            ],
          ),
        ),
        if (mark != null) Text(texts.vehicleMark(DirectionOfText.own(mark))),
      ],
    );
  }
}

/// A sign beside a title, with lines below it.
class _Part extends StatelessWidget {
  const _Part({
    required this.icon,
    required this.title,
    required this.children,
  });

  final IconData icon;
  final String title;
  final List<Widget> children;

  @override
  Widget build(BuildContext context) => Row(
    crossAxisAlignment: CrossAxisAlignment.start,
    spacing: Gaps.medium,
    children: [
      Icon(icon),
      Expanded(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(title, style: Theme.of(context).textTheme.titleMedium),
            ...children,
          ],
        ),
      ),
    ],
  );
}

/// The name of the colour stands beside it, so a screen reader needs no word for it.
class _Dot extends StatelessWidget {
  const _Dot(this.color);

  final Color color;

  @override
  Widget build(BuildContext context) => DecoratedBox(
    decoration: BoxDecoration(
      color: color,
      shape: BoxShape.circle,
      // A white dot on a white sheet has an edge too.
      border: Border.all(color: Theme.of(context).colorScheme.outline),
    ),
    child: const SizedBox.square(dimension: Sizes.dot),
  );
}
