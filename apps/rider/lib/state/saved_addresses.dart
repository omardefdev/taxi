import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The saved addresses of the rider, read from the server each time that a screen begins to show them (PLAN-23
/// section 3.16). The phone stores none.
final savedAddressesProvider =
    AsyncNotifierProvider.autoDispose<SavedAddresses, List<SavedAddressAnswer>>(
      SavedAddresses.new,
    );

final class SavedAddresses extends AsyncNotifier<List<SavedAddressAnswer>> {
  @override
  Future<List<SavedAddressAnswer>> build() async =>
      (await _client.listSavedAddresses()).items;

  TaxiClient get _client => ref.watch(coreProvider).client;

  /// Keeps a new address. A repeat has the same identifier.
  Future<void> save(SaveAddressBody body) => _change((client) async {
    final saved = await client.saveAddress(body);
    // A try of before may have arrived without its answer. The server then keeps what that one said, and the
    // person may have changed it since.
    if (saved.type != body.type ||
        saved.description != (body.description ?? '').trim() ||
        !_isSame(saved.place, body.place)) {
      await client.changeSavedAddress(
        ChangeSavedAddressBody(
          type: body.type,
          place: body.place,
          description: body.description ?? '',
        ),
        id: body.id,
      );
    }
  });

  /// The server keeps six decimals.
  static bool _isSame(GeoPoint one, GeoPoint other) =>
      (one.lat - other.lat).abs() < 1e-6 && (one.lng - other.lng).abs() < 1e-6;

  Future<void> change(String id, ChangeSavedAddressBody body) =>
      _change((client) => client.changeSavedAddress(body, id: id));

  Future<void> delete(String id) => _change((client) async {
    try {
      await client.deleteSavedAddress(id: id);
    } on Refusal catch (refusal) {
      // Another phone of the rider was faster.
      if (refusal.code != ErrorCodes.notFound) {
        rethrow;
      }
    }
  });

  /// After a change the server says what stands there. What was read before stays until then.
  Future<void> _change(Future<void> Function(TaxiClient client) change) async {
    await change(ref.read(coreProvider).client);
    if (ref.mounted) {
      ref.invalidateSelf();
    }
  }
}
