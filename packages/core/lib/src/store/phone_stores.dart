import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:taxi_core/src/store/stores.dart';

/// The secure store of the phone: a key of the Android Keystore, or the Keychain of iOS.
final class PhoneSecureStore implements SecureStore {
  const PhoneSecureStore();

  static const _storage = FlutterSecureStorage(
    // A value of the Keychain with "this device" never travels to another phone. The driver app will
    // work while the phone is locked, so the first unlock after a start is enough.
    iOptions: IOSOptions(
      accessibility: KeychainAccessibility.first_unlock_this_device,
    ),
  );

  @override
  Future<String?> read(SecretKey key) => _storage.read(key: key.name);

  @override
  Future<void> write(SecretKey key, String value) =>
      _storage.write(key: key.name, value: value);

  @override
  Future<void> delete(SecretKey key) => _storage.delete(key: key.name);
}

/// The preferences of the phone. This interface of the package has no cache, so a service in the
/// background reads the same values.
final class PhonePlainStore implements PlainStore {
  PhonePlainStore();

  final _preferences = SharedPreferencesAsync();

  @override
  Future<String?> read(PlainKey key) => _preferences.getString(key.name);

  @override
  Future<void> write(PlainKey key, String value) =>
      _preferences.setString(key.name, value);

  @override
  Future<void> delete(PlainKey key) => _preferences.remove(key.name);
}
