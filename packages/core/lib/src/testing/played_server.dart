import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:clock/clock.dart';
import 'package:dio/dio.dart';
import 'package:taxi_core/src/app_kind.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/network/api_operation.dart';
import 'package:taxi_core/src/network/error_codes.dart';
import 'package:taxi_core/src/settings/settings.dart';
import 'package:taxi_core/src/testing/played_texts.dart';

/// A server that lives in the memory of a test. It behaves as the real one does for one account of
/// each app, and the test changes the situation through its fields. It takes the place of the network
/// below dio, so everything above it is the real code.
final class PlayedServer implements HttpClientAdapter {
  /// The code of every SMS.
  static const rightCode = '482915';
  static const traceId = '4bf92f3577b34da6a3ce929d0e0e4736';

  /// The first way of a route from the university of Damascus, as OSRM wrote it. The tests of the
  /// server read the same text. © OpenStreetMap contributors.
  static const sampleLine = 'uxi|~@qaqedAhO@lA`@';

  /// How many points one batch may have, whatever the setting says.
  static const mostPoints = 500;

  /// Whether the phone reaches the server.
  bool isOnline = true;

  /// How long every answer takes.
  Duration delay = Duration.zero;

  final Map<String, String> settings = {
    for (final setting in Settings.all) setting.key: '${setting.fallback}',
  };
  final Map<String, bool> flags = {
    for (final flag in FeatureFlags.all) flag.key: flag.fallback,
  };

  /// The map of the settings. Null is a server from before there was one. Its first place is on the
  /// phone, so no secret of a test has these numbers.
  AppMap? map = const AppMap(
    address: 'https://map.taxi.test',
    firstPlace: GeoPoint(lat: 33.5, lng: 36.3),
    firstZoom: 11,
  );

  /// The route between any two places. Null when no road connects them.
  RouteFound? route = const RouteFound(
    distanceMetres: 4385,
    durationSeconds: 540,
    line: sampleLine,
  );
  String minimumVersion = '1.0.0';
  String? downloadUrl;

  /// The name of the account. Null is a rider who has not finished the registration.
  String? name;

  /// The language that the account holds. Null until the account exists.
  Language? language;
  bool isBlocked = false;

  /// Whether a driver has the number that asks for a code.
  bool isDriverKnown = true;
  int codeEndsInSeconds = 120;
  int newCodeInSeconds = 0;
  int attemptsLeft = 5;

  /// The points of the driver by the times of their measurement, in the order in which they came.
  final Map<DateTime, LocationPointBody> points = {};

  /// What came, in its order.
  final List<PlayedRequest> requests = [];

  /// Answers of the test in place of those of the server, until the test takes them away.
  final Map<ApiOperation, PlayedAnswer Function(PlayedRequest request)>
  instead = {};

  PlayedTokens? _tokens;
  int _issued = 0;
  bool _isAccessExpired = false;
  DateTime? _codeEndsAt;
  DateTime? _newCodeAt;

  /// The tokens that work now.
  PlayedTokens? get tokens => _tokens;

  /// Whether a request with this access token has a session.
  bool takes(String? access) =>
      _tokens != null && !_isAccessExpired && access == _tokens!.access;

  /// Every token that this server has given.
  final List<String> allTokens = [];

  List<PlayedRequest> of(ApiOperation operation) => [
    for (final request in requests)
      if (request.operation == operation) request,
  ];

  /// From now on the access token is too old, and the refresh token still works.
  void expireAccess() => _isAccessExpired = true;

  /// The session is over, for example because the account signed in elsewhere.
  void endSession() => _tokens = null;

