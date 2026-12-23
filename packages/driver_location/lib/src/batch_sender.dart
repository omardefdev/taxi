import 'dart:async';

import 'package:clock/clock.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_driver_location/src/location_point.dart';
import 'package:taxi_driver_location/src/point_queue.dart';

/// Brings the points of the queue to the server, one batch after the other (PLAN-09 section 3.8).
///
/// The base never sends a `POST` twice. This loop does, and it may, because the server knows a point
/// that it has.
final class BatchSender {
  BatchSender(
    this._client,
    this._queue, {
    required this._onSent,
    required this._onRefused,
  });

  final TaxiClient _client;
  final PointQueue _queue;

  /// Learns how many points the server took.
  final void Function(int count) _onSent;

  /// Learns of a refusal that nobody expects.
  final void Function() _onRefused;

  _Run? _run;
  Future<_Answer>? _onItsWay;

  /// The server limited the requests until then, whoever wants to send.
  DateTime? _notBefore;

  /// Sends what waits, and then every point as soon as it comes, until it is stopped.
  void start({required int mostPoints}) {
    if (_run case final run? when !run.isLastTry) {
      return;
    }
    _run?.end();
    final run = _run = _Run(mostPoints);
    unawaited(_sendAll(run));
  }

  /// A point has come. It does not shorten a pause.
  void hasNews() => _run?.wake();

  /// Nothing more is sent. A batch that is on its way still leaves the queue after the yes.
  void stop() {
    _run?.end();
    _run = null;
  }

  bool get isInLastTry => _run?.isLastTry ?? false;

  /// Stops, and before that tries once to send what waits, for [limit] at most.
  Future<void> stopAfterLastTry(
    Duration limit, {
    required int mostPoints,
  }) async {
    stop();
    final run = _run = _Run(mostPoints, isLastTry: true);
    await _sendOnce(run).timeout(limit, onTimeout: () {});
    run.end();
    if (identical(_run, run)) {
      _run = null;
    }
  }

  Future<void> _sendAll(_Run run) async {
    final pauses = GrowingPauses();
    while (!run.isOver) {
      if (_limit case final limit?) {
        await run.pause(limit);
        continue;
      }
      run.hasNews = false;
      switch (await _sendNext(run)) {
        case _Answer.taken:
          pauses.reset();
        case _Answer.nothingWaits:
          await run.untilNews();
        case _Answer.failed:
          if (_limit == null) {
            await run.pause(pauses.next());
          }
        case _Answer.over:
          run.end();
      }
    }
    if (identical(_run, run)) {
      _run = null;
    }
  }

  Future<void> _sendOnce(_Run run) async {
    while (_limit == null && await _sendNext(run) == _Answer.taken) {}
  }

  /// Sends the oldest points.
  Future<_Answer> _sendNext(_Run run) async {
    // Two runs can follow each other quickly, and two batches are never on their way.
    await _onItsWay;
    if (run.isOver) {
      return _Answer.over;
    }
    final List<LocationPoint> batch;
    try {
      batch = await _queue.next(run.mostPoints);
    } on Exception {
      return _queueFailed();
    }
    if (run.isOver) {
      return _Answer.over;
    }
    if (batch.isEmpty) {
      return _Answer.nothingWaits;
    }
    final sending = _onItsWay = _send(batch);
    final answer = await sending;
    if (identical(_onItsWay, sending)) {
      _onItsWay = null;
    }
    return answer;
  }

  Future<_Answer> _send(List<LocationPoint> batch) async {
    try {
      await _client.sendLocations(
        LocationBatchBody(
          sentAt: clock.now(),
          points: [for (final point in batch) point.toBody()],
        ),
      );
    } on Refusal catch (refusal) {
      return _refused(refusal);
    } on NotSignedIn {
      return _Answer.over;
    } on ApiFailure {
      return _Answer.failed;
    }
    try {
      await _queue.taken(batch);
    } on Exception {
      // They go once more, and the server knows them.
      return _queueFailed();
    }
    _onSent(batch.length);
    return _Answer.taken;
  }

  /// No refusal deletes a point. The points leave by their age, so a repaired server gets every one.
  _Answer _refused(Refusal refusal) {
    switch (refusal.code) {
      case ErrorCodes.sessionExpired ||
          ErrorCodes.accountBlocked ||
          ErrorCodes.appUpdateRequired:
        // The base has renewed the token once before it says the first of them. The core knows each of
        // them by now, and whoever follows the core stops the sending.
        return _Answer.over;
      case ErrorCodes.rateLimited:
        if (refusal.retryAfter case final wait?) {
          _notBefore = clock.now().add(wait);
        }
      case _ when refusal.problem.status < 500:
        AppLog.event(AppEvent.locationsRefused);
        _onRefused();
    }
    return _Answer.failed;
  }

  static _Answer _queueFailed() {
    AppLog.event(AppEvent.locationQueueFailed);
    return _Answer.failed;
  }

  /// How long the server still wants no request.
  Duration? get _limit {
    final left = _notBefore?.difference(clock.now());
    return left == null || left <= Duration.zero ? null : left;
  }
}

/// What became of one batch.
enum _Answer {
  taken,
  nothingWaits,

  /// The same points go again after a pause.
  failed,

  /// The session or this version of the app has ended, or somebody stopped the sending.
  over,
}

/// The time from a start to a stop.
final class _Run {
  _Run(this.mostPoints, {this.isLastTry = false});

  final int mostPoints;
  final bool isLastTry;
  bool isOver = false;

  /// Whether a point came since the queue was read.
  bool hasNews = false;
  Completer<void>? _news;
  Completer<void>? _pause;

  Future<void> untilNews() async {
    if (!hasNews && !isOver) {
      await (_news = Completer<void>()).future;
    }
  }

  void wake() {
    hasNews = true;
    _news?.complete();
    _news = null;
  }

  Future<void> pause(Duration time) async {
    if (isOver) {
      return;
    }
    final pause = _pause = Completer<void>();
    final timer = Timer(time, pause.complete);
    await pause.future;
    timer.cancel();
    _pause = null;
  }

  void end() {
    isOver = true;
    wake();
    if (_pause case final pause? when !pause.isCompleted) {
      pause.complete();
    }
  }
}
