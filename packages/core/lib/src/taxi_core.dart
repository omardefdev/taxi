import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:package_info_plus/package_info_plus.dart';
import 'package:taxi_core/src/account/account.dart';
import 'package:taxi_core/src/app_kind.dart';
import 'package:taxi_core/src/app_version.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/language/app_language.dart';
import 'package:taxi_core/src/language/language_choice.dart';
import 'package:taxi_core/src/network/api_base.dart';
import 'package:taxi_core/src/server_address.dart';
import 'package:taxi_core/src/session/device_identifier.dart';
import 'package:taxi_core/src/session/session.dart';
import 'package:taxi_core/src/session/session_state.dart';
import 'package:taxi_core/src/settings/app_settings.dart';
import 'package:taxi_core/src/settings/settings_reader.dart';
import 'package:taxi_core/src/store/phone_stores.dart';
import 'package:taxi_core/src/store/stores.dart';

/// Everything below the screens of one app, joined once. A service in the background opens one of its
/// own over the same stores.
final class TaxiCore {
  TaxiCore({
    required this.app,
    required this.version,
    required ServerAddress address,
    required SecureStore secure,
    required PlainStore plain,
    HttpClientAdapter? adapter,
  }) : _stores = Stores(secure, plain) {
    _language = LanguageChoice(_stores);
    _base = ApiBase(
      address: address,
      app: app,
      version: version,
      language: () => _language.current.value.code,
      adapter: adapter,
    );
    client = TaxiClient(_base);
    final device = DeviceIdentifier(_stores);
    _session = Session(_stores, device, _base, client);
    _settings = SettingsReader(version, _stores, client);
    account = Account(app, client, _session, device, _language);
    _base
      ..tokens = _session
      ..onRefusal = (refusal) {
        _session.learnFrom(refusal);
        _settings.learnFrom(refusal);
      };
  }

  /// Joins the core with the stores of the phone, the version of the installed app and the address of
  /// the build, and reads what is stored. The network is not asked. Throws a [ServerAddressProblem]
  /// when the build has no address to speak to.
  static Future<TaxiCore> open(AppKind app) async {
    final address = ServerAddress.ofBuild();
    final installed = (await PackageInfo.fromPlatform()).version;
    final core = TaxiCore(
      app: app,
      version:
          AppVersion.tryParse(installed) ??
          (throw FormatException(
            'The version has no three numbers',
            installed,
          )),
      address: address,
      secure: const PhoneSecureStore(),
      plain: PhonePlainStore(),
    );
    await core.load();
    return core;
  }

  final AppKind app;

  /// The version of the installed app.
  final AppVersion version;

  /// The interface of the server.
  late final TaxiClient client;

  /// The sign-in, the profile and the language of the account.
  late final Account account;

  final Stores _stores;
  late final ApiBase _base;
  late final Session _session;
  late final SettingsReader _settings;
  late final LanguageChoice _language;
  final _isWelcomed = ValueNotifier(false);

  /// Whether somebody is signed in.
  ValueListenable<SessionState> get session => _session.state;

  /// The settings and flags that hold now.
  ValueListenable<AppSettings> get settings => _settings.current;

  /// The language of the app.
  ValueListenable<AppLanguage> get language => _language.current;

  /// Whether the first screen of the rider app was passed on this phone.
  ValueListenable<bool> get isWelcomed => _isWelcomed;

  /// Reads both stores. It does not wait for the network, and it never fails.
  Future<void> load() async {
    await Future.wait([
      _language.load(),
      _settings.load(),
      _session.load(),
      _stores
          .read(PlainKey.welcomed)
          .then((stored) => _isWelcomed.value = stored != null),
    ]);
  }

  /// The app is in front of the person: at its start, and each time it comes back.
  void comeToFront() {
    unawaited(_settings.read());
    unawaited(account.sendLanguage());
  }

  Future<void> passWelcome() {
    _isWelcomed.value = true;
    return _stores.write(PlainKey.welcomed, 'yes');
  }

  /// Back from the screen of a blocked account to the sign-in.
  void leaveBlockedAccount() => _session.leaveBlockedAccount();

  void close() {
    _settings.close();
    _session.close();
    _language.close();
    _isWelcomed.dispose();
    _base.close();
  }
}
