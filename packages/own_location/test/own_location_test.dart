import 'dart:async';

import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_own_location/taxi_own_location.dart';
import 'package:taxi_own_location/testing.dart';

/// The own location with a played phone (AC-23-l). `testWidgets` moves the time.
void main() {
  late PlayedOwnLocationSource phone;
  late OwnLocation location;
  late List<String> shown;
  StreamSubscription<void>? listening;

  setUp(() {
    phone = PlayedOwnLocationSource();
    location = OwnLocation(phone);
    shown = [];
  });

  // Nothing waits here: what a test began ends in the time of that test.
  tearDown(() {
    listening?.cancel().ignore();
    listening = null;
    location.close().ignore();
    expect(phone.isRunning, isFalse);
    expect(phone.isHeard, isFalse);
  });

  Future<void> listen(WidgetTester tester) async {
    listening = location.states.listen((state) => shown.add(_nameOf(state)));
    await tester.pump();
  }

  /// What has come since the last look.
  Future<List<String>> news(WidgetTester tester) async {
    await tester.pump();
    final news = [...shown];
    shown.clear();
    return news;
  }

  void live(WidgetTester tester, List<AppLifecycleState> states) =>
      states.forEach(tester.binding.handleAppLifecycleStateChanged);

  void hide(WidgetTester tester) => live(tester, const [
    AppLifecycleState.inactive,
    AppLifecycleState.hidden,
    AppLifecycleState.paused,
  ]);

  void comeBack(WidgetTester tester) => live(tester, const [
    AppLifecycleState.hidden,
    AppLifecycleState.inactive,
    AppLifecycleState.resumed,
  ]);

  testWidgets('without a listener the phone hears nothing', (tester) async {
    await tester.pump(const Duration(hours: 1));
    comeBack(tester);
    await tester.pump();

    expect(location.state, isA<OwnLocationUnknown>());
    expect((phone.looks, phone.requests, phone.questions), (0, 0, 0));
    expect(phone.isHeard, isFalse);
  });

  testWidgets('a listener alone asks the person nothing', (tester) async {
    await listen(tester);
    await tester.pump(const Duration(hours: 1));

    expect(await news(tester), ['not allowed']);
    expect((phone.questions, phone.requests), (0, 0));
  });

  testWidgets('a yes brings the locations, and each one is told', (
    tester,
  ) async {
    await listen(tester);
    unawaited(location.ask());
    await tester.pump();
    // The question stands there, and nothing has changed yet.
    expect(await news(tester), ['not allowed']);
    phone.answer(null);

    expect(await news(tester), ['awaited']);
    expect((phone.questions, phone.requests), (1, 1));
    phone
      ..find(33.5, 36.25)
      ..find(33.500001, 36.25, accuracyMetres: 100)
      ..find(33.5, 36.25, accuracyMetres: 100.5)
      ..find(33.5, 36.25, accuracyMetres: null);
    expect(await news(tester), [
      'found 33.5 36.25 precise',
      'found 33.500001 36.25 precise',
      'found 33.5 36.25 about',
      'found 33.5 36.25 about',
    ]);
    expect(phone.requests, 1);
  });

  testWidgets('a no leaves the question open for another time', (tester) async {
    await listen(tester);
    unawaited(location.ask());
    phone.answer(OwnLocationBlock.notAllowed);
    expect(await news(tester), ['not allowed']);

    unawaited(location.ask());
    phone.answer(null);
    expect(await news(tester), ['awaited']);
    expect(phone.questions, 2);
  });

  testWidgets('a no for good leads to the settings of the phone', (
    tester,
  ) async {
    await listen(tester);
    unawaited(location.openSettings());
    unawaited(location.ask());
    phone.answer(OwnLocationBlock.refusedForGood);
    expect(await news(tester), ['not allowed', 'refused']);
    unawaited(location.openSettings());
    expect(phone.openedSettings, [OwnLocationBlock.refusedForGood]);

    // The person comes back without a change, and then with one.
    hide(tester);
    comeBack(tester);
    expect(await news(tester), isEmpty);
    expect(location.state, isA<OwnLocationRefused>());
    hide(tester);
    phone.block = null;
    comeBack(tester);
    expect(await news(tester), ['awaited']);
    // The permission is taken away again: the phone may ask now.
    hide(tester);
    phone.block = OwnLocationBlock.notAllowed;
    comeBack(tester);
    expect(await news(tester), ['not allowed']);
  });

  testWidgets('a question without an answer holds nothing up', (tester) async {
    await listen(tester);
    unawaited(location.ask());
    // The question of the phone takes the focus and gives it back.
    live(tester, const [AppLifecycleState.inactive, AppLifecycleState.resumed]);
    expect(await news(tester), ['not allowed']);
    phone.block = null;
    live(tester, const [AppLifecycleState.inactive, AppLifecycleState.resumed]);

    expect(await news(tester), ['awaited']);
    expect(phone.isRunning, isTrue);
  });

  testWidgets('the switch of the phone is heard on both ways', (tester) async {
    phone.block = null;
    await listen(tester);
    phone.find(33.5, 36.25);
    expect(await news(tester), ['awaited', 'found 33.5 36.25 precise']);

    phone.switchLocation(isOn: false);
    expect(await news(tester), ['switched off']);
    expect(phone.isRunning, isFalse);
    unawaited(location.openSettings());
    expect(phone.openedSettings, [OwnLocationBlock.switchedOff]);

    phone.switchLocation(isOn: true);
    expect(await news(tester), ['awaited']);
    phone.find(33.6, 36.25);
    expect(await news(tester), ['found 33.6 36.25 precise']);
  });

  testWidgets('a hidden app reads nothing, and goes on when it comes back', (
    tester,
  ) async {
    phone.block = null;
    await listen(tester);
    phone.find(33.5, 36.25);
    expect(await news(tester), ['awaited', 'found 33.5 36.25 precise']);
    // The focus alone changes nothing.
    live(tester, const [AppLifecycleState.inactive]);
    expect(phone.isRunning, isTrue);

    hide(tester);
    expect((phone.isRunning, phone.isHeard), (false, false));
    phone.find(33.9, 36.25);
    await tester.pump(OwnLocation.freshFor);
    comeBack(tester);
    // The place of a moment ago stays until a newer one comes.
    expect(await news(tester), isEmpty);
    expect(_nameOf(location.state), 'found 33.5 36.25 precise');
    expect((phone.isRunning, phone.requests), (true, 2));

    hide(tester);
    await tester.pump(const Duration(seconds: 1));
    comeBack(tester);
    expect(await news(tester), ['awaited']);
  });

  testWidgets('the last listener ends it, and the next one begins it', (
    tester,
  ) async {
    phone.block = null;
    await listen(tester);
    final second = location.states.listen((_) {});
    await tester.pump();
    phone.find(33.5, 36.25);
    await tester.pump();
    // Nobody waits for the end of a subscription here: its future does not live in the time of the test.
    listening!.cancel().ignore();
    await tester.pump();
    expect((phone.isRunning, phone.requests), (true, 1));

    second.cancel().ignore();
    await tester.pump();
    expect((phone.isRunning, phone.isHeard), (false, false));
    // A look that began before the end changes nothing.
    phone.block = OwnLocationBlock.switchedOff;
    await tester.pump(const Duration(minutes: 1));
    expect(_nameOf(location.state), 'found 33.5 36.25 precise');

    shown.clear();
    await listen(tester);
    expect(await news(tester), ['switched off']);
  });

  testWidgets('after a failure it asks again, and not at once', (tester) async {
    phone.block = null;
    await listen(tester);
    for (var failures = 1; failures <= 3; failures++) {
      phone.fail();
      await tester.pump();
      expect((phone.isRunning, phone.requests), (false, failures));
      await tester.pump(OwnLocation.pauseAfterFailure);
      expect((phone.isRunning, phone.requests), (true, failures + 1));
    }
    // A failure can also say that somebody switched the location off.
    phone
      ..block = OwnLocationBlock.switchedOff
      ..fail();
    expect(await news(tester), ['awaited', 'switched off']);
    await tester.pump(const Duration(hours: 1));
    expect(phone.requests, 4);
  });

  test('no state has words of its own', () {
    const states = <OwnLocationState>[
      OwnLocationUnknown(),
      OwnLocationNotAllowed(),
      OwnLocationRefused(),
      OwnLocationSwitchedOff(),
      OwnLocationAwaited(),
      OwnLocationFound(GeoPoint(lat: 33.5, lng: 36.25), accuracyMetres: 5),
    ];
    for (final state in states) {
      expect('$state', "Instance of '${state.runtimeType}'");
    }
  });
}

String _nameOf(OwnLocationState state) => switch (state) {
  OwnLocationUnknown() => 'unknown',
  OwnLocationNotAllowed() => 'not allowed',
  OwnLocationRefused() => 'refused',
  OwnLocationSwitchedOff() => 'switched off',
  OwnLocationAwaited() => 'awaited',
  OwnLocationFound(:final place, :final isPrecise) =>
    'found ${place.lat} ${place.lng} ${isPrecise ? 'precise' : 'about'}',
};
