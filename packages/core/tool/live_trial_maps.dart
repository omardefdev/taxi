import 'dart:convert';
import 'dart:io';
import 'dart:math';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

/// Asks a real server for places, addresses and routes through the code of the apps, beside the real
/// map services (AC-11-t and AC-11-u). `python tools/live_trial.py maps` starts the server and then
/// this file, so nobody has to run it by hand.
///
/// It prints shares and times. No text of a search and no place is in its output.
void main() {
  /// What nothing else has. It must not be in a log.
  const text = 'zmrdh qasr زمردة';
  const lat = 33.517483;
  const lng = 36.291357;

  LiveServer.open();

  test('a rider with the maps', () async {
    final log = LinesOfLog();
    addTearDown(log.stop);
    final core = TaxiCore(
      app: AppKind.rider,
      version: const AppVersion(1, 0, 0),
      address: ServerAddress.read(LiveServer.url, isDebug: true),
      secure: MemorySecureStore(),
      plain: MemoryPlainStore(),
    );
    await core.load();
    addTearDown(core.close);
    final phone = PhoneNumber.tryParse(
      LiveServer.number('0955000707'),
      prefix: Settings.phonePrefix.fallback,
    )!;
    await core.account.requestCode(phone);
    await core.account.verifyCode(phone, await LiveServer.codeFor(phone));
    await finishRegistration(core.account, 'ليلى حداد');
    final client = core.client;

    // A place of the company, before the server reads its table for the first time
    final file = File(
      '${Directory.systemTemp.createTempSync('taxi-trial-').path}/places.csv',
    )..writeAsStringSync('مكتب التجربة,Trial office,$lat,$lng\n');
    addTearDown(() => file.parent.deleteSync(recursive: true));
    await LiveServer.ask(['add-places', file.path]);

    // The two lists of cases
    final cases = jsonDecode(await LiveServer.ask(['map-cases'])) as _Json;
    final searches = (cases['searches']! as List).cast<_Json>();
    final trips = [
      for (final trip in cases['trips']! as List)
        (trip as List).cast<num>().map((value) => value.toDouble()).toList(),
    ];
    final places = List<List<Object>>.filled(searches.length, const []);
    for (final language in [AppLanguage.arabic, AppLanguage.english]) {
      await core.account.chooseLanguage(language);
      for (final (index, search) in searches.indexed) {
        if (search['language'] != language.code) {
          continue;
        }
        final found = await client.searchPlaces(
          q: search['text']! as String,
          lat: (search['lat'] as num?)?.toDouble(),
          lng: (search['lng'] as num?)?.toDouble(),
        );
        expect(found.complete, isTrue);
        places[index] = [
          for (final item in found.items)
            [item.name, item.place.lat, item.place.lng],
        ];
      }
    }
    final ways = <List<int>?>[];
    for (final [fromLat, fromLng, toLat, toLng] in trips) {
      final route = await client.findRoute(
        fromLat: fromLat,
        fromLng: fromLng,
        toLat: toLat,
        toLng: toLng,
      );
      expect(route.line, isNotEmpty);
      ways.add([route.distanceMetres, route.durationSeconds]);
    }
    await LiveServer.ask([
      'map-results',
      jsonEncode([places, ways]),
    ]);
    _say('both lists passed through the server');

    // The place of the company, a point in the middle of nothing, and a trip without a road
    expect((await client.searchPlaces(q: 'Trial off')).items, hasLength(1));
    expect((await client.findAddress(lat: lat, lng: lng)).name, 'Trial office');
    final desert = await client.findAddress(lat: 34.2, lng: 38.9);
    expect((desert.name, desert.complete), (null, true));
    Future<RouteFound> way({double toLat = 33.5, double toLng = 36.3}) => client
        .findRoute(fromLat: lat, fromLng: lng, toLat: toLat, toLng: toLng);
    expect(
      await _codeOf(way(toLat: 33.9, toLng: 38.9)),
      'catalog.route_not_found',
    );
    _say(
      'a place of the company, a point without a name and a trip without a road',
    );

    // What nothing else asks. The logs are searched for it.
    Future<PlacesFound> planted() =>
        client.searchPlaces(q: text, lat: lat, lng: lng);
    expect((await planted()).complete, isTrue);
    // An environment is not measured by the way, and nothing of it stops for a trial.
    if (!LiveServer.isEnvironment) {
      // The times
      final chance = Random(11);
      double near(double value) => value + chance.nextDouble() * 0.04 - 0.02;
      final questions = <String, Future<Object?> Function(int number)>{
        'searches': (number) {
          final search = searches[number % searches.length];
          final from = trips[number % trips.length];
          return client.searchPlaces(
            q: search['text']! as String,
            lat: near(from[0]),
            lng: near(from[1]),
          );
        },
        'addresses': (number) {
          final trip = trips[number % trips.length];
          return client.findAddress(lat: near(trip[2]), lng: near(trip[3]));
        },
        'routes': (number) {
          final trip = trips[number % trips.length];
          // A place two kilometres away can be far from every road. That is an answer too.
          return _codeOf(
            client.findRoute(
              fromLat: near(trip[0]),
              fromLng: near(trip[1]),
              toLat: near(trip[2]),
              toLng: near(trip[3]),
            ),
          );
        },
      };
      for (final MapEntry(key: name, value: ask) in questions.entries) {
        final times = <int>[];
        var withoutRoad = 0;
        for (var number = 0; number < 1000; number++) {
          final time = Stopwatch()..start();
          final answer = await ask(number);
          times.add(time.elapsedMicroseconds);
          if (answer is String) {
            expect(answer, 'catalog.route_not_found');
            withoutRoad++;
          }
        }
        times.sort();
        _say(
          '1,000 $name: the middle one ${(times[500] / 1000).toStringAsFixed(1)} ms, '
          '95 of 100 below ${(times[950] / 1000).toStringAsFixed(1)} ms'
          '${withoutRoad == 0 ? '' : ', $withoutRoad of them without a road'}',
        );
      }

      // The search service stops and starts
      await LiveServer.ask(['map-stop', 'search']);
      final own = await client.searchPlaces(q: 'Trial', lat: lat, lng: lng);
      expect((own.items.single.name, own.complete), ('Trial office', false));
      expect((await planted()).complete, isFalse);
      expect(
        (await client.findAddress(lat: 34.2, lng: 38.9)).complete,
        isFalse,
      );
      expect((await client.findAddress(lat: lat, lng: lng)).complete, isTrue);
      expect((await way()).line, isNotEmpty);
      await LiveServer.ask(['map-start']);
      await _again(() async => (await planted()).complete);
      _say(
        'without the search service there are the places of the company, and routes',
      );

      // The route service stops and starts
      await LiveServer.ask(['map-stop', 'routes']);
      expect(await _codeOf(way()), ErrorCodes.temporarilyUnavailable);
      expect((await planted()).complete, isTrue);
      await LiveServer.ask(['map-start']);
      await _again(() async => (await _codeOf(way())) == null);
      _say('without the route service the path says so, and the search works');
    }

    // The logs
    const parts = [
      'zmrdh',
      'qasr',
      'زمردة',
      '%D8%B2%D9%85',
      '33.5174',
      '36.2913',
      '517483',
      '291357',
    ];
    await LiveServer.ask(['search', ...parts]);
    if (!LiveServer.isEnvironment) {
      await LiveServer.ask(['map-logs', ...parts]);
    }
    final lines = log.lines.join('\n');
    expect(lines, contains('taxi: SearchPlaces 200 '));
    for (final part in parts) {
      expect(lines.contains(part), isFalse, reason: 'A request is in the log');
    }
    _say(
      'no planted text and no planted place in the logs of the app, of the server and of both services',
    );
  }, timeout: const Timeout(Duration(minutes: 6)));
}

typedef _Json = Map<String, Object?>;

// ignore: avoid_print, this is the output of a tool
void _say(String line) => print('maps: $line');

/// The code of a refusal, or null when there is an answer.
Future<String?> _codeOf(Future<Object?> asking) async {
  try {
    await asking;
    return null;
  } on Refusal catch (refusal) {
    return refusal.code;
  }
}

/// Asks until the service is back. The server leaves a service alone for ten seconds after five failures.
Future<void> _again(Future<bool> Function() isBack) async {
  final time = Stopwatch()..start();
  while (!await isBack()) {
    if (time.elapsed > const Duration(seconds: 20)) {
      fail('The service answers, and the server does not use it');
    }
    await Future<void>.delayed(const Duration(milliseconds: 200));
  }
}
