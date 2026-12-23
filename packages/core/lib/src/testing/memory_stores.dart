import 'package:taxi_core/src/store/stores.dart';

/// A store that lives as long as the test. It can fail as the one of a phone does.
abstract base class _MemoryStore<K> {
  final Map<K, String> values = {};

  /// Whether every use of the store fails.
  bool isBroken = false;

  /// What is called after a value was written or deleted.
  void Function(K key, String? value)? onWrite;

  Future<String?> read(K key) async {
    _fail();
    return values[key];
  }

  Future<void> write(K key, String value) async {
    _fail();
    values[key] = value;
    onWrite?.call(key, value);
  }

  Future<void> delete(K key) async {
    _fail();
    values.remove(key);
    onWrite?.call(key, null);
  }

  void _fail() {
    if (isBroken) {
      throw StateError('The store of the test is broken');
    }
  }
}

final class MemorySecureStore extends _MemoryStore<SecretKey>
    implements SecureStore {}

final class MemoryPlainStore extends _MemoryStore<PlainKey>
    implements PlainStore {}
