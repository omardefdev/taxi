import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:clock/clock.dart';
import 'package:dio/dio.dart';
import 'package:taxi_core/src/app_kind.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/network/api_operation.dart';
import 'package:taxi_core/src/network/error_codes.dart';
import 'package:taxi_core/src/network/server_time.dart';
import 'package:taxi_core/src/settings/settings.dart';
import 'package:taxi_core/src/testing/played_texts.dart';
import 'package:taxi_core/src/testing/played_trips.dart';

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

  /// How far the clock of this server is ahead of the clock of the phone, which the test moves. A phone
  /// whose clock somebody changes is this field with another value.
  Duration clockAhead = Duration.zero;

  /// Whether the answers have the header `Date`.
  bool tellsTime = true;

  /// The time of this server.
  DateTime get now => clock.now().add(clockAhead).toUtc();

  Completer<void>? _held;

  /// From now on no request gets its answer, so that a test sees what a screen shows meanwhile.
  void hold() => _held ??= Completer();

  bool get isHolding => _held != null;

  /// The requests that were held get their answers.
  void letGo() {
    _held?.complete();
    _held = null;
  }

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

  /// What the search finds for a text. A test gives other places, or another rule.
  PlacesFound Function(String text) find = findNothing;

  static PlacesFound findNothing(String text) =>
      const PlacesFound(items: [], complete: true);

  /// What a point is called. A point has no name before a test gives one.
  AddressFound Function(GeoPoint point, String language) nameOf = nameNothing;

  static AddressFound nameNothing(GeoPoint point, String language) =>
      const AddressFound(complete: true);

  /// The saved addresses of the rider, in the order in which they came.
  final List<SavedAddressAnswer> addresses = [];
  int mostAddresses = 20;
  String minimumVersion = '1.0.0';
  String? downloadUrl;

  /// The name of the account. Null is a rider who has not said it.
  String? name;

  /// How far the account of a rider is. The first session decides it when a test does not: with a
  /// name the account is active, and without one it is registering.
  AccountState? accountState;

  /// The version of each document that is in force. Without one no registration finishes.
  final Map<DocumentType, PlayedDocument> documents = {
    DocumentType.terms: const PlayedDocument(
      1,
      arabic: 'نص تجريبي للشروط.\n\nالفقرة الأخيرة من الشروط.',
      english: 'Sample of the terms.\n\nThe last paragraph of the terms.',
    ),
    DocumentType.privacyPolicy: const PlayedDocument(
      1,
      arabic: 'نص تجريبي للسياسة.\n\nالفقرة الأخيرة من السياسة.',
      english: 'Sample of the policy.\n\nThe last paragraph of the policy.',
    ),
  };

  /// What the rider accepted, with the number of the version.
  final Map<DocumentType, int> accepted = {};

  /// The estimates and the trips of the rider.
  late final PlayedTrips trips = PlayedTrips(this);

  /// Whether a trip of the rider is open, which keeps the account.
  bool hasOpenTrip = false;

  /// How many accounts were deleted.
  int deletedAccounts = 0;

  /// The language that the account holds. Null until the account exists.
  Language? language;

  /// Staff blocked the account. A deletion does not lift it.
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

  /// The server does what these ask for, and its answer does not reach the phone.
  final Set<ApiOperation> losesAnswerTo = {};

  /// Answers of the test in place of those of the server, until the test takes them away.
  final Map<ApiOperation, PlayedAnswer Function(PlayedRequest request)>
  instead = {};

  PlayedTokens? _tokens;
  int _issued = 0;
  bool _isAccessExpired = false;
  DateTime? _codeEndsAt;
  DateTime? _newCodeAt;

  /// Whether the open code deletes the account. A code serves only what it was sent for.
  bool _deletes = false;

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
    _openAccount(Language.ar);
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
      _operationOf(options.method, uri.path),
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
    if (_held case final held?) {
      await held.future;
    }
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
    if (losesAnswerTo.contains(request.operation)) {
      throw DioException.receiveTimeout(
        timeout: options.receiveTimeout!,
        requestOptions: options,
      );
    }
    return ResponseBody.fromBytes(
      answer.bytes,
      answer.status,
      headers: {
        if (tellsTime) 'date': [writeHttpDate(now)],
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
      Operations.requestDeletionCode ||
      Operations.requestDeletionCodeOfNumber => _sendCode(
        request,
        deletes: true,
      ),
      Operations.deleteAccount => _delete(
        request,
        DeleteAccountBody.fromJson(request.body).code,
      ),
      Operations.deleteAccountOfNumber => _delete(
        request,
        DeleteAccountOfNumberBody.fromJson(request.body).code,
      ),
      Operations.getDocument => _document(request),
      Operations.getRiderConsents => _consents(),
      Operations.acceptDocument => _accept(request),
      Operations.verifyCode => _verifyCode(request),
      Operations.refreshTokens => _refresh(request),
      Operations.signOut => _signOut(),
      Operations.registerRider => _register(request),
      Operations.getRiderProfile ||
      Operations.getDriverProfile => _profile(request),
      Operations.changeRiderProfile => _changeRider(request),
      Operations.changeDriverProfile => _changeDriver(request),
      Operations.sendLocations => _takeLocations(request),
      Operations.findRoute => switch (route) {
        final route? => PlayedAnswer.json(route),
        null => request.refuse(ErrorCodes.routeNotFound),
      },
      Operations.estimateFares => trips.estimate(request),
      Operations.requestTrip => trips.take(request),
      Operations.listCurrentTrips => trips.listOpen(request),
      Operations.getTrip => trips.read(request),
      Operations.cancelTrip => trips.cancel(request),
      Operations.rateTrip => trips.rate(request),
      Operations.searchPlaces => PlayedAnswer.json(
        find(request.uri.queryParameters['q']!),
      ),
      Operations.findAddress => PlayedAnswer.json(
        nameOf(
          GeoPoint(
            lat: double.parse(request.uri.queryParameters['lat']!),
            lng: double.parse(request.uri.queryParameters['lng']!),
          ),
          request.language!,
        ),
      ),
      Operations.listSavedAddresses => PlayedAnswer.json(
        SavedAddressesAnswer(items: _addressesInOrder()),
      ),
      Operations.saveAddress => _saveAddress(request),
      Operations.changeSavedAddress => _changeAddress(request),
      Operations.deleteSavedAddress => _deleteAddress(request),
      _ => throw StateError('${request.operation} is not played'),
    };
  }

  PlayedAnswer _requestCode(PlayedRequest request) {
    RequestCodeBody.fromJson(request.body);
    if (request.app == AppKind.driver && !isDriverKnown) {
      return request.refuse(ErrorCodes.driverNotRegistered);
    }
    return _sendCode(request, deletes: false);
  }

  PlayedAnswer _sendCode(PlayedRequest request, {required bool deletes}) {
    if (_newCodeAt case final next? when next.isAfter(now)) {
      return request.refuse(
        ErrorCodes.rateLimited,
        retryAfter: next.difference(now),
      );
    }
    _codeEndsAt = now.add(Duration(seconds: codeEndsInSeconds));
    _newCodeAt = now.add(Duration(seconds: newCodeInSeconds));
    attemptsLeft = 5;
    _deletes = deletes;
    return PlayedAnswer.json(
      CodeSent(
        codeEndsInSeconds: codeEndsInSeconds,
        newCodeInSeconds: newCodeInSeconds,
      ),
    );
  }

  PlayedAnswer _verifyCode(PlayedRequest request) {
    final typed = VerifyCodeBody.fromJson(request.body);
    if (_tryCode(request, typed.code, deletes: false) case final refusal?) {
      return refusal;
    }
    if (isBlocked) {
      return request.refuse(ErrorCodes.accountBlocked);
    }
    _openAccount(request.language == 'en' ? Language.en : Language.ar);
    _tokens = _newTokens();
    return PlayedAnswer.json(
      SignedIn(tokens: _tokens!.toBody(), accountState: _stateFor(request)),
    );
  }

  /// Uses the code up when it is right. Otherwise the refusal.
  PlayedAnswer? _tryCode(
    PlayedRequest request,
    String typed, {
    required bool deletes,
  }) {
    final isOpen = _codeEndsAt?.isAfter(now) ?? false;
    if (!isOpen || attemptsLeft == 0 || _deletes != deletes) {
      return request.refuse(ErrorCodes.codeExpired);
    }
    if (typed != rightCode) {
      attemptsLeft--;
      return attemptsLeft == 0
          ? request.refuse(ErrorCodes.codeExpired)
          : request.refuse(ErrorCodes.codeWrong, attemptsLeft: attemptsLeft);
    }
    _codeEndsAt = null;
    return null;
  }

  PlayedAnswer _delete(PlayedRequest request, String typed) {
    if (_tryCode(request, typed, deletes: true) case final refusal?) {
      return refusal;
    }
    if (hasOpenTrip || trips.open.isNotEmpty) {
      return request.refuse(ErrorCodes.openTripExists);
    }
    name = null;
    accountState = null;
    language = null;
    accepted.clear();
    addresses.clear();
    _tokens = null;
    deletedAccounts++;
    return const PlayedAnswer(204, []);
  }

  /// The home, the work, then the others, the newest first.
  List<SavedAddressAnswer> _addressesInOrder() => [
    for (final type in const [AddressType.home, AddressType.work])
      ...addresses.where((address) => address.type == type),
    ...addresses.reversed.where((address) => address.type == AddressType.other),
  ];

  PlayedAnswer _saveAddress(PlayedRequest request) {
    final body = SaveAddressBody.fromJson(request.body);
    if (addresses.where((address) => address.id == body.id).firstOrNull
        case final known?) {
      return PlayedAnswer.json(known);
    }
    final description = (body.description ?? '').trim();
    if (_refuseAddress(request, body.id, body.type, description)
        case final refusal?) {
      return refusal;
    }
    if (addresses.length >= mostAddresses) {
      return request.refuse(
        ErrorCodes.addressLimitReached,
        detailBefore: (
          'الحد الأعلى للعناوين المحفوظة هو $mostAddresses.',
          'The limit of saved addresses is $mostAddresses.',
        ),
      );
    }
    final saved = SavedAddressAnswer(
      id: body.id,
      type: body.type,
      place: body.place,
      description: description,
      createdAt: now,
      changedAt: now,
    );
    addresses.add(saved);
    return PlayedAnswer.json(saved);
  }

  PlayedAnswer _changeAddress(PlayedRequest request) {
    final body = ChangeSavedAddressBody.fromJson(request.body);
    final index = _addressOf(request);
    if (index < 0) {
      return request.refuse(ErrorCodes.notFound);
    }
    final before = addresses[index];
    final description = body.description?.trim() ?? before.description;
    final type = body.type ?? before.type;
    if (_refuseAddress(request, before.id, type, description)
        case final refusal?) {
      return refusal;
    }
    return PlayedAnswer.json(
      addresses[index] = SavedAddressAnswer(
        id: before.id,
        type: type,
        place: body.place ?? before.place,
        description: description,
        createdAt: before.createdAt,
        changedAt: now,
      ),
    );
  }

  PlayedAnswer _deleteAddress(PlayedRequest request) {
    final index = _addressOf(request);
    if (index < 0) {
      return request.refuse(ErrorCodes.notFound);
    }
    addresses.removeAt(index);
    return const PlayedAnswer(204, []);
  }

  int _addressOf(PlayedRequest request) => addresses.indexWhere(
    (address) => address.id == request.uri.pathSegments.last,
  );

  /// One home and one work, and a description of one line with a hundred characters at most.
  PlayedAnswer? _refuseAddress(
    PlayedRequest request,
    String id,
    AddressType type,
    String description,
  ) {
    final isEnglish = request.language == 'en';
    final ProblemField? wrong = description.length > 100
        ? ProblemField(
            code: 'out_of_range',
            message: isEnglish
                ? 'The value must be 0 to 100.'
                : 'القيمة المسموحة من 0 إلى 100.',
          )
        : description.contains(RegExp(r'[\x00-\x1f]'))
        ? ProblemField(
            code: 'malformed',
            message: isEnglish
                ? 'The value does not have the right form.'
                : 'القيمة ليست بالصيغة الصحيحة.',
          )
        : null;
    if (wrong != null) {
      return request.refuse(
        ErrorCodes.validationFailed,
        errors: {
          'description': [wrong],
        },
      );
    }
    final isTaken =
        type != AddressType.other &&
        addresses.any((address) => address.type == type && address.id != id);
    return isTaken ? request.refuse(ErrorCodes.addressTypeTaken) : null;
  }

  PlayedAnswer _document(PlayedRequest request) {
    final type = switch (request.uri.pathSegments.last) {
      'terms' => DocumentType.terms,
      'privacy-policy' => DocumentType.privacyPolicy,
      _ => DocumentType.unknown,
    };
    final document = documents[type];
    return document == null
        ? request.refuse(ErrorCodes.notFound)
        : PlayedAnswer.json(document.toBody(type, request.language!));
  }

  PlayedAnswer _accept(PlayedRequest request) {
    final AcceptDocumentBody(:type, :number) = AcceptDocumentBody.fromJson(
      request.body,
    );
    if (documents[type]?.number != number) {
      return request.refuse(ErrorCodes.versionConflict);
    }
    accepted[type] = number;
    _finishRegistration();
    return _consents();
  }

  PlayedAnswer _consents() => PlayedAnswer.json(
    RiderConsents(
      accountState: accountState!,
      documents: [
        for (final type in [DocumentType.terms, DocumentType.privacyPolicy])
          DocumentConsent(
            type: type,
            numberInForce: documents[type]?.number,
            isAccepted: _isAccepted(type),
          ),
      ],
    ),
  );

  bool _isAccepted(DocumentType type) =>
      accepted.containsKey(type) && accepted[type] == documents[type]?.number;

  /// The account is active with a name and both acceptances, in whatever order they came.
  void _finishRegistration() {
    if (name != null &&
        _isAccepted(DocumentType.terms) &&
        _isAccepted(DocumentType.privacyPolicy)) {
      accountState = AccountState.active;
    }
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
    final typed = RegisterRiderBody.fromJson(request.body).name;
    if (_takeName(request, typed) case final refusal?) {
      return refusal;
    }
    _finishRegistration();
    return _profile(request);
  }

  /// Stores a name. A name with another form than F-01 BR-10 wants is refused.
  PlayedAnswer? _takeName(PlayedRequest request, String typed) {
    if (typed.trim().length < 2) {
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
    name = typed.trim();
    return null;
  }

  PlayedAnswer _changeRider(PlayedRequest request) {
    final body = ChangeRiderProfileBody.fromJson(request.body);
    if (body.name case final typed?) {
      if (_takeName(request, typed) case final refusal?) {
        return refusal;
      }
    }
    language = body.language ?? language;
    return _profile(request);
  }

  PlayedAnswer _changeDriver(PlayedRequest request) {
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

  /// The first session makes the account.
  void _openAccount(Language chosen) {
    language ??= chosen;
    accountState ??= name == null
        ? AccountState.registering
        : AccountState.active;
  }

  AccountState _stateFor(PlayedRequest request) =>
      request.app == AppKind.rider ? accountState! : AccountState.active;

  /// A path without a parameter comes before one with it: `/trips/current` is no identifier of a trip.
  static ApiOperation _operationOf(String method, String path) {
    final known = Operations.all.where(
      (operation) => operation.method == method,
    );
    return known.where((operation) => operation.path == path).firstOrNull ??
        known.firstWhere((operation) => _hasPath(operation, path));
  }

  /// Whether [path] is a path of an operation whose parameters stand in braces.
  static bool _hasPath(ApiOperation operation, String path) =>
      operation.path.contains('{') &&
      RegExp('^${operation.path.replaceAll(RegExp(r'\{[^}]+\}'), '[^/]+')}\$')
          .hasMatch(path);

  PlayedTokens _newTokens() {
    _isAccessExpired = false;
    final number = ++_issued;
    final tokens = PlayedTokens('playedaccess$number', 'playedrefresh$number');
    allTokens.addAll([tokens.access, tokens.refresh]);
    return tokens;
  }
}

