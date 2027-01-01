import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// What stays in sight of a trip with a driver while the rest of the sheet scrolls: the trip code, while it opens
/// the ride, and the button that calls the driver (PLAN-25 sections 3.5 to 3.7).
///
/// The code is what the last answer of the trip has. Nothing else keeps it.
class CodeAndCall extends StatelessWidget {
  const CodeAndCall(this.trip, {super.key});

  final TripAnswer trip;

  static bool hasCodeIn(TripState state) =>
      state == TripState.accepted || state == TripState.arrived;

  /// Whether there is anything to show.
  static bool isNeeded(TripAnswer trip) =>
      hasCodeIn(trip.state) || trip.driver?.phone != null;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final call = switch (trip.driver?.phone) {
      final phone? => CallButton(
        phone: phone,
        label: texts.callDriver,
        isMain: true,
      ),
      null => null,
    };
    if (!hasCodeIn(trip.state)) {
      return call ?? const SizedBox.shrink();
    }
    final code = trip.code;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.small,
      children: [
        if (code == null) ...[
          Notice(
            title: texts.codeNotShown,
            text: texts.codeNotShownText,
            children: const [HelpButton()],
          ),
          ?call,
        ] else ...[
          Row(
            spacing: Gaps.medium,
            children: [
              Expanded(child: _Code(code)),
              if (call != null) Flexible(child: call),
            ],
          ),
          Text(
            texts.tripCodeText,
            style: Theme.of(context).textTheme.bodySmall,
          ),
        ],
      ],
    );
  }
}

/// Large digits from left to right (C-05/AC-1). A screen reader says one after the other.
class _Code extends StatelessWidget {
  const _Code(this.code);

  final String code;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final styles = Theme.of(context).textTheme;
    return Semantics(
      container: true,
      liveRegion: true,
      label: '${texts.tripCode}: ${code.split('').join(' ')}',
      excludeSemantics: true,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(texts.tripCode, style: styles.labelMedium),
          // A longer code gets smaller digits, and never a second line.
          FittedBox(
            fit: BoxFit.scaleDown,
            child: Text(
              code,
              textDirection: TextDirection.ltr,
              style: styles.displaySmall,
            ),
          ),
        ],
      ),
    );
  }
}
