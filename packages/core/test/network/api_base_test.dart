import 'package:flutter/foundation.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

import '../support.dart';

void main() {
  late PlayedServer server;
  late _Tokens tokens;
  late List<String> refused;
  late ApiBase base;
  late TaxiClient client;
  late LinesOfLog log;
  var language = 'ar';

  setUp(() {
    server = PlayedServer();
    tokens = _Tokens(server);
    refused = [];
    language = 'ar';
    base =
        ApiBase(
            address: ServerAddress.read('https://api.test', isDebug: false),
            app: AppKind.rider,
            version: const AppVersion(1, 4, 0),
            language: () => language,
            adapter: server,
          )
          ..tokens = tokens
          ..onRefusal = (refusal) => refused.add(refusal.code);
    client = TaxiClient(base);
    log = LinesOfLog();
  });

  tearDown(() => log.stop());

  test('every request has the four headers and the limits of time', () async {
    server
      ..name = 'ليلى'
      ..startSession();
    await client.getAppConfig();
    language = 'en';
    await client.requestCode(const RequestCodeBody(phone: '+963944123456'));
    await client.getRiderProfile();

    expect(server.requests, hasLength(3));
    for (final request in server.requests) {
      expect(request.headers, containsPair('x-app', 'rider'));
      expect(request.headers, containsPair('x-app-version', '1.4.0'));
      expect(request.headers, containsPair('x-app-platform', 'android'));
      expect(request.uri.origin, 'https://api.test');
      expect(request.limits, const [
        Duration(seconds: 10),
        Duration(seconds: 15),
        Duration(seconds: 20),
      ]);
    }
    expect(server.requests.map((request) => request.language), [
      'ar',
      'en',
      'en',
    ]);
  });

  test('a text and a number of a query arrive as they were sent', () async {
    server
      ..name = 'ليلى'
      ..startSession();
    server.instead[Operations.searchPlaces] = (_) => PlayedAnswer.json(
      const PlacesFound(
        items: [
          PlaceFound(
            name: 'ساحة الأمويين',
            place: GeoPoint(lat: 33.513807, lng: 36.276528),
          ),
        ],
        complete: true,
      ),
    );
    const typed = 'ساحة الأمويين & 5+1? 50% #دمشق=';

    final found = await client.searchPlaces(
      q: typed,
      lat: 33.513807,
      lng: -0.0000001,
    );
    await client.searchPlaces(q: '');

    expect(found.items.single.name, 'ساحة الأمويين');
    expect(found.items.single.description, isNull);
    final [first, second] = server.requests;
    expect(first.uri.queryParameters, {
      'q': typed,
      'lat': '33.513807',
      'lng': '-1e-7',
    });
    expect(first.uri.query, isNot(matches(RegExp('[^!-~]'))));
    expect(second.uri.queryParameters, {'q': ''});
    // Neither the text nor the place is in the log.
    expect(
      log.lines,
      everyElement(matches(r'^taxi: SearchPlaces 200 \d+ ms$')),
    );
  });

  test('the platform of the headers is the one of the phone', () async {
    debugDefaultTargetPlatformOverride = TargetPlatform.iOS;
    try {
      await client.getAppConfig();
    } finally {
      debugDefaultTargetPlatformOverride = null;
    }

    expect(
      server.requests.single.headers,
      containsPair('x-app-platform', 'ios'),
    );
  });

  test('only an operation with a session carries the access token', () async {
    server
      ..name = 'ليلى'
      ..startSession();
    await client.getAppConfig();
    await client.getRiderProfile();

    expect(server.requests.map((request) => request.bearer), [
      null,
      server.tokens!.access,
    ]);
  });

  test('without a session nothing is sent', () async {
    await expectLater(client.getRiderProfile(), throwsA(isA<NotSignedIn>()));
    expect(server.requests, isEmpty);
  });

  test('a problem document is read with its own content type', () async {
    server.instead[Operations.requestCode] = (request) => request.refuse(
      'identity.code_wrong',
      attemptsLeft: 3,
      errors: {
        'phone': [const ProblemField(code: 'malformed', message: 'm')],
      },
    );
    final refusal = await _refusalOf(
      client.requestCode(const RequestCodeBody(phone: 'x')),
    );

    expect(refusal.code, 'identity.code_wrong');
    expect(refusal.problem.status, 422);
    expect(refusal.problem.title, 'الرمز غير صحيح');
    expect(refusal.problem.attemptsLeft, 3);
    expect(refusal.problem.traceId, PlayedServer.traceId);
    expect(refusal.problem.errors!['phone']!.single.code, 'malformed');
    expect(refused, ['identity.code_wrong']);
  });

  test('a code that the app does not know arrives with its trace', () async {
    server.instead[Operations.getAppConfig] = (request) =>
        request.refuse('trips.new_reason');
    final refusal = await _refusalOf(client.getAppConfig());

    expect(ErrorCodes.all, isNot(contains(refusal.code)));
    expect(refusal.code, 'trips.new_reason');
    expect(refusal.problem.traceId, PlayedServer.traceId);
  });

  test('an answer of another form is no refusal and no result', () async {
    for (final (status, text) in [
      (200, '<html>Sign in to the network</html>'),
      (200, '{"settings": 4}'),
      (200, ''),
      (502, '<html>Bad gateway</html>'),
      (500, '{"message": "no problem document"}'),
      (302, ''),
    ]) {
      server.instead[Operations.getAppConfig] = (_) =>
          PlayedAnswer.page(status, text);
      await expectLater(
        client.getAppConfig(),
        throwsA(
          isA<UnreadableAnswer>().having((it) => it.status, 'status', status),
        ),
        reason: '$status $text',
      );
    }
    expect(refused, isEmpty);
    expect(server.requests, hasLength(6));
  });

  group('without an answer', () {
    test('a GET goes out again after a pause, and twice at most', () {
      inOwnTime((time) {
        server.isOnline = false;
        Object? end;
        client.getAppConfig().then<void>(
          (_) {},
          onError: (Object error) => end = error,
        );

        time.elapse(Duration.zero);
        expect(server.requests, hasLength(1));
        time.elapse(const Duration(milliseconds: 499));
        expect(server.requests, hasLength(1));
        time.elapse(const Duration(milliseconds: 1));
        expect(server.requests, hasLength(2));
        time.elapse(const Duration(milliseconds: 1500));
        expect(server.requests, hasLength(3));
        expect(end, isA<NoAnswer>());
        time.elapse(const Duration(hours: 1));
        expect(server.requests, hasLength(3));
      });
    });

    test('a GET that gets its answer at the second time is a success', () {
      inOwnTime((time) {
        server.isOnline = false;
        final config = client.getAppConfig();
        time.elapse(Duration.zero);
        server.isOnline = true;

        expect(
          time.wait(config, time: const Duration(seconds: 1)).minimumVersion,
          '1.0.0',
        );
        expect(server.requests, hasLength(2));
      });
    });

    test('no other method goes out again', () {
      inOwnTime((time) {
        server
          ..startSession()
          ..isOnline = false;
        for (final send in [
          () => client.requestCode(const RequestCodeBody(phone: 'x')),
          () => client.changeRiderProfile(
            const ChangeRiderProfileBody(language: Language.en),
          ),
          client.signOut,
        ]) {
          server.requests.clear();
          expect(
            () => time.wait<void>(send(), time: const Duration(minutes: 5)),
            throwsA(isA<NoAnswer>()),
          );
          expect(server.requests, hasLength(1));
        }
      });
    });

    test('a refresh without an answer does not go out again', () {
      inOwnTime((time) {
        server
          ..startSession()
          ..expireAccess();
        tokens.renewal = () => throw const NoAnswer();

        expect(
          () => time.wait(
            client.getRiderProfile(),
            time: const Duration(minutes: 5),
          ),
          throwsA(isA<NoAnswer>()),
        );
        expect(tokens.renewed, 1);
      });
    });
  });

  group('an expired access token', () {
    test('is renewed once, and the request goes out once more', () async {
      server
        ..name = 'ليلى'
        ..startSession()
        ..expireAccess();
      tokens.renewal = () => server.startSession().access;

      expect((await client.getRiderProfile()).name, 'ليلى');
      expect(tokens.renewed, 1);
      expect(server.requests, hasLength(2));
      expect(refused, isEmpty);
    });

    test('that is refused again ends the session', () async {
      server
        ..startSession()
        ..expireAccess();
      tokens.renewal = () => 'of-no-use';

      final refusal = await _refusalOf(client.getRiderProfile());
      expect(refusal.code, ErrorCodes.sessionExpired);
      expect(server.requests, hasLength(2));
      expect(tokens.givenUp, ['of-no-use']);
    });
  });

  test('a request that may be sent twice carries its key', () async {
    server
      ..startSession()
      ..instead[Operations.requestTrip] = (request) =>
          request.refuse('trips.active_trip_exists');

    final refusal = await _refusalOf(_requestTrip(client, key: 'k1'));

    expect(refusal.code, 'trips.active_trip_exists');
    expect(
      server.requests.single.headers,
      containsPair('idempotency-key', 'k1'),
    );
    expect(server.requests.single.headers, containsPair('x-app', 'rider'));
    expect(log.lines.join(), isNot(contains('k1')));
  });

  test('a limit holds a wish back whatever its key is', () async {
    server
      ..startSession()
      ..instead[Operations.requestTrip] = (request) => request.refuse(
        ErrorCodes.rateLimited,
        retryAfter: const Duration(seconds: 90),
      );

    await _refusalOf(_requestTrip(client, key: 'k1'));
    await _refusalOf(_requestTrip(client, key: 'k2'));

    expect(server.requests, hasLength(1));
  });

  test('a limit holds the same request back until its time', () {
    inOwnTime((time) {
      const first = RequestCodeBody(phone: '+963944000001');
      const second = RequestCodeBody(phone: '+963944000002');
      server.instead[Operations.requestCode] = (request) => request.refuse(
        ErrorCodes.rateLimited,
        retryAfter: const Duration(seconds: 90),
      );
      Refusal send(RequestCodeBody body) {
        try {
          time.wait(client.requestCode(body));
        } on Refusal catch (refusal) {
          return refusal;
        }
        return fail('It was not refused');
      }

      expect(send(first).retryAfter, const Duration(seconds: 90));
      time.elapse(const Duration(seconds: 30));
      final held = send(first);
      expect(held.code, ErrorCodes.rateLimited);
      expect(held.retryAfter, const Duration(seconds: 60));
      expect(server.requests, hasLength(1));

      send(second);
      expect(server.requests, hasLength(2));

      time.elapse(const Duration(seconds: 60));
      send(first);
      expect(server.requests, hasLength(3));
    });
  });

  test(
    'the log has one line for each request, and nothing of its content',
    () async {
      server.startSession();
      await client.getAppConfig();
      await _refusalOf(
        client.verifyCode(
          const VerifyCodeBody(
            phone: '+963944123456',
            code: '111111',
            deviceId: 'device',
          ),
        ),
      );
      server.isOnline = false;
      await expectLater(client.signOut(), throwsA(isA<NoAnswer>()));

      expect(log.lines, [
        matches(r'^taxi: GetAppConfig 200 \d+ ms$'),
        matches(
          r'^taxi: VerifyCode 409 \d+ ms identity\.code_expired trace [0-9a-f]{32}$',
        ),
        matches(r'^taxi: SignOut no answer \d+ ms$'),
      ]);
    },
  );
}

Future<TripAnswer> _requestTrip(TaxiClient client, {required String key}) =>
    client.requestTrip(
      const RequestTripBody(estimateId: 'e', paymentMethod: PaymentMethod.cash),
      idempotencyKey: key,
    );

Future<Refusal> _refusalOf(Future<Object?> request) async {
  try {
    await request;
  } on Refusal catch (refusal) {
    return refusal;
  }
  return fail('It was not refused');
}

/// The tokens of the played server, renewed as the test says.
final class _Tokens implements AccessTokens {
  _Tokens(this._server);

  final PlayedServer _server;
  String Function()? renewal;
  int renewed = 0;
  final List<String> givenUp = [];

  @override
  String? get accessToken => _server.tokens?.access;

  @override
  Future<String?> renew(String refused) async {
    renewed++;
    return renewal!();
  }

  @override
  Future<void> giveUp(String refused) async => givenUp.add(refused);
}
