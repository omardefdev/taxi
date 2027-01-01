import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_rider/state/chosen_place.dart';

/// Whether the app still leads a map, or the person has moved it.
///
/// The library tells only where a map came to rest. While the app follows a vehicle, it sends the map on before the
/// last movement has ended, so a rest may be at an aim of before, and also between two of them.
final class MapLead {
  /// The aims that may still be on their way, the newest one last. The first one is where the map was, and it stays:
  /// a map that is slow to come begins there.
  final List<GeoPoint> _aims = [];

  /// More than the map can have open at one time.
  static const _most = 6;

  /// Two places are the same within this distance.
  static const _metres = 5.0;

  bool _isOfApp = true;

  bool get isOfApp => _isOfApp;

  /// The app leads the map to another middle.
  void leadTo(GeoPoint middle) {
    _isOfApp = true;
    _aims.add(middle);
    if (_aims.length > _most) {
      _aims.removeAt(1);
    }
  }

  /// The person has said where to look, or the app shows something else.
  void leave() {
    _isOfApp = false;
    _aims.clear();
  }

  /// The map came to rest.
  void rest(GeoPoint middle) {
    if (!_isOfApp) {
      return;
    }
    for (var newest = _aims.length - 1; newest >= 0; newest--) {
      final from = _aims[newest == 0 ? 0 : newest - 1];
      if (metresFromWay(middle, from, _aims[newest]) < _metres) {
        _aims.replaceRange(0, newest, [middle]);
        return;
      }
    }
    leave();
  }
}
