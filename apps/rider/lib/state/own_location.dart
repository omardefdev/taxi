import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_own_location/taxi_own_location.dart';

/// The location of the phone. A test plays it.
final ownLocationSourceProvider = Provider<OwnLocationSource>(
  (ref) => const PhoneOwnLocationSource(),
);

/// It goes with the last screen that shows it, and the place of the rider with it.
final ownLocationProvider = Provider.autoDispose<OwnLocation>((ref) {
  final location = OwnLocation(ref.watch(ownLocationSourceProvider));
  ref.onDispose(() => location.close().ignore());
  return location;
});

/// What the app knows of the own location. The phone is read only while a screen that watches this one is on
/// top: Riverpod pauses the others.
final ownLocationStateProvider =
    NotifierProvider.autoDispose<OwnLocationFollower, OwnLocationState>(
      OwnLocationFollower.new,
    );

final class OwnLocationFollower extends Notifier<OwnLocationState> {
  StreamSubscription<OwnLocationState>? _listening;

  @override
  OwnLocationState build() {
    final location = ref.watch(ownLocationProvider);
    void stop() {
      _listening?.cancel().ignore();
      _listening = null;
    }

    void listen() =>
        _listening ??= location.states.listen((next) => state = next);

    ref
      ..onCancel(stop)
      ..onResume(listen)
      ..onDispose(stop);
    listen();
    return location.state;
  }
}
