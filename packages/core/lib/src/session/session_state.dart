import 'package:taxi_core/src/client/taxi_client.dart';

/// Whether somebody is signed in on this phone. The navigation of both apps follows it.
sealed class SessionState {
  const SessionState();
}

/// Nobody is signed in.
final class SignedOut extends SessionState {
  const SignedOut({this.sessionEnded = false, this.accountDeleted = false});

  /// Whether the server ended the session, and not the person. The sign-in then says so.
  final bool sessionEnded;

  /// Whether the person deleted the account just now. The sign-in then says so. Nothing keeps it, so
  /// the next start says nothing.
  final bool accountDeleted;
}

/// Somebody is signed in.
final class OpenSession extends SessionState {
  const OpenSession({required this.isRegistering});

  /// Of a value that this version does not know, the server refuses what is not allowed.
  OpenSession.of(AccountState state)
    : isRegistering = state == AccountState.registering;

  /// Whether the rider still has to finish the registration.
  final bool isRegistering;
}

/// The account may not use the service. The session is over, and these are the words of the server.
final class AccountBlocked extends SessionState {
  const AccountBlocked({required this.title, required this.detail});

  final String title;
  final String detail;
}
