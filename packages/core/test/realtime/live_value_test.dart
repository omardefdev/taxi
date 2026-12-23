import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

/// The five rules of a live value (PLAN-08 section 3.9), and N-08.
void main() {
  late PlayedPhone phone;
  late LinesOfLog log;

  setUp(() {
    phone = PlayedPhone(AppKind.rider);
    log = LinesOfLog();
    _write(phone, 1, 'Requested');
  });

  tearDown(() => log.stop());

  TaxiCore open(FakeAsync time) {
    final core = signIn(time, phone)..comeToFront();
    time.elapse(Duration.zero);
    return core;
  }

  int readings() => phone.server.of(Operations.getRiderProfile).length;

  test('1. it reads at its start', () {
    inOwnTime((time) {
      final core = open(time);
      final live = _liveOf(core);
      expect(live.current.value.value, isNull);

      time.elapse(Duration.zero);

      expect(_shown(live), '1 Requested');
      expect(readings(), 1);
      live.close();
      core.close();
    });
  });

  group('2. an event for it', () {
    test('changes it, and nothing is read', () {
      inOwnTime((time) {
        final core = open(time);
        final live = _liveOf(core);
        time.elapse(Duration.zero);

        phone.channel
          ..send({'note': 'Assigned'}, sequence: 2)
          ..send({'note': 'other: Cancelled'}, sequence: 9);
        time.elapse(Duration.zero);

        expect(_shown(live), '2 Assigned');
        time.elapse(const Duration(hours: 1));
        expect(readings(), 1);
        live.close();
        core.close();
      });
    });

    test('makes it read again', () {
      inOwnTime((time) {
        final core = open(time);
        final live = _liveOf(core);
        time.elapse(Duration.zero);

        _write(phone, 3, 'Arrived');
        phone.channel.send({'note': 'read'}, sequence: 3);
        time.elapse(Duration.zero);

        expect(_shown(live), '3 Arrived');
        expect(readings(), 2);
        live.close();
        core.close();
      });
    });

    test('that comes during such a reading is not lost', () {
      inOwnTime((time) {
        final core = open(time);
        final live = _liveOf(core);
        time.elapse(Duration.zero);

        _write(phone, 3, 'Arrived');
        phone.server.delay = const Duration(seconds: 1);
        phone.channel
          ..send({'note': 'read'}, sequence: 3)
          ..send({'note': 'InProgress'}, sequence: 4);
        time.elapse(const Duration(seconds: 1));

        expect(_shown(live), '4 InProgress');
        live.close();
        core.close();
      });
    });
  });

  test('3. while the channel is lost it reads at every interval', () {
    inOwnTime((time) {
      phone.server.settings['cfg.app.poll_interval_s'] = '4';
      final core = open(time);
      final live = _liveOf(core);
      time.elapse(const Duration(minutes: 1));
      expect(readings(), 1);

      phone.channel
        ..isReachable = false
        ..drop();
      // The last reading is long ago, so the first one follows at once.
      time.elapse(Duration.zero);
      expect(readings(), 2);
      time.elapse(const Duration(seconds: 3));
      expect(readings(), 2);
      time.elapse(const Duration(seconds: 1));
      expect(readings(), 3);
      time.elapse(const Duration(seconds: 40));
      expect(readings(), 13);

      core.goToBack();
      time.elapse(const Duration(hours: 1));
      expect(readings(), 13);

      core.comeToFront();
      time.elapse(Duration.zero);
      expect(readings(), 14);
      live.close();
      time.elapse(const Duration(minutes: 1));
      expect(readings(), 14);
      core.close();
    });
  });

  group('4. after a reconnection it reads once before it trusts an event', () {
    test('and an event that came during the reading follows it', () {
      inOwnTime((time) {
        final core = open(time);
        final live = _liveOf(core);
        time.elapse(Duration.zero);
        final seen = <String>[];
        live.current.addListener(() => seen.add(_shown(live)));

        phone.server.delay = const Duration(seconds: 2);
        phone.channel.drop();
        time.elapse(const Duration(seconds: 1));
        expect(core.channel.value, ChannelState.connected);
        _write(phone, 4, 'Arrived');
        phone.channel
          ..send({'note': 'too old'}, sequence: 3)
          ..send({'note': 'InProgress'}, sequence: 5);
        time.elapse(Duration.zero);
        expect(_shown(live), '1 Requested');

        time.elapse(const Duration(seconds: 4));
        expect(seen, ['4 Arrived', '5 InProgress']);
        final afterwards = readings();
        time.elapse(const Duration(hours: 1));
        expect(readings(), afterwards);
        live.close();
        core.close();
      });
    });

    test('and a reading from before the reconnection is not enough', () {
      inOwnTime((time) {
        final core = open(time);
        final live = _liveOf(core);
        time.elapse(Duration.zero);

        // This reading begins without the channel and ends with it.
        phone.server.delay = const Duration(seconds: 6);
        phone.channel
          ..isReachable = false
          ..drop();
        time.elapse(const Duration(seconds: 6));
        phone.channel.isReachable = true;
        core.comeToFront();
        time.elapse(Duration.zero);
        final before = readings();
        time.elapse(const Duration(seconds: 12));

        expect(readings(), before + 1);
        expect(core.channel.value, ChannelState.connected);
        live.close();
        core.close();
      });
    });

    test('and a reading that fails comes again', () {
      inOwnTime((time) {
        final core = open(time);
        final live = _liveOf(core);
        time.elapse(Duration.zero);
        phone.server.isOnline = false;
        phone.channel.drop();
        time.elapse(const Duration(seconds: 4));

        expect(core.channel.value, ChannelState.connected);
        expect(live.current.value.failure, isA<NoAnswer>());
        expect(_shown(live), '1 Requested');

        _write(phone, 2, 'Assigned');
        phone.server.isOnline = true;
        time.elapse(const Duration(seconds: 5));
        expect(live.current.value.failure, isNull);
        expect(_shown(live), '2 Assigned');
        live.close();
        core.close();
      });
    });
  });

  group('5. it never goes back', () {
    test('with an event that is older than its state', () {
      inOwnTime((time) {
        _write(phone, 5, 'InProgress');
        final core = open(time);
        final live = _liveOf(core);
        time.elapse(Duration.zero);

        phone.channel
          ..send({'note': 'Arrived'}, sequence: 4)
          ..send({'note': 'read'}, sequence: 4);
        time.elapse(Duration.zero);

        expect(_shown(live), '5 InProgress');
        expect(readings(), 1);

        // The same version again is no step back: a position changes, and the trip does not.
        phone.channel.send({'note': 'InProgress, near'}, sequence: 5);
        time.elapse(Duration.zero);
        expect(_shown(live), '5 InProgress, near');
        live.close();
        core.close();
      });
    });

    test('with a reading that is older than its state', () {
      inOwnTime((time) {
        final core = open(time);
        final live = _liveOf(core);
        time.elapse(Duration.zero);
        phone.channel.send({'note': 'Assigned'}, sequence: 2);
        time.elapse(Duration.zero);

        phone.channel.send({'note': 'read'}, sequence: 2);
        time.elapse(Duration.zero);

        expect(readings(), 2);
        expect(_shown(live), '2 Assigned');
        live.close();
        core.close();
      });
    });
  });

  for (final (seconds, name) in [(5, 'usual'), (10, 'largest allowed')]) {
    test('N-08: without the channel and with the $name interval, a change '
        'shows within 10 seconds', () {
      inOwnTime((time) {
        phone.server.settings['cfg.app.poll_interval_s'] = '$seconds';
        final core = open(time);
        final live = _liveOf(core);
        time.elapse(const Duration(minutes: 3));
        phone.channel
          ..isReachable = false
          ..drop();

        // Whenever the change happens, between two readings or right after one.
        for (var change = 2; change < 60; change++) {
          _write(phone, change, 'State');
          time.elapse(Duration(seconds: seconds));
          expect(_shown(live), '$change State');
          time.elapse(const Duration(milliseconds: 700));
        }
        live.close();
        core.close();
      });
    });
  }

  test('N-08 also holds when the channel has never connected', () {
    inOwnTime((time) {
      phone.channel
        ..isReachable = false
        ..delay = const Duration(seconds: 10);
      final core = open(time);
      final live = _liveOf(core);
      time.elapse(Duration.zero);

      _write(phone, 2, 'Assigned');
      time.elapse(const Duration(seconds: 10));

      expect(_shown(live), '2 Assigned');
      live.close();
      core.close();
    });
  });
}

/// The played server has no trip yet, so the name of the profile plays one: its version, and its state.
void _write(PlayedPhone phone, int version, String state) =>
    phone.server.name = '$version $state';

typedef _Trip = ({int version, String state});

LiveValue<_Trip> _liveOf(TaxiCore core) => core.live<_Trip>(
  read: () async {
    final [version, ...state] = (await core.client.getRiderProfile()).name!
        .split(' ');
    return (version: int.parse(version), state: state.join(' '));
  },
  sequenceOf: (trip) => trip.version,
  change: (_, event) => switch (event.data) {
    ChannelTested(note: 'read') => const ReadAgain(),
    ChannelTested(:final note) when !note.startsWith('other:') => ChangedTo((
      version: event.sequence,
      state: note,
    )),
    _ => const Unrelated(),
  },
);

String _shown(LiveValue<_Trip> live) {
  final trip = live.current.value.value!;
  return '${trip.version} ${trip.state}';
}