  /// A session that began before the test.
  PlayedTokens startSession() {
    language ??= Language.ar;
    return _tokens = _newTokens();
  }

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    final uri = options.uri;
    final request = PlayedRequest(
      Operations.all.firstWhere(
        (known) => known.method == options.method && known.path == uri.path,
      ),
      uri: uri,
      headers: {
        for (final MapEntry(:key, :value) in options.headers.entries)
          key.toLowerCase(): '$value',
      },
      body: options.data == null ? null : jsonDecode(options.data as String),
      limits: [
        options.connectTimeout,
        options.sendTimeout,
        options.receiveTimeout,
      ],
    );
    requests.add(request);
    if (delay > Duration.zero) {
      await Future<void>.delayed(delay);
    }
    if (!isOnline) {
      throw DioException.connectionError(
        requestOptions: options,
        reason: 'The test is offline',
      );
    }
    final answer =
        instead[request.operation]?.call(request) ?? _answer(request);
    return ResponseBody.fromBytes(
      answer.bytes,
      answer.status,
      headers: {
        for (final MapEntry(:key, :value) in answer.headers.entries)
          key: [value],
      },
    );
  }

  @override
  void close({bool force = false}) {}

  PlayedAnswer _answer(PlayedRequest request) {
    if (request.operation.needsSession) {
      if (!takes(request.bearer)) {
        return request.refuse(ErrorCodes.sessionExpired);
      }
      if (isBlocked) {
        return request.refuse(ErrorCodes.accountBlocked);
      }
    }
    return switch (request.operation) {
      Operations.getAppConfig => PlayedAnswer.json(
        AppConfig(
          minimumVersion: minimumVersion,
          updateRequired: false,
          downloadUrl: downloadUrl,
          settings: settings,
          flags: flags,
          map: map,
        ),
      ),
      Operations.requestCode => _requestCode(request),
      Operations.verifyCode => _verifyCode(request),
      Operations.refreshTokens => _refresh(request),
      Operations.signOut => _signOut(),
      Operations.registerRider => _register(request),
      Operations.getRiderProfile ||
      Operations.getDriverProfile => _profile(request),
      Operations.changeRiderProfile ||
      Operations.changeDriverProfile => _changeLanguage(request),
      Operations.sendLocations => _takeLocations(request),
      Operations.findRoute => switch (route) {
        final route? => PlayedAnswer.json(route),
        null => request.refuse(ErrorCodes.routeNotFound),
      },
      _ => throw StateError('${request.operation} is not played'),
    };
  }

  PlayedAnswer _requestCode(PlayedRequest request) {
    RequestCodeBody.fromJson(request.body);
    if (request.app == AppKind.driver && !isDriverKnown) {
      return request.refuse(ErrorCodes.driverNotRegistered);
    }
    final now = clock.now();
    if (_newCodeAt case final next? when next.isAfter(now)) {
      return request.refuse(
        ErrorCodes.rateLimited,
        retryAfter: next.difference(now),
      );
    }
    _codeEndsAt = now.add(Duration(seconds: codeEndsInSeconds));
    _newCodeAt = now.add(Duration(seconds: newCodeInSeconds));
    attemptsLeft = 5;
    return PlayedAnswer.json(
      CodeSent(
        codeEndsInSeconds: codeEndsInSeconds,
        newCodeInSeconds: newCodeInSeconds,
      ),
    );
  }

  PlayedAnswer _verifyCode(PlayedRequest request) {
    final typed = VerifyCodeBody.fromJson(request.body);
    final isOpen = _codeEndsAt?.isAfter(clock.now()) ?? false;
    if (!isOpen || attemptsLeft == 0) {
      return request.refuse(ErrorCodes.codeExpired);
    }
    if (typed.code != rightCode) {
      attemptsLeft--;
      return attemptsLeft == 0
          ? request.refuse(ErrorCodes.codeExpired)
          : request.refuse(ErrorCodes.codeWrong, attemptsLeft: attemptsLeft);
    }
    _codeEndsAt = null;
    if (isBlocked) {
      return request.refuse(ErrorCodes.accountBlocked);
    }
    language ??= request.language == 'en' ? Language.en : Language.ar;
    _tokens = _newTokens();
    return PlayedAnswer.json(
      SignedIn(tokens: _tokens!.toBody(), accountState: _stateFor(request)),
    );
  }

  PlayedAnswer _refresh(PlayedRequest request) {
    final body = RefreshTokensBody.fromJson(request.body);
    if (body.refreshToken != _tokens?.refresh) {
      // A token that was used before ends the session (D-082).
      _tokens = null;
      return request.refuse(ErrorCodes.sessionExpired);
    }
    _tokens = _newTokens();
    return PlayedAnswer.json(_tokens!.toBody());
  }

  PlayedAnswer _signOut() {
    _tokens = null;
    return const PlayedAnswer(204, []);
  }

  PlayedAnswer _register(PlayedRequest request) {
    final typed = RegisterRiderBody.fromJson(request.body).name.trim();
    if (typed.length < 2) {
      return request.refuse(
        ErrorCodes.validationFailed,
        errors: {
          'name': [
            ProblemField(
              code: 'out_of_range',
              message: request.language == 'en'
                  ? 'The name has 2 to 60 characters.'
                  : 'يتألف الاسم من 2 إلى 60 حرفاً.',
            ),
          ],
        },
      );
    }
    name = typed;
    return _profile(request);
  }

  PlayedAnswer _changeLanguage(PlayedRequest request) {
    language =
        ChangeDriverProfileBody.fromJson(request.body).language ?? language;
    return _profile(request);
  }

  /// Keeps each point once, and trusts every one of them.
  PlayedAnswer _takeLocations(PlayedRequest request) {
    final batch = LocationBatchBody.fromJson(request.body);
    if (batch.points.isEmpty || batch.points.length > mostPoints) {
      return request.refuse(ErrorCodes.validationFailed);
    }
    final before = points.length;
    for (final point in batch.points) {
      points.putIfAbsent(point.measuredAt, () => point);
    }
    final added = points.length - before;
    return PlayedAnswer.json(
      LocationsReceived(
        newPoints: added,
        knownPoints: batch.points.length - added,
        refusedPoints: 0,
        clockAheadSeconds: null,
      ),
    );
  }

  PlayedAnswer _profile(PlayedRequest request) => PlayedAnswer.json(
    request.app == AppKind.driver
        ? DriverProfile(name: name ?? 'سامر الخطيب', language: language!)
        : RiderProfile(
            name: name,
            language: language!,
            accountState: _stateFor(request),
          ),
  );

  AccountState _stateFor(PlayedRequest request) =>
      request.app == AppKind.rider && name == null
      ? AccountState.registering
      : AccountState.active;

  PlayedTokens _newTokens() {
    _isAccessExpired = false;
    final number = ++_issued;
    final tokens = PlayedTokens('playedaccess$number', 'playedrefresh$number');
    allTokens.addAll([tokens.access, tokens.refresh]);
    return tokens;
  }
}

