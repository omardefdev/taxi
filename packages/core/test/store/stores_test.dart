import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/testing.dart';

void main() {
  test(
    'a store that fails is an empty store, and one line of the log',
    () async {
      final log = LinesOfLog();
      addTearDown(log.stop);
      final stores = Stores(
        MemorySecureStore()..isBroken = true,
        MemoryPlainStore()..isBroken = true,
      );

      expect(await stores.readSecret(SecretKey.tokens), isNull);
      expect(await stores.read(PlainKey.language), isNull);
      await stores.writeSecret(SecretKey.tokens, 'secret-value');
      await stores.write(PlainKey.language, null);

      expect(log.lines, [
        'taxi: secureStoreNotReadable',
        'taxi: plainStoreNotReadable',
        'taxi: secureStoreNotWritten',
        'taxi: plainStoreNotWritten',
      ]);
    },
  );

  test('null deletes a value', () async {
    final secure = MemorySecureStore();
    final stores = Stores(secure, MemoryPlainStore());
    await stores.writeSecret(SecretKey.deviceId, 'x');
    expect(secure.values, {SecretKey.deviceId: 'x'});

    await stores.writeSecret(SecretKey.deviceId, null);
    expect(secure.values, isEmpty);
  });

  test('a device identifier is a random UUID that stays', () async {
    final secure = MemorySecureStore();
    final stores = Stores(secure, MemoryPlainStore());
    final first = await DeviceIdentifier(stores).get();

    expect(
      first,
      matches(
        r'^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$',
      ),
    );
    expect(await DeviceIdentifier(stores).get(), first);
    expect(
      await DeviceIdentifier(Stores(MemorySecureStore(), MemoryPlainStore()))
          .get(),
      isNot(first),
    );
  });

  test('a broken store gives one identifier until the app closes', () async {
    final log = LinesOfLog();
    addTearDown(log.stop);
    final device = DeviceIdentifier(
      Stores(MemorySecureStore()..isBroken = true, MemoryPlainStore()),
    );

    expect(await device.get(), await device.get());
  });
}
