import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_driver/location/driver_phone.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The parts of the phone. A test plays them.
final locationSourceProvider = Provider<LocationSource>(
  (ref) => const PhoneLocationSource(),
);
final pointStoreProvider = Provider<PointStore>((ref) => SqlitePointStore());
final driverPhoneProvider = Provider<DriverPhone>(
  (ref) => const AndroidDriverPhone(),
);

/// The sending of the location. It works from the start of the app to its end, whatever screen is
/// shown.
final locationSendingProvider = Provider<LocationSending>((ref) {
  final core = ref.watch(coreProvider);
  final sending = LocationSending(
    core: core,
    source: ref.watch(locationSourceProvider),
    store: ref.watch(pointStoreProvider),
    notice: () {
      final texts = lookupTexts(Locale(core.language.value.code));
      return LocationNotice(
        title: texts.locationSending,
        text: texts.locationIsSent,
      );
    },
  );
  ref.onDispose(sending.close);
  return sending;
});

/// What a screen shows of it.
final sendingStatusProvider = Provider<SendingStatus>((ref) {
  final status = ref.watch(locationSendingProvider).status;
  status.addListener(ref.invalidateSelf);
  ref.onDispose(() => status.removeListener(ref.invalidateSelf));
  return status.value;
});

/// Switches the sending on for a person who has read what happens with the location. The questions of
/// Android come first, because a notification that was not allowed at the start never shows.
Future<void> switchSendingOn(WidgetRef ref) async {
  final sending = ref.read(locationSendingProvider);
  final phone = ref.read(driverPhoneProvider);
  if (await sending.askPermission()) {
    await phone.askForNotifications();
  }
  await sending.switchOn();
}
