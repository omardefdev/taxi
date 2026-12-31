import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

void main() {
  test('the values inside the app are the defaults of the specification', () {
    final table = {
      for (final row in RegExp(
        r'^\| `(cfg\.[a-z_.]+)` \| ([^|]*) \|',
        multiLine: true,
      ).allMatches(File('../../docs/spec/06-settings.md').readAsStringSync()))
        row.group(1)!: row.group(2)!.trim(),
    };
    String inTable(Object value) => switch (value) {
      '' => 'empty',
      true => 'on',
      false => 'off',
      final String text => '`$text`',
      final other => '$other',
    };

    for (final setting in Settings.all) {
      expect(
        table[setting.key]?.split(',').first,
        inTable(setting.fallback),
        reason: setting.key,
      );
    }
    for (final flag in FeatureFlags.all) {
      expect(table[flag.key], inTable(flag.fallback), reason: flag.key);
    }
    for (final app in AppKind.values) {
      final key = 'cfg.app.min_version_${app.headerValue}';
      expect(table[key], '${AppSettings.firstVersion}', reason: key);
    }
  });

  test('a value outside its form or its limits gives the default', () {
    for (final (setting, right, wrong)
        in <(Setting<Object>, String, List<String>)>[
          (Settings.phonePrefix, '+963', ['', '963', '+9631234', '+1212']),
          (Settings.codeLength, '8', ['', '5', '9', 'six', '6.5']),
          (Settings.refreshMinutes, '5', ['', '4', '1441', '-60']),
          (
            Settings.supportPhone,
            '+963112345678',
            ['0112345678', 'tel:1', '+0'],
          ),
          (Settings.searchMinLetters, '5', ['', '0', '6', 'two']),
          (Settings.inTripSeconds, '15', ['', '1', '16', '5.5']),
          (Settings.idleMovingSeconds, '60', ['', '4', '61']),
          (Settings.idleStandingSeconds, '120', ['', '9', '121']),
          (Settings.batchPoints, '500', ['', '9', '501']),
          (Settings.queueHours, '72', ['', '0', '73']),
        ]) {
      AppSettings settings(String value) => AppSettings.of(
        const AppVersion(1, 0, 0),
        AppConfig(
          minimumVersion: '1.0.0',
          updateRequired: false,
          settings: {setting.key: value},
          flags: const {},
        ),
      );

      for (final value in [
        if (setting != Settings.phonePrefix) right,
        ...wrong,
      ]) {
        final expected = value == right ? right : '${setting.fallback}';
        expect(
          '${settings(value).of(setting)}',
          expected,
          reason: '${setting.key} = $value',
        );
      }
    }
  });

  group('the app reads the settings', () {
    late PlayedPhone phone;

    setUp(() => phone = PlayedPhone(AppKind.rider));

    int readings() => phone.server.of(Operations.getAppConfig).length;

    test('at the start, and then again and again', () {
      inOwnTime((time) {
        final core = time.wait(phone.start());
        expect(core.settings.value.of(Settings.supportPhone), '');
        phone.server.settings
          ..['cfg.app.support_phone'] = '+963112345678'
          ..['cfg.app.config_refresh_min'] = '30'
          ..['cfg.app.of_a_later_version'] = 'x';
        phone.server.flags
          ..['cfg.feature.push'] = false
          ..['cfg.feature.of_a_later_version'] = true;

        core.comeToFront();
        time.elapse(Duration.zero);
        expect(readings(), 1);
        expect(core.settings.value.of(Settings.supportPhone), '+963112345678');
        expect(core.settings.value.isOn(FeatureFlags.push), isFalse);

        phone.server.settings['cfg.app.config_refresh_min'] = '60';
        time.elapse(const Duration(minutes: 29));
        expect(readings(), 1);
        time.elapse(const Duration(minutes: 1));
        expect(readings(), 2);
        time.elapse(const Duration(minutes: 59));
        expect(readings(), 2);
        time.elapse(const Duration(minutes: 1));
        expect(readings(), 3);

        core.close();
        time.elapse(const Duration(days: 1));
        expect(readings(), 3);
      });
    });

    test('when it comes back to the front, and counts from there', () {
      inOwnTime((time) {
        final core = time.wait(phone.start())..comeToFront();
        time.elapse(const Duration(minutes: 40));
        core
          ..comeToFront()
          ..comeToFront();
        time.elapse(Duration.zero);
        expect(readings(), 2);

        time.elapse(const Duration(minutes: 59));
        expect(readings(), 2);
        time.elapse(const Duration(minutes: 1));
        expect(readings(), 3);
        core.close();
      });
    });

    test('and without a connection it has the stored ones', () {
      inOwnTime((time) {
        phone.server.settings['cfg.auth.otp_length'] = '8';
        final first = time.wait(phone.start())..comeToFront();
        time.elapse(Duration.zero);
        first.close();

        phone.server.isOnline = false;
        final core = time.wait(phone.start());
        expect(core.settings.value.of(Settings.codeLength), 8);
        core.comeToFront();
        time.elapse(const Duration(seconds: 10));
        expect(core.settings.value.of(Settings.codeLength), 8);

        // It asks again after the usual time.
        phone.server
          ..isOnline = true
          ..settings['cfg.auth.otp_length'] = '7';
        time.elapse(const Duration(minutes: 60));
        expect(core.settings.value.of(Settings.codeLength), 7);
        core.close();
      });
    });

    test('and a stored copy of another form is none', () {
      inOwnTime((time) {
        final log = LinesOfLog();
        addTearDown(log.stop);
        phone.plain.values[PlainKey.settings] = '{"settings": 4}';

        final core = time.wait(phone.start());
        expect(core.settings.value.of(Settings.codeLength), 6);
        expect(log.lines, ['taxi: plainStoreNotReadable']);
        core.close();
      });
    });
  });

  group('the minimum version', () {
    late PlayedPhone phone;

    setUp(() {
      phone = PlayedPhone(AppKind.driver)..version = const AppVersion(1, 1, 0);
    });

    test('stops an older app, also without a connection', () {
      inOwnTime((time) {
        final core = time.wait(phone.start());
        expect(core.settings.value.isUpdateNeeded, isFalse);

        phone.server
          ..minimumVersion = '1.2.0'
          ..downloadUrl = 'https://taxi.test/app';
        core.comeToFront();
        time.elapse(Duration.zero);
        expect(core.settings.value.isUpdateNeeded, isTrue);
        expect('${core.settings.value.minimumVersion}', '1.2.0');
        expect(
          core.settings.value.downloadAddress,
          Uri.parse('https://taxi.test/app'),
        );
        core.close();

        phone.server.isOnline = false;
        final next = time.wait(phone.start());
        expect(next.settings.value.isUpdateNeeded, isTrue);
        next.close();

        // The updated app opens before the server has answered.
        phone.version = const AppVersion(1, 2, 0);
        final updated = time.wait(phone.start());
        expect(updated.settings.value.isUpdateNeeded, isFalse);
        updated.close();
      });
    });

    test('also comes with the refusal of any request', () {
      inOwnTime((time) {
        final core = time.wait(phone.start());
        phone.server.instead[Operations.requestCode] = (request) =>
            request.refuse(
              ErrorCodes.appUpdateRequired,
              minimumVersion: '1.3.0',
              downloadUrl: 'https://taxi.test/new',
            );
        final number = PhoneNumber.tryParse('0944123456', prefix: '+9639')!;

        expect(
          () => time.wait(core.account.requestCode(number)),
          throwsA(isA<Refusal>()),
        );
        expect(core.settings.value.isUpdateNeeded, isTrue);
        expect('${core.settings.value.minimumVersion}', '1.3.0');
        expect(core.settings.value.downloadAddress?.path, '/new');
        core.close();

        final next = time.wait(phone.start());
        expect(next.settings.value.isUpdateNeeded, isTrue);
        next.close();
      });
    });

    test('never sends to an address of another form', () {
      for (final address in [null, '', 'http://taxi.test', 'market://x']) {
        final settings = AppSettings.of(
          const AppVersion(1, 0, 0),
          AppConfig(
            minimumVersion: '2.0.0',
            updateRequired: true,
            downloadUrl: address,
            settings: const {},
            flags: const {},
          ),
        );
        expect(settings.isUpdateNeeded, isTrue);
        expect(settings.downloadAddress, isNull, reason: '$address');
      }
    });
  });
}
