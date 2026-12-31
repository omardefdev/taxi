import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_rider/state/place_names.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The trip points, «نقطتا الرحلة»: the pickup point and the destination that the rider chose (PLAN-23 section
/// 3.13). PLAN-24 takes them from here.
///
/// They live in the memory alone. The main map holds them, so they go with the sign-out, with the account
/// and with the end of the app.
final tripPointsProvider =
    NotifierProvider.autoDispose<TripPointsKeeper, TripPoints>(
      TripPointsKeeper.new,
    );

final class TripPoints {
  const TripPoints({this.pickup, this.destination});

  /// Null while nobody has set it. A place that is known only about sets none.
  final ChosenPlace? pickup;
  final ChosenPlace? destination;

  bool get areBoth => pickup != null && destination != null;
}

final class TripPointsKeeper extends Notifier<TripPoints> {
  /// Where the main map looks. A search without the own location begins there.
  GeoPoint? middle;

  @override
  TripPoints build() {
    ref.listen(languageProvider, (_, _) => _nameAgain().ignore());
    return const TripPoints();
  }

  void setPickup(ChosenPlace? pickup) =>
      state = TripPoints(pickup: pickup, destination: state.destination);

  void setDestination(ChosenPlace? destination) =>
      state = TripPoints(pickup: state.pickup, destination: destination);

  void clear() => state = const TripPoints();

  /// The name that the app asked for has the language of its question. The main map itself asks again for the
  /// point under its pin, which stands there until both points are chosen.
  Future<void> _nameAgain() async {
    final names = ref.read(placeNamesProvider);
    if (state.pickup case final PlaceOnMap pickup
        when pickup.isUnderPin && state.areBoth) {
      final named = await names.of(pickup.point);
      if (ref.mounted && identical(state.pickup, pickup)) {
        setPickup(named);
      }
    }
    if (!ref.mounted) {
      return;
    }
    if (state.destination case final PlaceOnMap end when end.isUnderPin) {
      final named = await names.of(end.point);
      if (ref.mounted && identical(state.destination, end)) {
        setDestination(named);
      }
    }
  }
}
