import 'package:clock/clock.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// The code that was sent last. The number lives here and nowhere else, until the sign-in is over.
final class SentCode {
  const SentCode({
    required this.phone,
    required this.endsAt,
    required this.newCodeAt,
    this.attemptsLeft,
    this.hasEnded = false,
  });

  final PhoneNumber phone;
  final DateTime endsAt;

  /// Before this time the server sends no other code.
  final DateTime newCodeAt;

  /// Null until a wrong code was typed.
  final int? attemptsLeft;

  /// Whether the server said that the code has ended, before its time or after it.
  final bool hasEnded;

  SentCode _with({int? attemptsLeft, bool? hasEnded, DateTime? newCodeAt}) =>
      SentCode(
        phone: phone,
        endsAt: endsAt,
        newCodeAt: newCodeAt ?? this.newCodeAt,
        attemptsLeft: attemptsLeft ?? this.attemptsLeft,
        hasEnded: hasEnded ?? this.hasEnded,
      );
}

/// The two steps of the sign-in: the number, then the code. Null while no code was sent.
final signInProvider = NotifierProvider<SignInFlow, SentCode?>(SignInFlow.new);

final class SignInFlow extends Notifier<SentCode?> {
  Account get _account => ref.read(coreProvider).account;

  @override
  SentCode? build() => null;

  Future<void> sendCode(PhoneNumber phone) async {
    try {
      final sent = await _account.requestCode(phone);
      final now = clock.now();
      state = SentCode(
        phone: phone,
        endsAt: now.add(Duration(seconds: sent.codeEndsInSeconds)),
        newCodeAt: now.add(Duration(seconds: sent.newCodeInSeconds)),
      );
    } on Refusal catch (refusal) {
      if (refusal.retryAfter case final wait?) {
        state = state?._with(newCodeAt: clock.now().add(wait));
      }
      rethrow;
    }
  }

  /// Signs in. The session of the core then opens, and the navigation follows it.
  Future<void> verify(String code) async {
    final sent = state;
    if (sent == null) {
      return;
    }
    try {
      await _account.verifyCode(sent.phone, code);
      state = null;
    } on Refusal catch (refusal) {
      switch (refusal.code) {
        case ErrorCodes.codeWrong:
          state = sent._with(attemptsLeft: refusal.problem.attemptsLeft);
        case ErrorCodes.codeExpired:
          state = sent._with(hasEnded: true);
        case ErrorCodes.accountBlocked:
          state = null;
      }
      rethrow;
    }
  }
}
