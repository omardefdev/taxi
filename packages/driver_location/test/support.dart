import 'package:clock/clock.dart';
import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';
import 'package:taxi_driver_location/taxi_driver_location.dart';
import 'package:taxi_driver_location/testing.dart';

/// When every test begins.
final start = DateTime.utc(2027, 1, 10, 9);

/// Runs a test in a time of its own, which only the test moves. The parts of a coordinate are never
/// in the log, whatever the test did.
void inOwnTime(void Function(FakeAsync time) test) {
  final log = LinesOfLog();
  try {
    log.during(() => fakeAsync(test, initialTime: start));
  } finally {
    log.stop();
  }
  expect(log.lines.join('\n'), isNot(matches(RegExp(r'33\.\d|36\.\d'))));
}

/// The phone of a driver: its queue and its location stay while the app starts again and again.
final class DriverPhone {
  DriverPhone(this.time) {
    source.isInFront = () => core.isInFront.value;
  }

  final FakeAsync time;
  final PlayedPhone phone = PlayedPhone(AppKind.driver);
  final MemoryPointStore store = MemoryPointStore();
  final PlayedLocationSource source = PlayedLocationSource();
  late TaxiCore core;
  late LocationSending sending;

  PlayedServer get server => phone.server;

  SendingStatus get status => sending.status.value;

  /// The app starts in front of the person.
  void open() {
    core = time.wait(phone.start());
    sending = LocationSending(
      core: core,
      source: source,
      store: store,
      notice: () => core.language.value == AppLanguage.arabic
          ? const LocationNotice(title: 'عنوان', text: 'نص')
          : const LocationNotice(title: 'Title', text: 'Text'),
    );
    core.comeToFront();
    settle();
  }

  void close() {
    sending.close();
    settle();
    core.close();
  }

  void signIn() {
    final number = PhoneNumber.tryParse('0944123456', prefix: '+9639')!;
    time
      ..wait(core.account.requestCode(number))
      ..wait<void>(core.account.verifyCode(number, PlayedServer.rightCode));
  }

  /// The app is open, the driver is signed in, and the sending is on.
  void sendFrom({SendingMode mode = SendingMode.inTrip}) {
    open();
    signIn();
    time
      ..wait<void>(sending.setMode(mode))
      ..wait<void>(sending.switchOn());
    expect(status.state, isA<SendingOn>());
  }

  /// Everything that needs no time happens.
  void settle() => time.elapse(Duration.zero);

  /// The vehicle moves for [length], and the phone measures as often as the request asks.
  void drive(Duration length) {
    final end = clock.now().add(length);
    while (clock.now().isBefore(end)) {
      time.elapse(source.running?.pace ?? const Duration(seconds: 5));
      source
        ..latitude += 0.0004
        ..measureNow();
      settle();
    }
  }

  /// The times of the points that the server has, in the order in which they came.
  List<DateTime> get arrived => server.points.keys.toList();

  /// The seconds after the start of the test, for each point that the server has.
  List<int> get seconds => [
    for (final at in arrived) at.difference(start).inSeconds,
  ];

  /// How many points each batch had.
  List<int> get batches => [
    for (final request in server.of(Operations.sendLocations))
      LocationBatchBody.fromJson(request.body).points.length,
  ];
}

extension Waiting on FakeAsync {
  /// The result of [future] after [time] has passed. Fails when it is not there by then.
  T wait<T>(Future<T> future, {Duration time = Duration.zero}) {
    T? value;
    (Object, StackTrace)? error;
    var isDone = false;
    future.then<void>(
      (result) {
        value = result;
        isDone = true;
      },
      onError: (Object failure, StackTrace stack) {
        error = (failure, stack);
        isDone = true;
      },
    );
    elapse(time);
    flushMicrotasks();
    if (error case (final failure, final stack)) {
      Error.throwWithStackTrace(failure, stack);
    }
    return isDone ? value as T : fail('Nothing after $time');
  }
}
