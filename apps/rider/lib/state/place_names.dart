import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/state/chosen_place.dart';
import 'package:taxi_ui/taxi_ui.dart';

final placeNamesProvider = Provider<PlaceNames>(
  (ref) => PlaceNames(ref.watch(coreProvider)),
);

/// What a point is called, in the language of the app (PLAN-23 section 3.10).
final class PlaceNames {
  const PlaceNames(this._core);

  final TaxiCore _core;

  /// Without a name, with half of an answer and without any answer the point stays a point on the map.
  Future<PlaceOnMap> of(GeoPoint point) async {
    try {
      final found = await _core.client.findAddress(
        lat: point.lat,
        lng: point.lng,
      );
      if (found.complete) {
        return PlaceOnMap(
          point,
          name: found.name,
          detail: found.description,
          isUnderPin: true,
        );
      }
    } on ApiFailure {
      // A point is a point without its name too. The core has written the failure into the log.
    }
    return PlaceOnMap(point, isUnderPin: true);
  }
}

/// Asks for the name of the point under a pin when the map has rested for a while, and takes the answer to
/// the newest question alone.
final class PinNaming {
  PinNaming(this._names, {required this.onNamed});

  static const pause = Duration(milliseconds: 400);

  final PlaceNames _names;
  final void Function(PlaceOnMap named) onNamed;

  Timer? _pause;
  GeoPoint? _point;
  int _question = 0;

  /// The map rests over [point].
  void rest(GeoPoint point) {
    stop();
    _point = point;
    _pause = Timer(pause, _ask);
  }

  /// The language changed, so the name has another one.
  void askAgain() {
    if (_point != null) {
      _pause?.cancel();
      _ask();
    }
  }

  /// Nobody waits for a name any more.
  void stop() {
    _question++;
    _pause?.cancel();
    _point = null;
  }

  Future<void> _ask() async {
    final question = ++_question;
    final named = await _names.of(_point!);
    if (question == _question) {
      onNamed(named);
    }
  }
}
