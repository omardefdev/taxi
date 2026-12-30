import 'package:taxi_core/taxi_core.dart';

/// The places of the screens that both apps share. An app adds its own beside them.
abstract final class Places {
  static const welcome = '/welcome';
  static const signIn = '/sign-in';
  static const code = '/sign-in/code';
  static const registration = '/registration';
  static const deletion = '/deletion';
  static const blocked = '/blocked';
  static const update = '/update';
  static const home = '/home';

  /// Where nobody stays who is signed in.
  static const _beforeHome = {
    welcome,
    signIn,
    code,
    registration,
    blocked,
    update,
  };

  /// Where the app goes when somebody wants to be at [wanted]. The state of the app decides, and no
  /// button and no address leads around it.
  static String of(
    String wanted, {
    required bool isUpdateNeeded,
    required SessionState session,
    required bool isWelcomeOpen,
    required bool hasRegistration,
    required bool hasDeletion,
    required bool isCodeSent,
  }) => isUpdateNeeded
      ? update
      : switch (session) {
          // Who may delete the account stands in the server, and the app adds no obstacle.
          AccountBlocked() ||
          OpenSession() when wanted == deletion && hasDeletion => deletion,
          AccountBlocked() => blocked,
          OpenSession(isRegistering: true) when hasRegistration => registration,
          OpenSession() =>
            wanted == deletion || _beforeHome.contains(wanted) ? home : wanted,
          SignedOut() when isWelcomeOpen => welcome,
          SignedOut() => isCodeSent && wanted == code ? code : signIn,
        };
}
