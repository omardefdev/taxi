import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// The two steps of the deletion of an account. It goes with the screen, and the number with it.
final deletionProvider = NotifierProvider.autoDispose<DeletionFlow, SentCode?>(
  DeletionFlow.new,
);

final class DeletionFlow extends CodeFlow {
  /// The server uses the right code up before it says that a trip is open.
  @override
  Set<String> get ends => const {
    ErrorCodes.openTripExists,
    ErrorCodes.accountBlocked,
  };

  @override
  Future<CodeSent> request(PhoneNumber? phone) =>
      account.requestDeletionCode(phone: phone);

  /// Deletes the account. The session of the core then ends, and the navigation follows it.
  @override
  Future<void> use(PhoneNumber? phone, String code) =>
      account.deleteAccount(code, phone: phone);
}
