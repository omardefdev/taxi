import 'package:taxi_driver_location/src/location_point.dart';

/// The words that the store keeps beside the points.
enum StoredWord {
  /// Whether the sending should be on.
  wish,
  mode,
}

/// Where the points wait on the phone. It keeps them, and the rules about them stand above it.
abstract interface class PointStore {
  /// Keeps a point. One with a time that is known already changes nothing.
  Future<void> add(LocationPoint point);

  /// The oldest points in the order of their times, at most [count].
  Future<List<LocationPoint>> oldest(int count);

  /// Deletes the points with these times.
  Future<void> remove(List<DateTime> times);

  /// Deletes the points that were measured before [time], and returns how many there were.
  Future<int> removeBefore(DateTime time);

  Future<int> count();

  Future<String?> read(StoredWord word);

  Future<void> write(StoredWord word, String value);

  /// Deletes everything, so that nothing of a point stays on the phone.
  Future<void> clear();

  Future<void> close();
}
