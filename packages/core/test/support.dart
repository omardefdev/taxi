import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_core/testing.dart';

/// Runs a test in a time of its own, which only the test moves.
void inOwnTime(void Function(FakeAsync time) test) =>
    fakeAsync(test, initialTime: DateTime.utc(2027, 1, 10, 9));

/// Starts the app and signs in with the right code. The app is not in front yet.
TaxiCore signIn(FakeAsync time, PlayedPhone phone) {
  final core = time.wait(phone.start());
  enter(time, core);
  return core;
}

/// Signs in with the right code.
void enter(FakeAsync time, TaxiCore core) {
  final number = PhoneNumber.tryParse('0944123456', prefix: '+9639')!;
  time
    ..wait(core.account.requestCode(number))
    ..wait<void>(core.account.verifyCode(number, PlayedServer.rightCode));
}

/// Accepts both documents, as a rider does who reads them.
void acceptAll(FakeAsync time, TaxiCore core) {
  for (final type in [DocumentType.terms, DocumentType.privacyPolicy]) {
    time.wait(core.account.accept(time.wait(core.account.readDocument(type))));
  }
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
