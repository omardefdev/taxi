import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

void main() {
  const blocked = AccountBlocked(title: 't', detail: 'd');
  const registering = OpenSession(isRegistering: true);
  const active = OpenSession(isRegistering: false);
  // The home of the rider is the main map, and the search, the trip and the addresses stand behind it.
  const behindHome = {
    '/home/trips',
    '/search/destination',
    '/trip',
    '/addresses',
  };
  const all = [
    Places.welcome,
    Places.signIn,
    Places.code,
    Places.registration,
    Places.deletion,
    Places.blocked,
    Places.update,
    Places.home,
    ...behindHome,
  ];

  Set<String> reached(
    SessionState session, {
    bool isUpdateNeeded = false,
    bool isWelcomeOpen = false,
    bool hasRegistration = true,
    bool hasDeletion = true,
    bool isCodeSent = false,
  }) => {
    for (final wanted in all)
      Places.of(
        wanted,
        isUpdateNeeded: isUpdateNeeded,
        session: session,
        isWelcomeOpen: isWelcomeOpen,
        hasRegistration: hasRegistration,
        hasDeletion: hasDeletion,
        isCodeSent: isCodeSent,
      ),
  };

  test('the state decides which places can be reached', () {
    expect(reached(const SignedOut()), {Places.signIn});
    expect(reached(const SignedOut(), isCodeSent: true), {
      Places.signIn,
      Places.code,
    });
    expect(reached(const SignedOut(), isWelcomeOpen: true), {Places.welcome});
    expect(reached(blocked), {Places.blocked, Places.deletion});
    expect(reached(registering), {Places.registration, Places.deletion});
    expect(reached(active, isCodeSent: true), {
      Places.home,
      ...behindHome,
      Places.deletion,
    });
  });

  test('nobody without an account reaches its deletion', () {
    for (final session in const [
      SignedOut(),
      SignedOut(sessionEnded: true),
      SignedOut(accountDeleted: true),
    ]) {
      expect(reached(session), {Places.signIn});
    }
  });

  test('an app without a registration and a deletion never goes there', () {
    Set<String> ofDriver(SessionState session) =>
        reached(session, hasRegistration: false, hasDeletion: false);
    expect(ofDriver(registering), {Places.home, ...behindHome});
    expect(ofDriver(active), {Places.home, ...behindHome});
    expect(ofDriver(blocked), {Places.blocked});
  });

  test('an old app reaches the update only', () {
    for (final session in [const SignedOut(), blocked, registering, active]) {
      expect(reached(session, isUpdateNeeded: true, isWelcomeOpen: true), {
        Places.update,
      });
    }
  });

  test('every place stays where it leads to', () {
    for (final session in [const SignedOut(), blocked, registering, active]) {
      for (final wanted in all) {
        String lead(String place) => Places.of(
          place,
          isUpdateNeeded: false,
          session: session,
          isWelcomeOpen: false,
          hasRegistration: true,
          hasDeletion: true,
          isCodeSent: false,
        );
        expect(lead(lead(wanted)), lead(wanted));
      }
    }
  });
}
