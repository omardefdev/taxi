import 'dart:convert';

import 'package:clock/clock.dart';
import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:taxi_core/src/app_kind.dart';
import 'package:taxi_core/src/app_version.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/log/app_log.dart';
import 'package:taxi_core/src/network/api_failure.dart';
import 'package:taxi_core/src/network/api_operation.dart';
import 'package:taxi_core/src/network/error_codes.dart';
import 'package:taxi_core/src/network/json_reader.dart';
import 'package:taxi_core/src/network/server_time.dart';
import 'package:taxi_core/src/server_address.dart';

/// What the base asks the session for.
abstract interface class AccessTokens {
  /// Null without a session.
  String? get accessToken;

  /// An access token in place of [refused], or null when the session has ended.
  Future<String?> renew(String refused);

  /// The server refused a token that it had just given.
  Future<void> giveUp(String refused);
}

/// Sends every request of an app: the headers, the limits of time, the repeats, the errors, and the
/// one refresh of the session (PLAN-07 sections 3.2, 3.4 and 3.5).
final class ApiBase implements ApiSender {
  ApiBase({
    required this._address,
    required this._app,
    required this._version,
    required this._language,
    HttpClientAdapter? adapter,
  }) : _dio = Dio(
         BaseOptions(
           connectTimeout: connectLimit,
           sendTimeout: sendLimit,
           receiveTimeout: receiveLimit,
           responseType: ResponseType.bytes,
           // An answer of the server never sends the app, and its token, to another address.
           followRedirects: false,
           validateStatus: (_) => true,
         ),
       ) {
    if (adapter != null) {
      _dio.httpClientAdapter = adapter;
    }
  }

  static const connectLimit = Duration(seconds: 10);
  static const sendLimit = Duration(seconds: 15);
  static const receiveLimit = Duration(seconds: 20);

  /// The pauses before a `GET` without an answer is sent again. There is no third repeat.
  static const pauses = [
    Duration(milliseconds: 500),
    Duration(milliseconds: 1500),
  ];

  final ServerAddress _address;
  final AppKind _app;
  final AppVersion _version;

  /// The language of the app at this moment (F-01/AC-10).
  final String Function() _language;
  final Dio _dio;
  final _limited = <String, (Refusal, DateTime)>{};

  /// The session of the app. It needs the client itself, so it comes after it.
  late final AccessTokens tokens;

  final _serverTime = ServerTimeMeter();

  /// Measured by every answer of the server.
  ValueListenable<ServerTime> get serverTime => _serverTime.current;

  /// Learns of every refusal, from whichever request it comes.
  late final void Function(Refusal refusal) onRefusal;

  @override
  Future<T> send<T>(
    ApiOperation operation,
    T Function(Object? json) read, {
    Map<String, Object> path = const {},
    Map<String, Object?> query = const {},
    Map<String, String> headers = const {},
    Object? body,
  }) async {
    final request = _Request(operation, _address, path, query, headers, body);
    _refuseWhileLimited(request);
    try {
      return _readAnswer<T>(request, read, await _withSession(request));
    } on Refusal catch (refusal) {
      _remember(request, refusal);
      onRefusal(refusal);
      rethrow;
    } on JsonMismatch catch (mismatch) {
      AppLog.request(
        operation,
        took: Duration.zero,
        status: 200,
        unreadableAt: mismatch.place,
      );
      throw const UnreadableAnswer(200);
    }
  }

  /// Sends with [accessToken] and leaves the session of the app alone, for the end of a session that
  /// the app has already forgotten.
  ApiSender withToken(String accessToken) => _WithToken(this, accessToken);

  void close() {
    _dio.close(force: true);
    _serverTime.close();
  }

  /// What an app can read came from the server, so it tells the time. The page of a proxy does not.
  T _readAnswer<T>(
    _Request request,
    T Function(Object? json) read,
    Object? json,
  ) {
    final value = read(json);
    _serverTime.learnFrom(request.answered);
    return value;
  }

  /// The request with the token of the session. An expired one is renewed once, and then the
  /// request goes out once more.
  Future<Object?> _withSession(_Request request) async {
    if (!request.operation.needsSession) {
      return _exchangeOrRepeat(request, null);
    }
    final token = tokens.accessToken ?? (throw const NotSignedIn());
    try {
      return await _exchangeOrRepeat(request, token);
    } on Refusal catch (refusal) {
      if (refusal.code != ErrorCodes.sessionExpired) {
        rethrow;
      }
      final renewed = await tokens.renew(token);
      if (renewed == null) {
        rethrow;
      }
      try {
        return await _exchangeOrRepeat(request, renewed);
      } on Refusal catch (again) {
        if (again.code == ErrorCodes.sessionExpired) {
          await tokens.giveUp(renewed);
        }
        rethrow;
      }
    }
  }

  /// A `GET` that got no answer goes out again, at most twice. Nothing else does.
  Future<Object?> _exchangeOrRepeat(_Request request, String? token) async {
    while (true) {
      try {
        return await _exchange(request, token);
      } on NoAnswer {
        if (request.operation.method != 'GET' ||
            request.repeats == pauses.length) {
          rethrow;
        }
        await Future<void>.delayed(pauses[request.repeats++]);
      }
    }
  }

