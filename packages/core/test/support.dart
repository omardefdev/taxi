import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';

/// Runs a test in a time of its own, which only the test moves.
void inOwnTime(void Function(FakeAsync time) test) =>
    fakeAsync(test, initialTime: DateTime.utc(2027, 1, 10, 9));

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
