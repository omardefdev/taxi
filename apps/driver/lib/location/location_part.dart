import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_driver/location/location_providers.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The sending of the location on the temporary home: what happens with the location, the switch, the
/// state, the mode, and how many points there are. PLAN-27 replaces it with S-D-03 and S-D-04.
class LocationPart extends ConsumerWidget {
  const LocationPart({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final status = ref.watch(sendingStatusProvider);
    final sending = ref.watch(locationSendingProvider);
    return PopScope(
      // The end of the last screen ends the program, and the sending with it.
      canPop: !status.isWanted,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) {
          ref.read(driverPhoneProvider).goToBack().ignore();
        }
      },
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: Gaps.medium,
        children: [
          SwitchListTile(
            contentPadding: EdgeInsetsDirectional.zero,
            title: Text(texts.locationSending),
            subtitle: Text(texts.locationSendingText),
            value: status.isWanted,
            onChanged: (isOn) =>
                (isOn ? switchSendingOn(ref) : sending.switchOff()).ignore(),
          ),
          _State(status.state, onOpenSettings: sending.openSettings),
          SegmentedButton<SendingMode>(
            showSelectedIcon: false,
            segments: [
              ButtonSegment(
                value: SendingMode.outsideTrip,
                label: Text(texts.outsideTrip),
              ),
              ButtonSegment(
                value: SendingMode.inTrip,
                label: Text(texts.inTrip),
              ),
            ],
            selected: {status.mode},
            onSelectionChanged: (modes) =>
                sending.setMode(modes.single).ignore(),
          ),
          Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(texts.pointsRecorded(status.recorded)),
              Text(texts.pointsSent(status.sent)),
              Text(texts.pointsWaiting(status.waiting)),
            ],
          ),
        ],
      ),
    );
  }
}

class _State extends StatelessWidget {
  const _State(this.state, {required this.onOpenSettings});

  final SendingState state;
  final Future<void> Function() onOpenSettings;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    return switch (state) {
      SendingOff() => Notice(
        title: texts.locationIsNotSent,
        icon: Icons.location_disabled,
      ),
      SendingOn() => Notice(
        title: texts.locationIsSent,
        icon: Icons.my_location,
      ),
      SendingBlocked(:final reason) => Notice(
        title: switch (reason) {
          LocationBlock.permissionMissing => texts.locationPermissionMissing,
          LocationBlock.onlyApproximate => texts.preciseLocationMissing,
          LocationBlock.switchedOff => texts.locationSwitchedOff,
        },
        text: switch (reason) {
          LocationBlock.permissionMissing =>
            texts.locationPermissionMissingText,
          LocationBlock.onlyApproximate => texts.preciseLocationMissingText,
          LocationBlock.switchedOff => texts.locationSwitchedOffText,
        },
        icon: Icons.location_off_outlined,
        isProblem: true,
        children: [
          OutlinedButton(
            onPressed: () => onOpenSettings().ignore(),
            child: Text(texts.openPhoneSettings),
          ),
        ],
      ),
    };
  }
}
