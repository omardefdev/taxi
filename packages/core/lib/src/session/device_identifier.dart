import 'dart:math';

import 'package:taxi_core/src/store/stores.dart';

/// What the app calls itself on this phone: a random UUID that it creates once and keeps while it is
/// installed (conventions, section 1). It stays when a session ends, and goes with a deleted account.
final class DeviceIdentifier {
  DeviceIdentifier(this._stores);

  final Stores _stores;
  Future<String>? _value;

  Future<String> get() => _value ??= _readOrCreate();

  /// After the deletion of an account the phone gets another name, so that nothing connects the next
  /// account with it.
  Future<void> forget() {
    _value = null;
    return _stores.writeSecret(SecretKey.deviceId, null);
  }

  Future<String> _readOrCreate() async {
    final stored = await _stores.readSecret(SecretKey.deviceId);
    if (stored != null && _form.hasMatch(stored)) {
      return stored;
    }
    final created = _create();
    await _stores.writeSecret(SecretKey.deviceId, created);
    return created;
  }

  static final _form = RegExp(
    r'^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$',
  );

  /// A UUID of version 4 (RFC 9562).
  static String _create() {
    final random = Random.secure();
    final bytes = [for (var i = 0; i < 16; i++) random.nextInt(256)];
    bytes[6] = bytes[6] & 0x0f | 0x40;
    bytes[8] = bytes[8] & 0x3f | 0x80;
    final digits = [
      for (final byte in bytes) byte.toRadixString(16).padLeft(2, '0'),
    ].join();
    return [
      digits.substring(0, 8),
      digits.substring(8, 12),
      digits.substring(12, 16),
      digits.substring(16, 20),
      digits.substring(20),
    ].join('-');
  }
}
