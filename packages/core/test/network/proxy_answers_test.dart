import 'dart:convert';
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

/// What the proxy of an environment answers by itself, read as an app reads it (PLAN-13 section 3.5).
/// `python tools/deploy.py answers` writes the file from the texts of the server.
void main() {
  final documents = [
    for (final match in RegExp(
      r'respond (?:@english )?`(\{.*?\})` (\d{3})$',
      multiLine: true,
    ).allMatches(File('../../deploy/proxy/answers.caddy').readAsStringSync()))
      (text: match.group(1)!, status: int.parse(match.group(2)!)),
  ];

  test('an app knows every answer of the proxy by its code', () async {
    final codes = <String, List<int>>{};
    for (final document in documents) {
      final server = PlayedServer();
      server.instead[Operations.getAppConfig] = (_) => PlayedAnswer(
        document.status,
        utf8.encode(document.text),
        headers: const {
          'content-type': 'application/problem+json',
          'retry-after': '5',
        },
      );
      final base = ApiBase(
        address: ServerAddress.read('https://api.test', isDebug: false),
        app: AppKind.rider,
        version: const AppVersion(1, 0, 0),
        language: () => 'ar',
        adapter: server,
      )..onRefusal = (_) {};

      final refusal = await TaxiClient(base).getAppConfig().then<Refusal?>(
        (_) => null,
        onError: (Object failure) => failure as Refusal,
      );

      expect(refusal!.problem.status, document.status);
      expect(refusal.problem.title, isNotEmpty);
      expect(refusal.problem.detail, isNotEmpty);
      expect(refusal.problem.traceId, isNotEmpty);
      (codes[refusal.code] ??= []).add(document.status);
    }

    // Each one twice: in Arabic and in English.
    expect(codes, {
      'common.not_found': [404, 404],
      'common.payload_too_large': [413, 413],
      'common.rate_limited': [429, 429],
      'common.temporarily_unavailable': [503, 503],
    });
  });
}
