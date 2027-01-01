import 'package:clock/clock.dart';
import 'package:taxi_core/taxi_core.dart';

/// A limit of the server that holds the app back. It stays when the rider changes what the app would ask for.
final class HeldBack {
  const HeldBack._(this.refusal, this.until, this.language);

  /// Null when [refusal] names no time.
  static HeldBack? by(Refusal refusal, AppLanguage language) =>
      switch (refusal) {
        Refusal(code: ErrorCodes.rateLimited, :final retryAfter?) => HeldBack._(
          refusal,
          clock.now().add(retryAfter),
          language,
        ),
        _ => null,
      };

  final Refusal refusal;

  /// By the clock of the phone: the server named a length of time.
  final DateTime until;

  /// The language of the words of the server.
  final AppLanguage language;

  Duration get rest => until.difference(clock.now());

  bool get isOver => rest <= Duration.zero;
}
