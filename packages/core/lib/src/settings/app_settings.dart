import 'package:flutter/foundation.dart';
import 'package:taxi_core/src/app_version.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/settings/map_settings.dart';
import 'package:taxi_core/src/settings/settings.dart';

/// The settings, the flags and the minimum version that hold now. This is the one place where the
/// code of the apps reads them.
final class AppSettings {
  const AppSettings._(this._own, this._config, {this._refused = false});

  /// What holds before the server has ever answered.
  const AppSettings.inside(AppVersion own) : this._(own, null);

  /// What the server answered, or what the phone kept of it.
  const AppSettings.of(AppVersion own, AppConfig config) : this._(own, config);

  /// The oldest version that works, until the server says another one. It equals the default of
  /// `cfg.app.min_version_rider` and `cfg.app.min_version_driver`.
  static const firstVersion = AppVersion(1, 0, 0);

  /// The version of the installed app.
  final AppVersion _own;
  final AppConfig? _config;

  /// Whether the server refused this version without a readable minimum.
  final bool _refused;

  /// The value of a setting. A value that cannot be read gives the one inside the app.
  T of<T extends Object>(Setting<T> setting) {
    final text = _config?.settings[setting.key];
    return (text == null ? null : setting.read(text)) ?? setting.fallback;
  }

  bool isOn(FeatureFlag flag) => _config?.flags[flag.key] ?? flag.fallback;

  /// The oldest version that the server accepts.
  AppVersion get minimumVersion =>
      AppVersion.tryParse(_config?.minimumVersion ?? '') ?? firstVersion;

  /// Whether this app is too old. It compares its own version, so an updated app opens before the
  /// server has answered (C-12).
  bool get isUpdateNeeded => _refused || _own < minimumVersion;

  /// Where the newest version is, when an address is set. Another form than `https` is no address.
  Uri? get downloadAddress =>
      switch (Uri.tryParse(_config?.downloadUrl ?? '')) {
        final uri? when uri.isScheme('https') && uri.host.isNotEmpty => uri,
        _ => null,
      };

  /// Where the map is and how it opens. Null before the first answer, with a copy that the phone kept
  /// from before there was a map, and when the address is refused: then no map is available.
  MapSettings? get map => MapSettings.read(_config?.map, isDebug: kDebugMode);

  /// The same settings after the server refused this version.
  AppSettings refusedBy(ProblemDocument problem) {
    final minimum = AppVersion.tryParse(problem.minimumVersion ?? '');
    return AppSettings._(
      _own,
      AppConfig(
        minimumVersion: '${minimum ?? minimumVersion}',
        updateRequired: true,
        downloadUrl: problem.downloadUrl ?? _config?.downloadUrl,
        settings: _config?.settings ?? const {},
        flags: _config?.flags ?? const {},
        map: _config?.map,
      ),
      refused: minimum == null || !(_own < minimum),
    );
  }

  /// What the phone keeps. Null while there is nothing to keep.
  Map<String, Object?>? toJson() => _config?.toJson();
}
