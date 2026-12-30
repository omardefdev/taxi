import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/src/client/realtime_events.dart'
    show ChannelOpened, Realtime;
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

void main() {
  late PlayedPhone phone;
  late LinesOfLog log;

  setUp(() {
    phone = PlayedPhone(AppKind.rider);
    phone.server.name = 'ليلى';
    log = LinesOfLog();
  });

  tearDown(() {
    log.stop();
    // Whatever a test did, no token and no content of an event is ever in the log.
    for (final secret in [...phone.server.allTokens, _secret]) {
      expect(log.lines.join('\n'), isNot(contains(secret)));
    }
  });

  /// The app of somebody who signed in, in front of the person.
  TaxiCore open(FakeAsync time) {
    final core = signIn(time, phone)..comeToFront();
    time.elapse(Duration.zero);
    return core;
  }

  List<ChannelState> statesOf(TaxiCore core) {
    final states = [core.channel.value];
    core.channel.addListener(() => states.add(core.channel.value));
    return states;
  }

  group('the channel is open', () {
    for (final (app, path) in [
      (AppKind.rider, '/hubs/rider'),
      (AppKind.driver, '/hubs/driver'),
    ]) {
      test('at the hub of the ${app.name}, with the token of the session', () {
        inOwnTime((time) {
          phone = PlayedPhone(app)..server.name = 'سامر';
          final core = signIn(time, phone);
          final states = statesOf(core);
          core.comeToFront();
          time.elapse(Duration.zero);

          expect(states, [
            ChannelState.closed,
            ChannelState.connecting,
            ChannelState.connected,
          ]);
          final attempt = phone.channel.attempts.single;
          expect(attempt.address, 'https://api.test$path');
          expect(attempt.accessToken, phone.server.tokens!.access);
          core.close();
          expect(phone.channel.openConnections, 0);
        });
      });
    }

    test('only while the app is in front', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        time.elapse(const Duration(minutes: 5));
        expect(phone.channel.attempts, isEmpty);

        core.comeToFront();
        time.elapse(Duration.zero);
        expect(core.channel.value, ChannelState.connected);

        core.goToBack();
        expect(core.channel.value, ChannelState.closed);
        expect(phone.channel.openConnections, 0);
        time.elapse(const Duration(hours: 1));
        expect(phone.channel.attempts, hasLength(1));

        core.comeToFront();
        time.elapse(Duration.zero);
        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });

    test('only while an active account is signed in', () {
      inOwnTime((time) {
        phone.server.name = null;
        final core = time.wait(phone.start())..comeToFront();
        time.elapse(const Duration(minutes: 1));
        expect(core.channel.value, ChannelState.closed);

        enter(time, core);
        time.elapse(const Duration(minutes: 1));
        expect((core.session.value as OpenSession).isRegistering, isTrue);
        expect(core.channel.value, ChannelState.closed);
        expect(phone.channel.attempts, isEmpty);

        time.wait<void>(core.account.register('ليلى حداد'));
        expect(core.channel.value, ChannelState.closed);
        acceptAll(time, core);
        expect(core.channel.value, ChannelState.connected);

        time.wait<void>(core.account.signOut());
        expect(core.channel.value, ChannelState.closed);
        expect(phone.channel.openConnections, 0);
        time.elapse(const Duration(hours: 1));
        expect(phone.channel.attempts, hasLength(1));
        core.close();
      });
    });

    test('only while no update is required', () {
      inOwnTime((time) {
        final core = open(time);
        phone.server.minimumVersion = '2.0.0';

        time.elapse(const Duration(hours: 1));

        expect(core.settings.value.isUpdateNeeded, isTrue);
        expect(core.channel.value, ChannelState.closed);
        expect(phone.channel.openConnections, 0);

        phone.server.minimumVersion = '1.0.0';
        time.elapse(const Duration(hours: 1));
        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });
  });

  // The sending of the location is such a work (PLAN-09 section 3.11).
  group('while something works in the background', () {
    test('it stays open when the app is hidden, and closes with the work', () {
      inOwnTime((time) {
        final core = open(time)
          ..worksInBackground = true
          ..goToBack();
        time.elapse(const Duration(hours: 1));
        expect(core.channel.value, ChannelState.connected);
        expect(phone.channel.attempts, hasLength(1));

        core.worksInBackground = false;
        expect(core.channel.value, ChannelState.closed);
        expect(phone.channel.openConnections, 0);

        core
          ..worksInBackground = true
          ..comeToFront()
          ..worksInBackground = false;
        time.elapse(Duration.zero);
        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });

    test('it comes back there after a loss, with the same pauses', () {
      inOwnTime((time) {
        final core = open(time)
          ..worksInBackground = true
          ..goToBack();
        phone.hasNetwork = false;
        time.elapse(const Duration(minutes: 10));
        expect(core.channel.value, ChannelState.lost);
        final attempts = phone.channel.attempts;
        expect(attempts.length, greaterThan(20));
        expect(
          attempts.last.at.difference(attempts[attempts.length - 2].at),
          lessThanOrEqualTo(const Duration(seconds: 30)),
        );

        phone.hasNetwork = true;
        time.elapse(const Duration(seconds: 30));
        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });

    test('it closes all the same without a session or with a due update', () {
      inOwnTime((time) {
        final core = open(time)
          ..worksInBackground = true
          ..goToBack();
        phone.server.minimumVersion = '2.0.0';
        time.elapse(const Duration(hours: 1));
        expect(core.channel.value, ChannelState.closed);

        phone.server.minimumVersion = '1.0.0';
        time.elapse(const Duration(hours: 1));
        expect(core.channel.value, ChannelState.connected);

        time.wait<void>(core.account.signOut());
        expect(core.channel.value, ChannelState.closed);
        expect(phone.channel.openConnections, 0);
        core.close();
      });
    });
  });

  group('after a loss', () {
    test('it tries again with pauses that grow up to 30 seconds', () {
      inOwnTime((time) {
        final core = open(time);
        final states = statesOf(core);
        phone.channel
          ..isReachable = false
          ..drop();
        time.elapse(const Duration(minutes: 10));

        final attempts = phone.channel.attempts.skip(1).toList();
        final pauses = [
          for (final (index, attempt) in attempts.indexed.skip(1))
            attempt.at.difference(attempts[index - 1].at),
        ];
        // The pause before the first of these attempts was one second at most.
        for (final (index, pause) in pauses.indexed) {
          final longest = switch (index) {
            0 => const Duration(seconds: 2),
            1 => const Duration(seconds: 4),
            2 => const Duration(seconds: 8),
            3 => const Duration(seconds: 16),
            _ => const Duration(seconds: 30),
          };
          expect(pause, lessThanOrEqualTo(longest));
          expect(pause, greaterThanOrEqualTo(longest ~/ 2));
        }
        // It goes on for as long as the conditions hold, and the phones differ.
        expect(pauses.length, greaterThan(20));
        expect(pauses.skip(5).toSet().length, greaterThan(1));
        // The person sees one loss, and not every attempt.
        expect(states, [ChannelState.connected, ChannelState.lost]);

        phone.channel.isReachable = true;
        time.elapse(const Duration(seconds: 30));
        expect(states.last, ChannelState.connected);
        core.close();
      });
    });

    test('a connection that lasted makes the pauses short again', () {
      inOwnTime((time) {
        final core = open(time);
        void loseAndCount(int attempts) {
          final before = phone.channel.attempts.length;
          phone.channel.drop();
          time.elapse(const Duration(seconds: 1));
          expect(phone.channel.attempts.length - before, attempts);
        }

        // Each connection ends at once, so the pauses grow.
        loseAndCount(1);
        loseAndCount(0);
        time.elapse(const Duration(seconds: 1));
        loseAndCount(0);
        time.elapse(const Duration(minutes: 1));

        loseAndCount(1);
        core.close();
      });
    });

    test('after the server was away, the next loss does not wait long', () {
      inOwnTime((time) {
        final core = open(time);
        phone.channel
          ..isReachable = false
          ..drop();
        time.elapse(const Duration(minutes: 5));
        phone.channel.isReachable = true;
        time.elapse(const Duration(seconds: 30));
        expect(core.channel.value, ChannelState.connected);
        time.elapse(Realtime.signOfLife);

        // For example the driver signs in on another phone.
        phone.channel.drop();
        time.elapse(const Duration(seconds: 1));

        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });

    test('it tries at once when the app comes to the front', () {
      inOwnTime((time) {
        final core = open(time);
        phone.channel
          ..isReachable = false
          ..drop();
        time.elapse(const Duration(minutes: 5));
        phone.channel.isReachable = true;
        final before = phone.channel.attempts.length;

        core.comeToFront();
        time.elapse(Duration.zero);

        expect(phone.channel.attempts, hasLength(before + 1));
        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });

    test('an attempt without an end is given up, and closes when it ends', () {
      inOwnTime((time) {
        phone.channel.delay = const Duration(minutes: 1);
        final core = signIn(time, phone);
        final states = statesOf(core);
        core.comeToFront();
        time.elapse(const Duration(seconds: 9));
        expect(states.last, ChannelState.connecting);
        time.elapse(const Duration(seconds: 1));
        expect(states.last, ChannelState.lost);

        phone.channel.delay = Duration.zero;
        time.elapse(const Duration(seconds: 1));
        expect(states.last, ChannelState.connected);
        time.elapse(const Duration(minutes: 2));
        expect(phone.channel.openConnections, 1);
        core.close();
      });
    });

    test(
      'a connection that never opens is given up, and one that closes too',
      () {
        inOwnTime((time) {
          phone.channel.joinsAtOnce = false;
          final core = open(time);
          final states = statesOf(core);

          time.elapse(
            RealtimeChannel.connectLimit - const Duration(seconds: 1),
          );
          expect(phone.channel.openConnections, 1);
          time.elapse(const Duration(seconds: 1));
          expect(phone.channel.openConnections, 0);
          expect(states, [ChannelState.connecting, ChannelState.lost]);

          // The next one closes before it opened, as at a server whose store went away.
          time.elapse(const Duration(seconds: 2));
          expect(phone.channel.openConnections, 1);
          phone.channel
            ..drop()
            ..joinsAtOnce = true;
          time.elapse(const Duration(seconds: 5));
          expect(states.last, ChannelState.connected);
          expect(phone.channel.openConnections, 1);
          core.close();
          expect(phone.channel.openConnections, 0);
        });
      },
    );

    test('nothing opens after the app went to the back', () {
      inOwnTime((time) {
        phone.channel.delay = const Duration(seconds: 5);
        final core = signIn(time, phone)..comeToFront();
        time.elapse(const Duration(seconds: 1));

        core.goToBack();
        time.elapse(const Duration(minutes: 1));

        expect(core.channel.value, ChannelState.closed);
        expect(phone.channel.attempts, hasLength(1));
        expect(phone.channel.openConnections, 0);
        core.close();
      });
    });
  });

  group('after a refusal', () {
    test('an old access token is renewed once, and it connects', () {
      inOwnTime((time) {
        final core = signIn(time, phone);
        final old = phone.server.tokens!.access;
        phone.server.expireAccess();
        final states = statesOf(core);

        core.comeToFront();
        time.elapse(Duration.zero);

        expect(phone.server.of(Operations.refreshTokens), hasLength(1));
        expect(phone.channel.attempts.map((attempt) => attempt.accessToken), [
          old,
          phone.server.tokens!.access,
        ]);
        expect(states, [
          ChannelState.closed,
          ChannelState.connecting,
          ChannelState.connected,
        ]);
        core.close();
      });
    });

    test('and it is renewed again when the next one is old', () {
      inOwnTime((time) {
        final core = open(time);
        for (var time_ = 0; time_ < 3; time_++) {
          phone.server.expireAccess();
          phone.channel.drop();
          time.elapse(const Duration(seconds: 31));
          expect(core.channel.value, ChannelState.connected);
        }
        expect(phone.server.of(Operations.refreshTokens), hasLength(3));
        core.close();
      });
    });

    test('without an answer to the renewal it goes on trying', () {
      inOwnTime((time) {
        final core = open(time);
        // Whenever the network comes back, also right after an attempt.
        for (var milliseconds = 0; milliseconds < 5000; milliseconds += 250) {
          phone.server
            ..expireAccess()
            ..isOnline = false;
          phone.channel.drop();
          time.elapse(Duration(minutes: 2, milliseconds: milliseconds));
          expect(core.channel.value, ChannelState.lost);

          phone.server.isOnline = true;
          time.elapse(const Duration(seconds: 31));
          expect(core.channel.value, ChannelState.connected);
          time.elapse(const Duration(seconds: 31));
        }
        expect(phone.server.of(Operations.getRiderProfile), isEmpty);
        core.close();
      });
    });

    test('a new token that is refused too is not renewed again', () {
      inOwnTime((time) {
        phone.channel.refuseWith = 401;
        final core = open(time);
        time.elapse(const Duration(hours: 1));

        expect(phone.channel.attempts, hasLength(2));
        expect(phone.server.of(Operations.refreshTokens), hasLength(1));
        expect(phone.server.of(Operations.getRiderProfile), hasLength(1));
        expect(core.channel.value, ChannelState.lost);
        core.close();
      });
    });

    test('a session that has ended ends the channel too', () {
      inOwnTime((time) {
        final core = open(time);
        phone.server.endSession();
        phone.channel.drop();
        time.elapse(const Duration(seconds: 1));

        expect((core.session.value as SignedOut).sessionEnded, isTrue);
        expect(core.channel.value, ChannelState.closed);
        final attempts = phone.channel.attempts.length;
        time.elapse(const Duration(hours: 1));
        expect(phone.channel.attempts, hasLength(attempts));
        core.close();
      });
    });

    test('a blocked account is learned through REST', () {
      inOwnTime((time) {
        final core = open(time);
        phone.server.isBlocked = true;
        phone.channel.drop();
        time.elapse(const Duration(seconds: 1));

        expect(core.session.value, isA<AccountBlocked>());
        expect(core.channel.value, ChannelState.closed);
        core.close();
      });
    });

    test('a refusal that REST does not know waits for the session', () {
      inOwnTime((time) {
        phone.channel.refuseWith = 403;
        final core = open(time);
        expect(core.channel.value, ChannelState.lost);
        expect(phone.server.of(Operations.getRiderProfile), hasLength(1));
        time.elapse(const Duration(hours: 1));
        expect(phone.channel.attempts, hasLength(1));

        phone.channel.refuseWith = null;
        time.wait<void>(core.account.signOut());
        enter(time, core);
        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });

    test('REST without an answer decides nothing', () {
      inOwnTime((time) {
        final core = open(time);
        phone.channel
          ..refuseWith = 403
          ..drop();
        phone.server.isOnline = false;
        time.elapse(const Duration(minutes: 5));
        expect(phone.channel.attempts.length, greaterThan(5));

        phone.channel.refuseWith = null;
        time.elapse(const Duration(seconds: 40));
        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });

    test('an answer of something before the server is a loss', () {
      inOwnTime((time) {
        phone.channel.refuseWith = 502;
        final core = open(time);
        expect(core.channel.value, ChannelState.lost);
        expect(phone.server.of(Operations.getRiderProfile), isEmpty);

        phone.channel.refuseWith = null;
        time.elapse(const Duration(seconds: 1));
        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });
  });

  group('an event', () {
    test('comes with its type, in the order of the server', () {
      inOwnTime((time) {
        final core = open(time);
        final events = <RealtimeEvent>[];
        core.events.listen(events.add);

        phone.channel
          ..send({'note': 'first'}, sequence: 7, tripId: 'trip')
          ..send({'note': 'second', 'ofALaterVersion': 1}, sequence: 8);
        time.elapse(Duration.zero);

        expect(events.map(_noteOf), ['first', 'second']);
        expect(events.first.tripId, 'trip');
        expect(events.map((event) => event.sequence), [7, 8]);
        expect(events.first.occurredAt, DateTime.utc(2027, 1, 10, 9));
        core.close();
      });
    });

    test('that comes twice is passed once, also after a reconnection', () {
      inOwnTime((time) {
        final core = open(time);
        final events = <RealtimeEvent>[];
        core.events.listen(events.add);

        final message = phone.channel.send({'note': 'once'});
        phone.channel
          ..sendMessage(message)
          ..drop();
        time.elapse(const Duration(seconds: 1));
        phone.channel.sendMessage(message);
        time.elapse(Duration.zero);

        expect(events.map(_noteOf), ['once']);
        expect(log.lines, contains('taxi: event ChannelTested repeated'));
        core.close();
      });
    });

    test('that this version does not know is dropped', () {
      inOwnTime((time) {
        final core = open(time);
        final events = <RealtimeEvent>[];
        core.events.listen(events.add);

        phone.channel
          ..send({'note': _secret}, type: 'OfALaterVersion')
          ..send({'note': _secret}, version: 2)
          ..send({'note': _secret}, type: 'taxi: $_secret')
          ..send({'other': _secret})
          ..sendMessage(null)
          ..sendMessage({'eventId': _secret, 'type': _secret})
          ..send({'note': 'known'});
        time.elapse(Duration.zero);

        expect(events.map(_noteOf), ['known']);
        expect(log.lines.where((line) => line.contains('event')), [
          'taxi: event OfALaterVersion unknown',
          'taxi: event ChannelTested unknown',
          'taxi: event unknown',
          'taxi: event ChannelTested notReadable',
          'taxi: event notReadable',
          'taxi: event notReadable',
          'taxi: event ChannelTested taken',
        ]);
        expect(core.channel.value, ChannelState.connected);
        core.close();
      });
    });

    test('comes after the state, however early it is', () {
      inOwnTime((time) {
        phone.channel.early.add(phone.channel.messageOf({'note': 'early'}));
        final core = signIn(time, phone);
        final seen = <ChannelState>[];
        core.events.listen((_) => seen.add(core.channel.value));

        core.comeToFront();
        time.elapse(Duration.zero);

        expect(seen, [ChannelState.connected]);
        core.close();
      });
    });

    test(
      'comes to a connection that its server has opened, and to no other',
      () {
        inOwnTime((time) {
          phone.channel.joinsAtOnce = false;
          final core = signIn(time, phone);
          final states = statesOf(core);
          final events = <Object>[];
          core.events.listen((event) => events.add(event.data));

          core.comeToFront();
          time.elapse(const Duration(seconds: 5));
          // The server has answered, and the connection has not joined yet.
          expect(phone.channel.openConnections, 1);
          phone.channel.send({'note': 'before'});
          expect(states.last, ChannelState.connecting);

          phone.channel.join();
          time.elapse(Duration.zero);
          expect(states.last, ChannelState.connected);
          // The app never sees the event of the opening.
          expect(events, [
            isA<ChannelTested>().having((it) => it.note, 'note', 'before'),
          ]);
          expect(
            Realtime.events[('ChannelOpened', 1)]!(<String, Object?>{}, ''),
            isA<ChannelOpened>(),
          );
          core.close();
        });
      },
    );

    test('is not remembered for ever', () {
      inOwnTime((time) {
        final core = open(time);
        final events = <RealtimeEvent>[];
        core.events.listen(events.add);

        final first = phone.channel.send({'note': 'first'});
        for (var sent = 0; sent < RealtimeChannel.remembered; sent++) {
          phone.channel.send({'note': 'next'});
        }
        phone.channel.sendMessage(first);
        time.elapse(Duration.zero);

        expect(events, hasLength(RealtimeChannel.remembered + 2));
        core.close();
      });
    });
  });

  test('the log says what the channel did', () {
    inOwnTime((time) {
      final core = open(time);
      phone.channel
        ..send({'note': _secret})
        ..drop();
      time.elapse(const Duration(seconds: 1));

      expect(
        log.lines.where((line) => RegExp('channel|event').hasMatch(line)),
        [
          'taxi: channelConnected',
          'taxi: event ChannelTested taken',
          'taxi: channelLost',
          'taxi: channelConnected',
        ],
      );
      core.close();
    });
  });
}

const _secret = 'x7PrivateContent';

String _noteOf(RealtimeEvent event) => (event.data as ChannelTested).note;
