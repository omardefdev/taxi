import 'package:clock/clock.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/src/state/providers.dart';

/// The code that was sent last. The number lives here and nowhere else, until the flow is over.
final class SentCode {
  const SentCode({
    required this.phone,
    required this.endsAt,
    required this.newCodeAt,
    this.attemptsLeft,
    this.hasEnded = false,
  });

  /// Null when the server sent the code to the number of the account.
  final PhoneNumber? phone;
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

/// The two steps of what a person confirms with a code by SMS: the code is sent, then typed. Null
/// while no code was sent.
abstract class CodeFlow extends Notifier<SentCode?> {
  Account get account => ref.read(coreProvider).account;

  /// Asks the server for a code.
  Future<CodeSent> request(PhoneNumber? phone);

  /// Does what the code confirms.
  Future<void> use(PhoneNumber? phone, String code);

  /// The refusals after which there is no code any more, and the flow begins again.
  Set<String> get ends;

  @override
  SentCode? build() => null;

  Future<void> sendCode([PhoneNumber? phone]) async {
    try {
      final sent = await request(phone);
      final now = clock.now();
      _show(
        SentCode(
          phone: phone,
          endsAt: now.add(Duration(seconds: sent.codeEndsInSeconds)),
          newCodeAt: now.add(Duration(seconds: sent.newCodeInSeconds)),
        ),
      );
    } on Refusal catch (refusal) {
      if (refusal.retryAfter case final wait? when ref.mounted) {
        state = state?._with(newCodeAt: clock.now().add(wait));
      }
      rethrow;
    }
  }

  Future<void> verify(String code) async {
    final sent = state;
    if (sent == null) {
      return;
    }
    try {
      await use(sent.phone, code);
      _show(null);
    } on Refusal catch (refusal) {
      switch (refusal.code) {
        case ErrorCodes.codeWrong:
          _show(sent._with(attemptsLeft: refusal.problem.attemptsLeft));
        case ErrorCodes.codeExpired:
          _show(sent._with(hasEnded: true));
        case final code when ends.contains(code):
          _show(null);
      }
      rethrow;
    }
  }

  /// The person may have left the screens of the flow meanwhile.
  void _show(SentCode? sent) {
    if (ref.mounted) {
      state = sent;
    }
  }
}
