/// A setting that an app reads: its key in docs/spec/06-settings.md, the value inside the app, and
/// how the text of the server is read.
final class Setting<T extends Object> {
  const Setting(this.key, this.fallback, this._read);

  final String key;

  /// The value before the server has ever answered. A test compares it with the specification.
  final T fallback;

  final T? Function(String text) _read;

  /// Null when the text is no value of this setting.
  T? read(String text) => _read(text);
}

/// Every setting that the apps read. The guide says how one is added.
abstract final class Settings {
  /// How the numbers begin that may sign in.
  static const phonePrefix = Setting('cfg.auth.phone_prefix', '+9639', _prefix);

  /// How many digits a verification code has.
  static const codeLength = Setting('cfg.auth.otp_length', 6, _codeLength);

  /// The minutes until the app asks for its settings again.
  static const refreshMinutes = Setting(
    'cfg.app.config_refresh_min',
    60,
    _refreshMinutes,
  );

  /// The seconds between two readings of a live value while the realtime channel is lost.
  static const pollSeconds = Setting(
    'cfg.app.poll_interval_s',
    5,
    _pollSeconds,
  );

  /// The number behind the help button. Empty hides the button (C-12 BR-9).
  static const supportPhone = Setting('cfg.app.support_phone', '', _phone);

  /// How many letters a text has before the rider app searches for it.
  static const searchMinLetters = Setting(
    'cfg.maps.search_min_chars',
    2,
    _searchMinLetters,
  );

  /// How old the place of the driver may be before the rider app says that the signal is lost.
  static const signalLostSeconds = Setting(
    'cfg.tracking.signal_lost_s',
    30,
    _signalLostSeconds,
  );

  /// The seconds between two points of a driver in a trip. The server sends this one and the next
  /// four only to the driver app.
  static const inTripSeconds = Setting(
    'cfg.tracking.interval_in_trip_s',
    5,
    _inTripSeconds,
  );

  /// The same outside a trip, while the vehicle moves.
  static const idleMovingSeconds = Setting(
    'cfg.tracking.interval_idle_min_s',
    15,
    _idleMovingSeconds,
  );

  /// The same outside a trip, while the vehicle stands.
  static const idleStandingSeconds = Setting(
    'cfg.tracking.interval_idle_max_s',
    30,
    _idleStandingSeconds,
  );

  /// How many points one request brings at most.
  static const batchPoints = Setting(
    'cfg.tracking.batch_max_points',
    100,
    _batchPoints,
  );

  /// The hours for which the phone keeps a point that it could not send.
  static const queueHours = Setting(
    'cfg.tracking.queue_max_h',
    24,
    _queueHours,
  );

  static const List<Setting<Object>> all = [
    phonePrefix,
    codeLength,
    refreshMinutes,
    pollSeconds,
    supportPhone,
    searchMinLetters,
    signalLostSeconds,
    inTripSeconds,
    idleMovingSeconds,
    idleStandingSeconds,
    batchPoints,
    queueHours,
  ];

  // The forms and the limits are those of docs/spec/06-settings.md, section "Limits".
  static String? _prefix(String text) =>
      RegExp(r'^\+963[0-9]{1,3}$').hasMatch(text) ? text : null;

  static int? _codeLength(String text) => _whole(text, from: 6, to: 8);

  static int? _refreshMinutes(String text) => _whole(text, from: 5, to: 1440);

  static int? _pollSeconds(String text) => _whole(text, from: 2, to: 10);

  static String? _phone(String text) =>
      RegExp(r'^(\+[1-9][0-9]{6,14})?$').hasMatch(text) ? text : null;

  static int? _searchMinLetters(String text) => _whole(text, from: 1, to: 5);

  static int? _signalLostSeconds(String text) =>
      _whole(text, from: 10, to: 300);

  static int? _inTripSeconds(String text) => _whole(text, from: 2, to: 15);

  static int? _idleMovingSeconds(String text) => _whole(text, from: 5, to: 60);

  static int? _idleStandingSeconds(String text) =>
      _whole(text, from: 10, to: 120);

  static int? _batchPoints(String text) => _whole(text, from: 10, to: 500);

  static int? _queueHours(String text) => _whole(text, from: 1, to: 72);

  static int? _whole(String text, {required int from, required int to}) =>
      switch (int.tryParse(text)) {
        final int value when value >= from && value <= to => value,
        _ => null,
      };
}

/// A feature that the server switches (C-12). Its requests are refused while the flag is off.
final class FeatureFlag {
  const FeatureFlag(this.key, {required this.fallback});

  final String key;
  final bool fallback;
}

/// Every flag that the apps read.
abstract final class FeatureFlags {
  static const push = FeatureFlag('cfg.feature.push', fallback: true);

  static const all = [push];
}
