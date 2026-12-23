import 'dart:io';
import 'dart:typed_data';

import 'package:clock/clock.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:sqflite_common_ffi/sqflite_ffi.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';
import 'package:taxi_driver_location/testing.dart';

/// A whole session with the real file of the queue: it holds the points while they wait, and nothing
/// of them after the sign-out (AC-09-q).
void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  sqfliteFfiInit();

  test('the file of the queue is empty after the sign-out', () async {
    final folder = Directory.systemTemp.createTempSync('taxi_session');
    addTearDown(() => folder.deleteSync(recursive: true));
    final phone = PlayedPhone(AppKind.driver);
    final source = PlayedLocationSource();
    final store = SqlitePointStore(
      factory: databaseFactoryFfiNoIsolate,
      path: '${folder.path}/${SqlitePointStore.fileName}',
    );
    final log = LinesOfLog();
    var now = DateTime.utc(2027, 1, 10, 9);

    /// Whether the latitude is in a file of the folder, as SQLite writes it.
    bool isInFile() {
      final wanted = Uint8List(8)
        ..buffer.asByteData().setFloat64(0, source.latitude);
      final pattern = String.fromCharCodes(wanted);
      return folder.listSync().whereType<File>().any(
        (file) =>
            String.fromCharCodes(file.readAsBytesSync()).contains(pattern),
      );
    }

    Future<void> session() async {
      final core = await phone.start();
      final sending = LocationSending(
        core: core,
        source: source,
        store: store,
        notice: () => const LocationNotice(title: 'Title', text: 'Text'),
      );
      core.comeToFront();
      final number = PhoneNumber.tryParse('0944123456', prefix: '+9639')!;
      await core.account.requestCode(number);
      await core.account.verifyCode(number, PlayedServer.rightCode);
      await sending.setMode(SendingMode.inTrip);
      await sending.switchOn();
      expect(sending.status.value.state, isA<SendingOn>());

      phone.hasNetwork = false;
      for (var i = 0; i < 6; i++) {
        now = now.add(const Duration(seconds: 5));
        source.measureNow();
        await pumpEventQueue();
      }
      expect(await store.count(), 6);
      expect(isInFile(), isTrue, reason: 'The search sees what is there');

      await core.account.signOut();
      await pumpEventQueue();
      expect(core.session.value, isA<SignedOut>());
      expect(await store.count(), 0);
      expect(isInFile(), isFalse);

      sending.close();
      await store.close();
      core.close();
    }

    await log.during(() => withClock(Clock(() => now), session));
    log.stop();
    expect(log.lines, isNotEmpty);
    for (final part in ['${source.latitude}', '${source.longitude}']) {
      expect(log.lines.join('\n'), isNot(contains(part.substring(0, 6))));
    }
  });
}