/// A pair of tokens that the played server gave.
final class PlayedTokens {
  const PlayedTokens(this.access, this.refresh);

  final String access;
  final String refresh;

  SessionTokens toBody() => SessionTokens(
    accessToken: access,
    accessTokenEndsInSeconds: 900,
    refreshToken: refresh,
    refreshTokenEndsInSeconds: 2592000,
  );
}

/// One request that came to the played server.
final class PlayedRequest {
  const PlayedRequest(
    this.operation, {
    required this.uri,
    required this.headers,
    required this.body,
    required this.limits,
  });

  final ApiOperation operation;
  final Uri uri;

  /// By their names in small letters.
  final Map<String, String> headers;
  final Object? body;

  /// The limits of time for the connection, for sending and for the answer.
  final List<Duration?> limits;

  String? get language => headers['accept-language'];

  String? get bearer => headers['authorization']?.replaceFirst('Bearer ', '');

  AppKind get app => AppKind.values.firstWhere(
    (app) => app.headerValue == headers[AppKind.headerName.toLowerCase()],
  );

  /// The refusal of the real server for this code, in the language of the request.
  PlayedAnswer refuse(
    String code, {
    Duration? retryAfter,
    int? attemptsLeft,
    String? minimumVersion,
    String? downloadUrl,
    Map<String, List<ProblemField>>? errors,
  }) {
    final text = playedTexts[code] ?? playedTexts['common.unexpected_error']!;
    return PlayedAnswer.json(
      ProblemDocument(
        type: 'urn:taxi:error:$code',
        title: text.titleIn(language!),
        status: text.status,
        detail: text.detailIn(language!),
        code: code,
        traceId: PlayedServer.traceId,
        errors: errors,
        attemptsLeft: attemptsLeft,
        minimumVersion: minimumVersion,
        downloadUrl: downloadUrl,
      ),
      status: text.status,
      headers: {
        'content-type': 'application/problem+json; charset=utf-8',
        if (retryAfter != null)
          'retry-after': '${(retryAfter.inMilliseconds / 1000).ceil()}',
      },
    );
  }
}

/// One answer of the played server.
final class PlayedAnswer {
  const PlayedAnswer(this.status, this.bytes, {this.headers = const {}});

  /// An object of the interface, as the real server writes it.
  PlayedAnswer.json(
    Object body, {
    this.status = 200,
    this.headers = const {'content-type': 'application/json; charset=utf-8'},
  }) : bytes = utf8.encode(jsonEncode(body));

  /// What something between the app and the server answers.
  PlayedAnswer.page(this.status, String text)
    : bytes = utf8.encode(text),
      headers = const {'content-type': 'text/html; charset=utf-8'};

  final int status;
  final List<int> bytes;
  final Map<String, String> headers;
}
