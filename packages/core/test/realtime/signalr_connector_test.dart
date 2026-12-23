import 'dart:convert';
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/src/realtime/signalr_connector.dart';
import 'package:taxi_core/testing.dart';

/// The one class that names the package, against a small hub on this computer. `tools/live_trial.py`
/// tries it against the real server.
void main() {
  const token = 'playedaccess1';
  late _Hub hub;
  late LinesOfLog log;

  setUp(() async {
    hub = await _Hub.start();
    log = LinesOfLog();
  });

  tearDown(() async {
    log.stop();
    expect(log.lines, isEmpty);
    await hub.close();
  });

  Future<ChannelConnection> connect(List<Object?> messages) =>
      const SignalRConnector().connect(
        hub.address,
        accessToken: token,
        onMessage: messages.add,
      );

  test('one request opens it, and the token is in the header only', () async {
    await log.during(() async {
      final messages = <Object?>[];
      final connection = await connect(messages);
      hub.send({
        'type': 1,
        'target': 'ReceiveEvent',
        'arguments': [_event],
      });
      hub.send({
        'type': 1,
        'target': 'Another',
        'arguments': [_event],
      });
      hub.send({
        'type': 1,
        'target': 'ReceiveEvent',
        'arguments': [2],
      });
      await hub.until(() => messages.length == 2);

      expect(messages, [_event, 2]);
      final request = hub.requests.single;
      expect(request.method, 'GET');
      expect('${request.uri}', '/hubs/rider');
      expect(request.headers.value('authorization'), 'Bearer $token');

      await connection.close();
      await connection.closed;
    });
  });

  test('a refusal gives the status', () async {
    hub.refuseWith = 401;

    await expectLater(
      connect([]),
      throwsA(isA<ChannelRefused>().having((it) => it.status, 'status', 401)),
    );
  });

  test('no server is no refusal', () async {
    await hub.close();

    await expectLater(connect([]), throwsA(isA<ChannelNotReached>()));
  });

  for (final (name, end) in <(String, Future<void> Function(_Hub))>[
    ('says so', (hub) async => hub.send({'type': 7})),
    (
      'says that a new one is welcome',
      (hub) async => hub.send({'type': 7, 'allowReconnect': true}),
    ),
    ('closes the socket', (hub) => hub.socket!.close()),
    ('sends what is no message', (hub) async => hub.socket!.add('{')),
  ]) {
    test('it closes when the server $name, and stays closed', () async {
      final connection = await connect([]);

      await end(hub);
      await connection.closed;
      // The package waits two seconds before its second attempt, but none before the first.
      await Future<void>.delayed(const Duration(milliseconds: 50));

      expect(hub.requests, hasLength(1));
    });
  }
}

const _event = {'eventId': '1'};

/// As much of the protocol of SignalR as a connection needs.
final class _Hub {
  _Hub._(this._server)
    : address = 'http://127.0.0.1:${_server.port}/hubs/rider' {
    _server.listen((request) async {
      requests.add(request);
      if (refuseWith case final status?) {
        request.response.statusCode = status;
        await request.response.close();
        return;
      }
      final opened = socket = await WebSocketTransformer.upgrade(request);
      opened.listen((message) {
        if ('$message'.contains('protocol')) {
          opened.add('{}$_end');
        }
      });
    });
  }

  static Future<_Hub> start() async =>
      _Hub._(await HttpServer.bind(InternetAddress.loopbackIPv4, 0));

  static const _end = '\u001e';

  final HttpServer _server;
  final List<HttpRequest> requests = [];
  WebSocket? socket;
  int? refuseWith;

  final String address;

  void send(Map<String, Object?> message) =>
      socket!.add('${jsonEncode(message)}$_end');

  Future<void> until(bool Function() isTrue) async {
    while (!isTrue()) {
      await Future<void>.delayed(const Duration(milliseconds: 1));
    }
  }

  Future<void> close() async {
    await socket?.close();
    await _server.close(force: true);
  }
}
