import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/state/code_flow.dart';

/// The two steps of the sign-in: the number, then the code.
final signInProvider = NotifierProvider<SignInFlow, SentCode?>(SignInFlow.new);

final class SignInFlow extends CodeFlow {
  @override
  Set<String> get ends => const {ErrorCodes.accountBlocked};

  @override
  Future<CodeSent> request(PhoneNumber? phone) => account.requestCode(phone!);

  /// Signs in. The session of the core then opens, and the navigation follows it.
  @override
  Future<void> use(PhoneNumber? phone, String code) =>
      account.verifyCode(phone!, code);
}