/// A version of a document, as the played server has it.
final class PlayedDocument {
  const PlayedDocument(
    this.number, {
    required this.arabic,
    required this.english,
    this.isSample = true,
  });

  final int number;
  final String arabic;
  final String english;
  final bool isSample;

  DocumentInForce toBody(DocumentType type, String language) => DocumentInForce(
    type: type,
    number: number,
    inForceFrom: DateTime.utc(2027),
    isSample: isSample,
    text: language == 'en' ? english : arabic,
  );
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

  /// The refusal of the real server for this code, in the language of the request. [detailBefore] is what
  /// the server says about this one refusal before the words of the code, in Arabic and in English.
  PlayedAnswer refuse(
    String code, {
    Duration? retryAfter,
    int? attemptsLeft,
    String? minimumVersion,
    String? downloadUrl,
    Map<String, List<ProblemField>>? errors,
    (String, String)? detailBefore,
  }) {
    final before = switch (detailBefore) {
      (final arabic, final english) =>
        language == 'en' ? '$english ' : '$arabic ',
      null => '',
    };
    final text = playedTexts[code] ?? playedTexts['common.unexpected_error']!;
    return PlayedAnswer.json(
      ProblemDocument(
        type: 'urn:taxi:error:$code',
        title: text.titleIn(language!),
        status: text.status,
        detail: '$before${text.detailIn(language!)}',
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
