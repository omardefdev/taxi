import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

void main() {
  const blocked = AccountBlocked(title: 't', detail: 'd');
  const registering = OpenSession(isRegistering: true);
  const active = OpenSession(isRegistering: false);
  const all = [
    Places.welcome,
    Places.signIn,
    Places.code,
    Places.registration,
    Places.blocked,
    Places.update,
    Places.home,
    '/home/trips',
  ];

  Set<String> reached(
    SessionState session, {
    bool isUpdateNeeded = false,
    bool isWelcomeOpen = false,
    bool hasRegistration = true,
    bool isCodeSent = false,
  }) => {
    for (final wanted in all)
      Places.of(
        wanted,
        isUpdateNeeded: isUpdateNeeded,
        session: session,
        isWelcomeOpen: isWelcomeOpen,
        hasRegistration: hasRegistration,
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
    expect(reached(blocked), {Places.blocked});
    expect(reached(registering), {Places.registration});
    expect(reached(active, isCodeSent: true), {Places.home, '/home/trips'});
  });

  test('an app without a registration never goes there', () {
    expect(reached(registering, hasRegistration: false), {
      Places.home,
      '/home/trips',
    });
  });

  test('an old app reaches the update only', () {
    for (final session in [const SignedOut(), blocked, registering, active]) {
      expect(reached(session, isUpdateNeeded: true, isWelcomeOpen: true), {
        Places.update,
      });
    }
  });

  test('every place stays where it leads to', () {
    for (final wanted in all) {
      final place = Places.of(
        wanted,
        isUpdateNeeded: false,
        session: active,
        isWelcomeOpen: false,
        hasRegistration: true,
        isCodeSent: false,
      );
      expect(
        Places.of(
          place,
          isUpdateNeeded: false,
          session: active,
          isWelcomeOpen: false,
          hasRegistration: true,
          isCodeSent: false,
        ),
        place,
      );
    }
  });
}
