import 'package:clock/clock.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver_location/src/location_point.dart';
import 'package:taxi_driver_location/src/point_store.dart';

/// The rules of the points that wait on the phone (PLAN-09 section 3.7): the order, the age, and that
/// a point leaves only after the yes of the server.
final class PointQueue {
  PointQueue(this._store, {required this._onDropped});

  final PointStore _store;

  /// Learns how many points were too old.
  final void Function(int count) _onDropped;

  /// How long a point waits at most.
  Duration longest = Duration(hours: Settings.queueHours.fallback);

  Future<void> add(LocationPoint point) => _store.add(point);

  /// The next batch: the oldest points first.
  Future<List<LocationPoint>> next(int most) async {
    await dropOld();
    return _store.oldest(most);
  }

  /// The server has these points now.
  Future<void> taken(List<LocationPoint> batch) =>
      _store.remove([for (final point in batch) point.measuredAt]);

  Future<void> dropOld() async {
    final dropped = await _store.removeBefore(clock.now().subtract(longest));
    if (dropped > 0) {
      AppLog.event(AppEvent.locationsTooOld);
      _onDropped(dropped);
    }
  }

  Future<int> count() => _store.count();
}
