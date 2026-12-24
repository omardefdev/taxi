import 'dart:async';
import 'dart:convert';

import 'package:flutter/foundation.dart';
import 'package:taxi_core/src/app_version.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/log/app_log.dart';
import 'package:taxi_core/src/network/api_failure.dart';
import 'package:taxi_core/src/network/error_codes.dart';
import 'package:taxi_core/src/network/json_reader.dart';
import 'package:taxi_core/src/settings/app_settings.dart';
import 'package:taxi_core/src/settings/map_settings.dart';
import 'package:taxi_core/src/settings/settings.dart';
import 'package:taxi_core/src/store/stores.dart';

/// Reads the settings from the server at the start, again and again, and when the app comes back to
/// the front, and keeps the last answer on the phone (C-12, PLAN-07 section 3.6).
final class SettingsReader {
  SettingsReader(this._own, this._stores, this._client)
    : _current = ValueNotifier(AppSettings.inside(_own));

  final AppVersion _own;
  final Stores _stores;
  final TaxiClient _client;
  final ValueNotifier<AppSettings> _current;
  Future<void>? _reading;
  Timer? _next;
  bool _isClosed = false;

  ValueListenable<AppSettings> get current => _current;

  /// Takes the copy of the last answer.
  Future<void> load() async {
    final stored = await _stores.read(PlainKey.settings);
    if (stored == null) {
      return;
    }
    try {
      _current.value = AppSettings.of(
        _own,
        AppConfig.fromJson(jsonDecode(stored)),
      );
    } on FormatException {
      AppLog.event(AppEvent.plainStoreNotReadable);
    } on JsonMismatch {
      AppLog.event(AppEvent.plainStoreNotReadable);
    }
  }

  /// Asks the server, and once more after `cfg.app.config_refresh_min`. Without an answer everything
  /// stays as it is.
  Future<void> read() =>
      _reading ??= _read().whenComplete(() => _reading = null);

  Future<void> _read() async {
    _next?.cancel();
    try {
      final config = await _client.getAppConfig();
      _reportUnreadable(config);
      await _take(AppSettings.of(_own, config));
    } on ApiFailure {
      // The base has written the line of the request.
    }
    if (!_isClosed) {
      _next = Timer(
        Duration(minutes: _current.value.of(Settings.refreshMinutes)),
        () => unawaited(read()),
      );
    }
  }

  /// What a refusal of any request means for the settings.
  void learnFrom(Refusal refusal) {
    if (refusal.code == ErrorCodes.appUpdateRequired) {
      AppLog.event(AppEvent.updateRequired);
      _take(_current.value.refusedBy(refusal.problem)).ignore();
    }
  }

  void close() {
    _isClosed = true;
    _next?.cancel();
    _current.dispose();
  }

  Future<void> _take(AppSettings settings) async {
    if (_isClosed) {
      return;
    }
    _current.value = settings;
    await _stores.write(PlainKey.settings, jsonEncode(settings.toJson()));
  }

  static void _reportUnreadable(AppConfig config) {
    for (final setting in Settings.all) {
      final text = config.settings[setting.key];
      if (text != null && setting.read(text) == null) {
        AppLog.event(AppEvent.settingNotReadable);
      }
    }
    if (config.map != null &&
        MapSettings.read(config.map, isDebug: kDebugMode) == null) {
      AppLog.event(AppEvent.mapRefused);
    }
  }
}
