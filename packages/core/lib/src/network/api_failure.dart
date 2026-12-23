import 'package:taxi_core/src/client/taxi_client.dart';

/// Why a request brought no result. Nothing else is thrown by the client of the interface.
sealed class ApiFailure implements Exception {
  const ApiFailure();
}

/// No answer came: no connection, or the time was over. The app asks nobody else whether the phone
/// is online.
final class NoAnswer extends ApiFailure {
  const NoAnswer();
}

/// The server refused the request, or failed. The app decides by the [code] and shows the texts of
/// the [problem].
final class Refusal extends ApiFailure {
  const Refusal(this.problem, {this.retryAfter});

  final ProblemDocument problem;

  /// How long to wait before the same request, when the server says it.
  final Duration? retryAfter;

  String get code => problem.code;

  @override
  String toString() => 'Refusal $code';
}

/// An answer that is not what the description says, for example the page of a proxy.
final class UnreadableAnswer extends ApiFailure {
  const UnreadableAnswer(this.status);

  final int status;
}

/// The request needs a session and there is none, so nothing was sent.
final class NotSignedIn extends ApiFailure {
  const NotSignedIn();
}
