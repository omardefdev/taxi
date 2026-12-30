import 'dart:convert';
import 'dart:io';

import 'package:taxi_core/src/account/account.dart';
import 'package:taxi_core/src/account/phone_number.dart';
import 'package:taxi_core/src/client/taxi_client.dart';
import 'package:taxi_core/src/server_address.dart';

/// The real server of a trial: the one of a developer, which `tools/live_trial.py` starts, or an
/// environment, to which it leads. The tool gives the two addresses to the file of the trial.
abstract final class LiveServer {
  static const url = String.fromEnvironment(ServerAddress.buildValue);
  static const _tool = String.fromEnvironment('TRIAL_CONTROL');

  /// Whether the trial goes against an environment. There it neither stops nor starts anything.
  static const isEnvironment = bool.fromEnvironment('TRIAL_AT_ENVIRONMENT');

  static const _shift = int.fromEnvironment('TRIAL_SHIFT');
  static const _root = String.fromEnvironment('TRIAL_ROOT');

  /// The number of this run for a number of the trials. An environment keeps the people of a run, so
  /// the next one takes others.
  static String number(String typed) =>
      '${int.parse(typed) + _shift}'.padLeft(typed.length, '0');

  /// Lets a test reach a server, and believe the certificate of a rehearsal, which nobody else
  /// believes. No app has this file, because none imports a helper of the tests.
  static void open() {
    // The binding of the tests refuses every connection.
    HttpOverrides.global = null;
    if (_root.isNotEmpty) {
      // The tests of Flutter open a WebSocket before this, whose client everybody after them gets. So
      // it is this context, and no client of the trial alone.
      SecurityContext.defaultContext.setTrustedCertificates(_root);
    }
  }

  /// Asks the tool for what only it can do: `stop` and `start` the server, `search` its log for texts
  /// that may not be there, or run a command of the server. Returns what a `location-report` or a
  /// `trial-catalog` printed.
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

  /// The newest verification code of a number, from the page of the server. At an environment the page
  /// is behind the door of the team, and the tool reads it. The page has the codes of the trips too,
  /// so only the messages of its own kind count.
  static Future<String> codeFor(PhoneNumber phone) async {
    if (isEnvironment) {
      return ask(['code', phone.e164]);
    }
    final (_, page) = await _answer(
      (client) => client.getUrl(Uri.parse('$url/dev/sms')),
    );
    for (final row in page.split('<tr>')) {
      final code = RegExp(r'\b\d{6}\b').firstMatch(row.split('<td').last);
      if (row.contains(phone.e164) &&
          row.contains('<td>ntf.otp_code</td>') &&
          code != null) {
        return code[0]!;
      }
    }
    throw StateError('The page of the messages has no code');
  }

  /// The newest deletion code of a number. It stands in a message of its own kind.
  static Future<String> deletionCodeFor(PhoneNumber phone) async {
    final text = await messageFor(phone, 'ntf.account_deletion_code');
    return RegExp(r'\b\d{6}\b').firstMatch(text ?? '')?[0] ??
        (throw StateError('The page of the messages has no deletion code'));
  }

  /// The text of the newest SMS of one kind to a number, or null when there is none.
  static Future<String?> messageFor(PhoneNumber phone, String kind) async {
    final text = await ask(['message', phone.e164, kind]);
    return text.isEmpty ? null : text;
  }

  /// The pushes of the test provider, the newest first: one row of the page of the team for each, with
  /// its time, its kind, its text and what stands beside the text.
  static Future<List<String>> pushes() async =>
      (jsonDecode(await ask(['pushes'])) as List).cast<String>();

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

/// Takes a rider through the whole registration: the name, and both documents as a person reads them.
Future<void> finishRegistration(Account account, String name) async {
  await account.register(name);
  for (final type in [DocumentType.terms, DocumentType.privacyPolicy]) {
    await account.accept(await account.readDocument(type));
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
