import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

/// AC-12-e: the map of the settings, as an app reads it.
void main() {
  MapSettings? read(
    String address, {
    bool isDebug = false,
    double lat = 33.5138,
    double lng = 36.2765,
  }) => MapSettings.read(
    AppMap(
      address: address,
      firstPlace: GeoPoint(lat: lat, lng: lng),
      firstZoom: 11,
    ),
    isDebug: isDebug,
  );

  test('a map leads to the style of a language and to its first view', () {
    for (final address in ['https://example.test/map', 'https://map.test:44']) {
      for (final text in [address, '$address/']) {
        final map = read(text)!;

        expect(map.styleIn(AppLanguage.arabic), '$address/style/taxi-ar');
        expect(map.styleIn(AppLanguage.english), '$address/style/taxi-en');
        expect((map.firstPlace.lat, map.firstPlace.lng), (33.5138, 36.2765));
        expect(map.firstZoom, 11);
      }
    }
  });

  test('only a debug build takes an address without TLS', () {
    expect(read('http://localhost:3200'), isNull);
    expect(
      read('http://localhost:3200', isDebug: true)!.styleIn(AppLanguage.arabic),
      'http://localhost:3200/style/taxi-ar',
    );
  });

  test('an address that is not whole and a place that is none give no map', () {
    for (final isDebug in [true, false]) {
      for (final address in [
        '',
        'map.test',
        '//map.test',
        'https://',
        'ftp://map.test',
        'https://somebody@map.test',
        'https://map.test?key=1',
        'https://map.test#top',
      ]) {
        expect(read(address, isDebug: isDebug), isNull, reason: address);
      }
      expect(read('https://map.test', isDebug: isDebug, lat: 90.1), isNull);
      expect(read('https://map.test', isDebug: isDebug, lng: -180.1), isNull);
    }
  });

  test('two maps that say the same are equal', () {
    final map = read('https://map.test')!;

    expect(read('https://map.test/'), map);
    expect(read('https://map.test/')!.hashCode, map.hashCode);
    expect(read('https://map.test', lat: 33), isNot(map));
    expect(read('https://map.test/2'), isNot(map));
  });

  group('the app', () {
    late PlayedPhone phone;
    late LinesOfLog log;

    setUp(() {
      phone = PlayedPhone(AppKind.rider);
      log = LinesOfLog();
      addTearDown(log.stop);
    });

    test('has the map of the answer, and then of its copy', () {
      inOwnTime((time) {
        final first = time.wait(phone.start());
        expect(first.settings.value.map, isNull);
        first.comeToFront();
        time.elapse(Duration.zero);
        final map = first.settings.value.map!;
        expect(
          map.styleIn(AppLanguage.english),
          'https://map.taxi.test/style/taxi-en',
        );
        first.close();

        phone.server.isOnline = false;
        final next = time.wait(phone.start());
        expect(next.settings.value.map, map);
        next.close();
      });
    });

    test('has none with a copy from before, until the next answer', () {
      inOwnTime((time) {
        phone.plain.values[PlainKey.settings] = jsonEncode({
          'minimumVersion': '1.0.0',
          'updateRequired': false,
          'settings': {'cfg.auth.otp_length': '8'},
          'flags': <String, bool>{},
        });
        final core = time.wait(phone.start());

        // The copy itself is good.
        expect(core.settings.value.of(Settings.codeLength), 8);
        expect(core.settings.value.map, isNull);
        expect(log.lines, isEmpty);

        core.comeToFront();
        time.elapse(Duration.zero);
        expect(core.settings.value.map, isNotNull);
        core.close();
      });
    });

    test('keeps the map when the server refuses its version', () {
      inOwnTime((time) {
        final core = time.wait(phone.start())..comeToFront();
        time.elapse(Duration.zero);
        final map = core.settings.value.map;
        phone.server.instead[Operations.requestCode] = (request) =>
            request.refuse(ErrorCodes.appUpdateRequired);
        final number = PhoneNumber.tryParse('0944123456', prefix: '+9639')!;

        expect(
          () => time.wait(core.account.requestCode(number)),
          throwsA(isA<Refusal>()),
        );
        expect(core.settings.value.isUpdateNeeded, isTrue);
        expect(core.settings.value.map, map);
        core.close();
      });
    });

    test('writes that it refused a map, without its address', () {
      inOwnTime((time) {
        phone.server.map = const AppMap(
          address: 'https://somebody:secret@map.test',
          firstPlace: GeoPoint(lat: 33.5138, lng: 36.2765),
          firstZoom: 11,
        );
        final core = time.wait(phone.start())..comeToFront();
        time.elapse(Duration.zero);

        expect(core.settings.value.map, isNull);
        expect(log.lines, contains('taxi: mapRefused'));
        expect(log.lines.join(), isNot(contains('map.test')));
        core.close();
      });
    });
  });
}
