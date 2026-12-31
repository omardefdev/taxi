import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:material_ui/material_ui.dart';
import 'package:taxi_own_location/taxi_own_location.dart';
import 'package:taxi_rider/state/own_location.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// What stands in the way of the own location, and how it ends (PLAN-23 section 3.7). Nothing while nothing
/// does. Only its button lets the phone ask, after these words have said what the location is for.
class LocationNotice extends ConsumerWidget {
  const LocationNotice({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final texts = Texts.of(context);
    final OwnLocation(:ask, :openSettings) = ref.watch(ownLocationProvider);
    final (title, text, label, action) = switch (ref.watch(
      ownLocationStateProvider,
    )) {
      OwnLocationNotAllowed() => (
        texts.ownLocationWhy,
        texts.ownLocationWhyText,
        texts.allowLocation,
        ask,
      ),
      OwnLocationRefused() => (
        texts.locationPermissionMissing,
        texts.ownLocationRefusedText,
        texts.openPhoneSettings,
        openSettings,
      ),
      OwnLocationSwitchedOff() => (
        texts.locationSwitchedOff,
        texts.ownLocationOffText,
        texts.openPhoneSettings,
        openSettings,
      ),
      OwnLocationUnknown() ||
      OwnLocationAwaited() ||
      OwnLocationFound() => (null, '', '', ask),
    };
    return title == null
        ? const SizedBox.shrink()
        : Notice(
            title: title,
            text: text,
            icon: Icons.location_disabled,
            children: [
              OutlinedButton(
                onPressed: () => action().ignore(),
                child: Text(label),
              ),
            ],
          );
  }
}
