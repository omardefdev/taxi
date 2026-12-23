import 'package:flutter/services.dart';
import 'package:sqflite/sqflite.dart';
import 'package:taxi_driver_location/src/location_point.dart';
import 'package:taxi_driver_location/src/point_store.dart';

/// The points in a SQLite file in the private folder of the app. The one class that names the package
/// of the queue (APP-1).
final class SqlitePointStore implements PointStore {
  /// A test gives its own [factory] and [path]. On a phone the plugin has both.
  SqlitePointStore({this._factory, this._path});

  static const fileName = 'location_queue.db';

  // What SQLite says of a file that it cannot read.
  static const _corrupt = 11;
  static const _noDatabase = 26;

  final DatabaseFactory? _factory;
  final String? _path;
  Future<Database>? _database;

  @override
  Future<void> add(LocationPoint point) async {
    await (await _opened).insert('points', {
      'measured_at': point.measuredAt.microsecondsSinceEpoch,
      'latitude': point.latitude,
      'longitude': point.longitude,
      'accuracy_metres': point.accuracyMetres,
      'speed_metres_per_second': point.speedMetresPerSecond,
      'direction_degrees': point.directionDegrees,
      'is_mock': point.isMock ? 1 : 0,
    }, conflictAlgorithm: ConflictAlgorithm.ignore);
  }

  @override
  Future<List<LocationPoint>> oldest(int count) async => [
    for (final row in await (await _opened).query(
      'points',
      orderBy: 'measured_at',
      limit: count,
    ))
      LocationPoint(
        measuredAt: DateTime.fromMicrosecondsSinceEpoch(
          row['measured_at']! as int,
          isUtc: true,
        ),
        latitude: (row['latitude']! as num).toDouble(),
        longitude: (row['longitude']! as num).toDouble(),
        accuracyMetres: row['accuracy_metres'] as int?,
        speedMetresPerSecond: (row['speed_metres_per_second'] as num?)
            ?.toDouble(),
        directionDegrees: (row['direction_degrees'] as num?)?.toDouble(),
        isMock: row['is_mock'] == 1,
      ),
  ];

  @override
  Future<void> remove(List<DateTime> times) async {
    final batch = (await _opened).batch();
    for (final time in times) {
      batch.delete(
        'points',
        where: 'measured_at=?',
        whereArgs: [time.microsecondsSinceEpoch],
      );
    }
    // All of them in one transaction.
    await batch.commit(noResult: true);
  }

  @override
  Future<int> removeBefore(DateTime time) async => (await _opened).rawDelete(
    await _sql('remove_before'),
    [time.microsecondsSinceEpoch],
  );

  @override
  Future<int> count() async => Sqflite.firstIntValue(
    await (await _opened).rawQuery(await _sql('count')),
  )!;

  @override
  Future<String?> read(StoredWord word) async {
    final rows = await (await _opened).query(
      'words',
      where: 'name=?',
      whereArgs: [word.name],
    );
    return rows.isEmpty ? null : rows.single['value']! as String;
  }

  @override
  Future<void> write(StoredWord word, String value) async {
    await (await _opened).insert('words', {
      'name': word.name,
      'value': value,
    }, conflictAlgorithm: ConflictAlgorithm.replace);
  }

  /// The file goes and a new one comes, because a deleted row can leave its bytes in the file.
  @override
  Future<void> clear() async {
    final before = _database;
    _database = _anew(before);
    await _opened;
  }

  @override
  Future<void> close() async {
    final before = _database;
    _database = null;
    await _closed(before);
  }

  /// What comes while the file is opened or changed waits for it. After a failure the next use tries
  /// again.
  Future<Database> get _opened async {
    final opening = _database ??= _open();
    try {
      return await opening;
    } on Object {
      if (identical(_database, opening)) {
        _database = null;
      }
      rethrow;
    }
  }

  Future<Database> _anew(Future<Database>? before) async {
    await _closed(before);
    await _files.deleteDatabase(await _place);
    final database = await _open();
    // The plugin does not say when it could not delete the file.
    await database.delete('points');
    await database.delete('words');
    return database;
  }

  static Future<void> _closed(Future<Database>? opened) async {
    try {
      await (await opened)?.close();
    } on DatabaseException {
      // It could not be opened, so nothing is there to close.
    }
  }

  /// A file that cannot be read gives no point back, so a new one takes its place.
  Future<Database> _open() async {
    try {
      return await _openFile();
    } on DatabaseException catch (failure) {
      if (((failure.getResultCode() ?? 0) & 0xff)
          case _corrupt || _noDatabase) {
        await _files.deleteDatabase(await _place);
        return _openFile();
      }
      rethrow;
    }
  }

  Future<Database> _openFile() async => _files.openDatabase(
    await _place,
    options: OpenDatabaseOptions(
      version: 1,
      // The answer is a row, and Android allows it only for a query.
      onConfigure: (database) async =>
          database.rawQuery(await _sql('configure')),
      onCreate: (database, _) async {
        await database.execute(await _sql('create_points'));
        await database.execute(await _sql('create_words'));
      },
    ),
  );

  /// The statement with this name in queue.sql, without the lines that explain it.
  static Future<String> _sql(String name) async {
    final file = await rootBundle.loadString(
      'packages/taxi_driver_location/src/queue.sql',
    );
    return file
        .split('\n')
        .skipWhile((line) => line.trim() != '--: $name')
        .skip(1)
        .takeWhile((line) => !line.startsWith('--'))
        .join('\n')
        .trim();
  }

  DatabaseFactory get _files => _factory ?? databaseFactory;

  Future<String> get _place async =>
      _path ?? '${await _files.getDatabasesPath()}/$fileName';
}
