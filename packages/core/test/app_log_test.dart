import 'package:flutter/foundation.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

void main() {
  late LinesOfLog log;

  setUp(() => log = LinesOfLog());
  tearDown(() => log.stop());

  test('a text of another form than a code or a trace is not written', () {
    AppLog.request(
      Operations.verifyCode,
      took: const Duration(milliseconds: 12),
      status: 422,
      code: 'the code 482915 is wrong',
      traceId: '+963944123456',
      unreadableAt: 'body 482915',
    );

    expect(log.lines, ['taxi: VerifyCode 422 12 ms not readable']);
  });

  test('the tests collect a line of print too', () async {
    await log.during(() async {
      await Future<void>.delayed(Duration.zero);
      // ignore: avoid_print, a package may do it
      print('+963944123456');
    });

    expect(log.lines, ['+963944123456']);
  });

  test('an unexpected failure is written without its message', () {
    AppLog.failure(
      const FormatException('Invalid number', '+963944123456'),
      StackTrace.fromString('#0 main (main.dart:4)'),
    );

    expect(log.lines, [
      'taxi: unexpected FormatException\n#0 main (main.dart:4)',
    ]);
  });

  test('a failure that nobody catches goes the same way', () {
    final before = FlutterError.onError;
    final beforePlatform = PlatformDispatcher.instance.onError;
    try {
      AppLog.takeUncaught();
      FlutterError.reportError(
        FlutterErrorDetails(exception: StateError('secret of a widget')),
      );
      expect(
        PlatformDispatcher.instance.onError!(
          StateError('secret of a future'),
          StackTrace.empty,
        ),
        isTrue,
      );
    } finally {
      FlutterError.onError = before;
      PlatformDispatcher.instance.onError = beforePlatform;
    }

    expect(log.lines, [
      'taxi: unexpected StateError',
      'taxi: unexpected StateError',
    ]);
  });
}
