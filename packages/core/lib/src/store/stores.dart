import 'package:taxi_core/src/log/app_log.dart';

/// Everything that the apps keep in the secure store of the phone (PLAN-07 section 3.12).
enum SecretKey { tokens, deviceId }

/// Everything that the apps keep outside the secure store. None of it says who the person is.
enum PlainKey {
  accountState,
  language,

  /// Whether the account does not know the language yet that somebody chose on this phone.
  languageNotSent,
  welcomed,
  settings,
}

/// The secure store of the phone. A test replaces it.
abstract interface class SecureStore {
  Future<String?> read(SecretKey key);
  Future<void> write(SecretKey key, String value);
  Future<void> delete(SecretKey key);
}

/// The store for everything else. A test replaces it.
abstract interface class PlainStore {
  Future<String?> read(PlainKey key);
  Future<void> write(PlainKey key, String value);
  Future<void> delete(PlainKey key);
}

/// Both stores, as the code uses them. What cannot be read is not there, and what cannot be written
/// is lost at the next start. Neither ever stops the app.
final class Stores {
  const Stores(this._secure, this._plain);

  final SecureStore _secure;
  final PlainStore _plain;

  Future<String?> readSecret(SecretKey key) =>
      _try(() => _secure.read(key), AppEvent.secureStoreNotReadable);

  /// Writes the value, or deletes it when it is null.
  Future<void> writeSecret(SecretKey key, String? value) => _try(
    () => value == null ? _secure.delete(key) : _secure.write(key, value),
    AppEvent.secureStoreNotWritten,
  );

  Future<String?> read(PlainKey key) =>
      _try(() => _plain.read(key), AppEvent.plainStoreNotReadable);

  /// Writes the value, or deletes it when it is null.
  Future<void> write(PlainKey key, String? value) => _try(
    () => value == null ? _plain.delete(key) : _plain.write(key, value),
    AppEvent.plainStoreNotWritten,
  );

  static Future<T?> _try<T>(
    Future<T?> Function() action,
    AppEvent event,
  ) async {
    try {
      return await action();
      // A plugin fails with an exception or with an error, and both mean the same here.
      // ignore: avoid_catches_without_on_clauses
    } catch (_) {
      AppLog.event(event);
      return null;
    }
  }
}
