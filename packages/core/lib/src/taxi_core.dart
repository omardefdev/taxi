import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:package_info_plus/package_info_plus.dart';
import 'package:taxi_core/src/account/account.dart';
import 'package:taxi_core/src/app_kind.dart';
import 'package:taxi_core/src/app_version.dart';
import 'package:taxi_core/src/client/realtime_events.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/language/app_language.dart';
import 'package:taxi_core/src/language/language_choice.dart';
import 'package:taxi_core/src/network/api_base.dart';
import 'package:taxi_core/src/network/server_time.dart';
import 'package:taxi_core/src/realtime/channel_connector.dart';
import 'package:taxi_core/src/realtime/channel_state.dart';
import 'package:taxi_core/src/realtime/live_value.dart';
import 'package:taxi_core/src/realtime/realtime_channel.dart';
import 'package:taxi_core/src/realtime/realtime_event.dart';
import 'package:taxi_core/src/realtime/signalr_connector.dart';
import 'package:taxi_core/src/server_address.dart';
import 'package:taxi_core/src/session/device_identifier.dart';
import 'package:taxi_core/src/session/session.dart';
import 'package:taxi_core/src/session/session_state.dart';
import 'package:taxi_core/src/settings/app_settings.dart';
import 'package:taxi_core/src/settings/settings.dart';
import 'package:taxi_core/src/settings/settings_reader.dart';
import 'package:taxi_core/src/store/phone_stores.dart';
import 'package:taxi_core/src/store/stores.dart';

/// Everything below the screens of one app, joined once. What works while the app is hidden uses the
/// same one (PLAN-09 section 3.2).
final class TaxiCore {
  TaxiCore({
    required this.app,
    required this.version,
    required ServerAddress address,
    required SecureStore secure,
    required PlainStore plain,
    HttpClientAdapter? adapter,
    ChannelConnector connector = const SignalRConnector(),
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
    _channel = RealtimeChannel(
      address: address.of(switch (app) {
        AppKind.rider => Realtime.riderHub,
        AppKind.driver => Realtime.driverHub,
      }),
      connector: connector,
      tokens: _session,
      askServer: account.readProfile,
    );
    session.addListener(_openOrCloseChannel);
    settings.addListener(_openOrCloseChannel);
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
  late final RealtimeChannel _channel;
  final _isInFront = ValueNotifier(false);
  bool _worksInBackground = false;
  final _isWelcomed = ValueNotifier(false);

  /// Whether somebody is signed in.
  ValueListenable<SessionState> get session => _session.state;

  /// The settings and flags that hold now.
  ValueListenable<AppSettings> get settings => _settings.current;

  /// The language of the app.
  ValueListenable<AppLanguage> get language => _language.current;

  /// The time of the server. A moment that the server named is compared with it, and never with the clock
  /// of the phone alone.
  ValueListenable<ServerTime> get serverTime => _base.serverTime;

  /// What the realtime channel does now.
  ValueListenable<ChannelState> get channel => _channel.state;

  /// The events of the realtime channel. A state that a screen shows is a [live] value, and does not
  /// listen here.
  Stream<RealtimeEvent> get events => _channel.events;

  /// Whether the person sees the app.
  ValueListenable<bool> get isInFront => _isInFront;

  /// Whether something works on while the app is hidden, as the sending of the location does. The
  /// realtime channel then stays open there, and comes back after a loss (PLAN-09 section 3.11).
  // ignore: avoid_setters_without_getters, nobody asks for it
  set worksInBackground(bool value) {
    _worksInBackground = value;
    _openOrCloseChannel();
  }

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

  /// Asks for the settings now, for a person who tries again. Without an answer they stay.
  Future<void> readSettings() => _settings.read();

  /// The app is in front of the person: at its start, and each time it comes back.
  void comeToFront() {
    _isInFront.value = true;
    _openOrCloseChannel();
    if (channel.value == ChannelState.lost) {
      _channel.open();
    }
    unawaited(_settings.read());
    unawaited(account.sendLanguage());
  }

  /// The person sees another app, or none.
  void goToBack() {
    _isInFront.value = false;
    _openOrCloseChannel();
  }

  /// A state of the server that stays current while a screen shows it. The guide has an example.
  ///
  /// [read] asks the server. [sequenceOf] is the version of the record in an answer. [change] says
  /// what an event means for the state that is shown.
  LiveValue<T> live<T extends Object>({
    required Future<T> Function() read,
    required int Function(T value) sequenceOf,
    required LiveChange<T> Function(T value, RealtimeEvent event) change,
  }) => LiveValue(
    channel: channel,
    events: events,
    interval: () => Duration(seconds: settings.value.of(Settings.pollSeconds)),
    read: read,
    sequenceOf: sequenceOf,
    change: change,
  );

  Future<void> passWelcome() {
    _isWelcomed.value = true;
    return _stores.write(PlainKey.welcomed, 'yes');
  }

  /// Back from the screen of a blocked account to the sign-in.
  void leaveBlockedAccount() => _session.leaveBlockedAccount();

  void close() {
    session.removeListener(_openOrCloseChannel);
    settings.removeListener(_openOrCloseChannel);
    _channel.dispose();
    _settings.close();
    _session.close();
    _language.close();
    _isWelcomed.dispose();
    _isInFront.dispose();
    _base.close();
  }

  /// The channel is open while the app is in front or works in the background, the account is active,
  /// and no update is required.
  void _openOrCloseChannel() {
    final isWanted = switch (session.value) {
      OpenSession(:final isRegistering) =>
        (_isInFront.value || _worksInBackground) &&
            !isRegistering &&
            !settings.value.isUpdateNeeded,
      _ => false,
    };
    if (!isWanted) {
      _channel.close();
    } else if (channel.value == ChannelState.closed) {
      _channel.open();
    }
  }
}
