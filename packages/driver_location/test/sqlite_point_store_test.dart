import 'dart:io';
import 'dart:typed_data';

import 'package:flutter_test/flutter_test.dart';
import 'package:sqflite_common_ffi/sqflite_ffi.dart';
import 'package:taxi_driver_location/src/location_point.dart';
import 'package:taxi_driver_location/src/point_store.dart';
import 'package:taxi_driver_location/src/sqlite_point_store.dart';

final _start = DateTime.utc(2027, 1, 10, 9);

/// The real SQL against a real file, on every computer that runs the tests (AC-09-j).
void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  sqfliteFfiInit();
  late Directory folder;
  late File file;
  late SqlitePointStore store;

  SqlitePointStore open() =>
      SqlitePointStore(factory: databaseFactoryFfiNoIsolate, path: file.path);

  setUp(() {
    folder = Directory.systemTemp.createTempSync('taxi_queue');
    file = File('${folder.path}/${SqlitePointStore.fileName}');
    store = open();
  });

  tearDown(() async {
    await store.close();
    folder.deleteSync(recursive: true);
  });

  Future<List<int>> seconds([int count = 100]) async => [
    for (final point in await store.oldest(count))
      point.measuredAt.difference(_start).inSeconds,
  ];

  test('a point comes back with every value, and with every gap', () async {
    final whole = LocationPoint(
      measuredAt: _start.add(const Duration(microseconds: 123456)),
      latitude: 33.513807,
      longitude: 36.276528,
      accuracyMetres: 12,
      speedMetresPerSecond: 8.25,
      directionDegrees: 270.5,
      isMock: true,
    );
    final bare = LocationPoint(measuredAt: _start, latitude: 33, longitude: 36);
    await store.add(whole);
    await store.add(bare);

    final [first, second] = await store.oldest(2);
    expect(first.toBody().toJson(), bare.toBody().toJson());
    expect(second.toBody().toJson(), whole.toBody().toJson());
  });

  test('the points come out in the order of their times', () async {
    for (final second in [20, 5, 15, 10]) {
      await store.add(_point(second));
    }
    expect(await seconds(), [5, 10, 15, 20]);
    expect(await seconds(3), [5, 10, 15]);
  });

  test('two points never have the same time', () async {
    await store.add(_point(5));
    await store.add(_point(5, latitude: 34));
    expect(await store.count(), 1);
    expect((await store.oldest(1)).single.latitude, 33.513807);
  });

  test(
    'the points and the words are there after the file was closed',
    () async {
      await store.add(_point(5));
      await store.write(StoredWord.wish, 'on');
      await store.write(StoredWord.wish, 'off');
      await store.close();

      store = open();
      expect(await seconds(), [5]);
      expect(await store.read(StoredWord.wish), 'off');
      expect(await store.read(StoredWord.mode), isNull);
    },
  );

  test(
    'it deletes the points with the given times, and the old ones',
    () async {
      for (var second = 0; second < 600; second++) {
        await store.add(_point(second));
      }
      await store.remove([
        for (var second = 0; second < 500; second++)
          _start.add(Duration(seconds: second)),
      ]);
      expect(await store.count(), 100);
      expect(
        await store.removeBefore(_start.add(const Duration(seconds: 590))),
        90,
      );
      expect(await seconds(), [for (var i = 590; i < 600; i++) i]);
    },
  );

  test('after the points are gone no byte of them is in the folder', () async {
    bool isThere() {
      final wanted = Uint8List(8)..buffer.asByteData().setFloat64(0, 33.513807);
      final pattern = String.fromCharCodes(wanted);
      return folder.listSync().whereType<File>().any(
        (file) =>
            String.fromCharCodes(file.readAsBytesSync()).contains(pattern),
      );
    }

    await store.add(_point(5));
    await store.add(_point(10));
    expect(isThere(), isTrue, reason: 'The search sees what is there');

    await store.remove([
      for (final point in await store.oldest(2)) point.measuredAt,
    ]);
    expect(isThere(), isFalse);

    await store.add(_point(15));
    await store.write(StoredWord.mode, 'inTrip');
    await store.clear();
    expect(isThere(), isFalse);
    expect(await store.count(), 0);
    expect(await store.read(StoredWord.mode), isNull);
  });

  test('what comes during the emptying is in the new file', () async {
    await store.add(_point(5));
    final emptied = store.clear();
    final added = store.add(_point(10));
    await Future.wait([emptied, added]);
    expect(await seconds(), [10]);
  });

  test('a file that cannot be read gives way to a new one', () async {
    file.writeAsStringSync('This is no database at all. ' * 50);
    await store.add(_point(5));
    expect(await seconds(), [5]);
  });

  test(
    'a folder that is not there is a failure, and it goes on later',
    () async {
      folder.deleteSync(recursive: true);
      File(folder.path).writeAsStringSync('no folder');
      await expectLater(store.add(_point(5)), throwsA(isA<Exception>()));

      File(folder.path).deleteSync();
      folder.createSync();
      await store.add(_point(10));
      expect(await seconds(), [10]);
    },
  );
}

LocationPoint _point(int second, {double latitude = 33.513807}) =>
    LocationPoint(
      measuredAt: _start.add(Duration(seconds: second)),
      latitude: latitude,
      longitude: 36.276528,
    );
