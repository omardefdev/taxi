import 'package:taxi_driver_location/src/location_point.dart';
import 'package:taxi_driver_location/src/point_store.dart';

/// A queue that lives as long as the test, like the file of a phone on which the app starts again and
/// again.
final class MemoryPointStore implements PointStore {
  final Map<DateTime, LocationPoint> points = {};
  final Map<StoredWord, String> words = {};

  /// Whether every use of the store fails.
  bool isBroken = false;

  @override
  Future<void> add(LocationPoint point) async {
    _fail();
    points.putIfAbsent(point.measuredAt, () => point);
  }

  @override
  Future<List<LocationPoint>> oldest(int count) async {
    _fail();
    final times = points.keys.toList()..sort();
    return [for (final time in times.take(count)) points[time]!];
  }

  @override
  Future<void> remove(List<DateTime> times) async {
    _fail();
    times.forEach(points.remove);
  }

  @override
  Future<int> removeBefore(DateTime time) async {
    _fail();
    final before = points.length;
    points.removeWhere((at, _) => at.isBefore(time));
    return before - points.length;
  }

  @override
  Future<int> count() async {
    _fail();
    return points.length;
  }

  @override
  Future<String?> read(StoredWord word) async {
    _fail();
    return words[word];
  }

  @override
  Future<void> write(StoredWord word, String value) async {
    _fail();
    words[word] = value;
  }

  @override
  Future<void> clear() async {
    _fail();
    points.clear();
    words.clear();
  }

  @override
  Future<void> close() async {}

  void _fail() {
    if (isBroken) {
      throw const FormatException('The queue of the test is broken');
    }
  }
}
