import 'dart:convert';
import 'dart:io';

import 'package:taxi_core/src/account/phone_number.dart';
import 'package:taxi_core/src/server_address.dart';

/// The real server of a trial. `tools/live_trial.py` starts it, and gives the two addresses to the
/// file of the trial.
abstract final class LiveServer {
  static const url = String.fromEnvironment(ServerAddress.buildValue);
  static const _tool = String.fromEnvironment('TRIAL_CONTROL');

  /// Asks the tool for what only it can do: `stop` and `start` the server, `search` its log for texts
  /// that may not be there, or run a command of the server. Returns what a `location-report` printed.
  static Future<String> ask(List<String> words) async {
    final body = utf8.encode(jsonEncode(words));
    final (status, text) = await _answer(
      (client) async => (await client.postUrl(Uri.parse(_tool)))
        ..contentLength = body.length
        ..add(body),
    );
    return status == HttpStatus.ok
        ? text
        : throw StateError('The tool failed at ${words[0]}');
  }

  /// The newest code of a number, from the page of the server in `Development`.
  static Future<String> codeFor(PhoneNumber phone) async {
    final (_, page) = await _answer(
      (client) => client.getUrl(Uri.parse('$url/dev/sms')),
    );
    for (final row in page.split('<tr>')) {
      final code = RegExp(r'\b\d{6}\b').firstMatch(row.split('<td').last);
      if (row.contains(phone.e164) && code != null) {
        return code[0]!;
      }
    }
    throw StateError('The page of the messages has no code');
  }

  static Future<(int, String)> _answer(
    Future<HttpClientRequest> Function(HttpClient client) ask,
  ) async {
    final client = HttpClient();
    try {
      final answer = await (await ask(client)).close();
      return (answer.statusCode, await utf8.decodeStream(answer));
    } finally {
      client.close();
    }
  }
}

/// Waits for something that happens by itself, for [limit] at most.
Future<void> until(
  bool Function() isTrue, [
  Duration limit = const Duration(seconds: 40),
]) async {
  final time = Stopwatch()..start();
  while (!isTrue()) {
    if (time.elapsed > limit) {
      throw StateError('It did not happen within ${limit.inSeconds} seconds');
    }
    await Future<void>.delayed(const Duration(milliseconds: 20));
  }
}