  /// One request and its answer. Returns the JSON of a success, and throws every other end.
  Future<Object?> _exchange(_Request request, String? token) async {
    final watch = clock.stopwatch()..start();
    final Response<List<int>> answer;
    try {
      answer = await _dio.request<List<int>>(
        request.address,
        data: request.body,
        queryParameters: request.query,
        options: Options(
          method: request.operation.method,
          contentType: request.body == null ? null : Headers.jsonContentType,
          headers: {
            ...request.headers,
            AppKind.headerName: _app.headerValue,
            'X-App-Version': '$_version',
            'X-App-Platform': _platform,
            'Accept-Language': _language(),
            'Accept': 'application/json',
            if (token != null) 'Authorization': 'Bearer $token',
          },
        ),
      );
    } on DioException {
      // Every status is accepted above, so what is left is a connection that failed.
      AppLog.request(request.operation, took: watch.elapsed);
      throw const NoAnswer();
    }

    final arrivedAt = clock.now();
    request.answered = AnswerTime(
      answer.headers.value('date'),
      askedAt: arrivedAt.subtract(watch.elapsed),
      arrivedAt: arrivedAt,
    );
    final status = answer.statusCode!;
    try {
      final json = _decode(answer.data);
      if (status >= 200 && status < 300) {
        AppLog.request(request.operation, took: watch.elapsed, status: status);
        return json;
      }
      final problem = ProblemDocument.fromJson(json);
      _serverTime.learnFrom(request.answered);
      AppLog.request(
        request.operation,
        took: watch.elapsed,
        status: status,
        code: problem.code,
        traceId: problem.traceId,
      );
      throw Refusal(problem, retryAfter: _retryAfter(answer.headers));
    } on JsonMismatch catch (mismatch) {
      AppLog.request(
        request.operation,
        took: watch.elapsed,
        status: status,
        unreadableAt: mismatch.place,
      );
      throw UnreadableAnswer(status);
    }
  }

  /// The content type is not asked: a problem document has one of its own, and whatever a proxy
  /// answers is no JSON of the form that is expected here.
  static Object? _decode(List<int>? bytes) {
    if (bytes == null || bytes.isEmpty) {
      return null;
    }
    try {
      return jsonDecode(utf8.decode(bytes));
    } on FormatException {
      throw const JsonMismatch('body');
    }
  }

  static Duration? _retryAfter(Headers headers) =>
      switch (int.tryParse(headers.value('retry-after') ?? '')) {
        final int seconds when seconds >= 0 => Duration(seconds: seconds),
        _ => null,
      };

  static String get _platform => kIsWeb
      ? 'web'
      : defaultTargetPlatform == TargetPlatform.iOS
      ? 'ios'
      : 'android';

  /// The same request does not go out before the time that the server named.
  void _refuseWhileLimited(_Request request) {
    final now = clock.now();
    _limited.removeWhere((_, limit) => !limit.$2.isAfter(now));
    if (_limited[request.key] case (final refusal, final until)) {
      throw Refusal(refusal.problem, retryAfter: until.difference(now));
    }
  }

  void _remember(_Request request, Refusal refusal) {
    if (refusal case Refusal(
      code: ErrorCodes.rateLimited,
      :final retryAfter?,
    )) {
      _limited[request.key] = (refusal, clock.now().add(retryAfter));
    }
  }
}

final class _Request {
  _Request(
    this.operation,
    ServerAddress address,
    Map<String, Object> path,
    Map<String, Object?> query,
    this.headers,
    Object? body,
  ) : address = address.of(
        path.entries.fold(
          operation.path,
          (text, entry) => text.replaceAll(
            '{${entry.key}}',
            Uri.encodeComponent('${entry.value}'),
          ),
        ),
      ),
      query = {for (final MapEntry(:key, :value) in query.entries) key: ?value},
      body = body == null ? null : jsonEncode(body);

  final ApiOperation operation;
  final String address;
  final Map<String, Object> query;

  /// What the caller adds to the headers of the app.
  final Map<String, String> headers;
  final String? body;

  /// The time of its newest answer.
  late AnswerTime answered;

  /// How often it went out again without an answer.
  int repeats = 0;

  /// Two requests with the same key ask for the same thing. The headers of the caller do not count: a
  /// wish that is sent again with a new `Idempotency-Key` is still the same wish.
  String get key => '${operation.method} $address $query $body';
}

final class _WithToken implements ApiSender {
  const _WithToken(this._base, this._accessToken);

  final ApiBase _base;
  final String _accessToken;

  @override
  Future<T> send<T>(
    ApiOperation operation,
    T Function(Object? json) read, {
    Map<String, Object> path = const {},
    Map<String, Object?> query = const {},
    Map<String, String> headers = const {},
    Object? body,
  }) async {
    final request = _Request(
      operation,
      _base._address,
      path,
      query,
      headers,
      body,
    );
    return _base._readAnswer<T>(
      request,
      read,
      await _base._exchange(request, _accessToken),
    );
  }
}
